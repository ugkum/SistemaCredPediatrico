using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Culqi;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class RedPagoService : IRedPagoService
{
    private readonly DatabaseContext _context;
    private readonly IRedLicenciaService _licencias;
    private readonly ISaasConfiguracionService _config;
    private readonly CulqiApiClient _culqi;

    public RedPagoService(
        DatabaseContext context,
        IRedLicenciaService licencias,
        ISaasConfiguracionService config,
        CulqiApiClient culqi)
    {
        _context = context;
        _licencias = licencias;
        _config = config;
        _culqi = culqi;
    }

    public async Task<PagoOpcionesVm> ObtenerOpcionesAsync(ApplicationUser user, string? rol)
    {
        var opts = await _config.ObtenerSettingsAsync();

        if (rol == "SuperAdmin")
        {
            return MapOpciones(opts, puedePagar: false);
        }

        if (rol == "Profesional" && user.IdWorkspace.HasValue)
        {
            var psub = await _context.ProfesionalSuscripciones.FindAsync(user.IdWorkspace.Value);
            if (psub == null)
                return new PagoOpcionesVm { PuedePagar = false, Mensaje = "Suscripción no encontrada." };

            var vmPro = MapOpciones(opts, puedePagar: true);
            vmPro.IdWorkspace = user.IdWorkspace;
            vmPro.MontoMensual = psub.MontoMensual > 0 ? psub.MontoMensual : SaasPricing.MontoProfesionalMensual;
            vmPro.Moneda = psub.Moneda;
            vmPro.Plan = psub.Plan;
            vmPro.FechaFin = psub.FechaFin;
            vmPro.InstruccionesManual = ConstruirInstruccionesProfesional(vmPro.MontoMensual, opts);
            return vmPro;
        }

        if (rol != "JefeRed" && rol != "Enterprise" || !user.IdRed.HasValue)
        {
            return new PagoOpcionesVm { PuedePagar = false };
        }

        var sub = await _licencias.AsegurarSuscripcionAsync(user.IdRed.Value);
        if (sub.EsGratis || sub.MontoMensual <= 0)
        {
            return new PagoOpcionesVm
            {
                PuedePagar = false,
                Mensaje = "Su red tiene licencia gratuita. No requiere pago."
            };
        }

        var vm = MapOpciones(opts, puedePagar: true);
        vm.IdRed = user.IdRed;
        vm.MontoMensual = sub.MontoMensual;
        vm.Moneda = sub.Moneda;
        vm.Plan = sub.Plan;
        vm.FechaFin = sub.FechaFin;
        vm.InstruccionesManual = ConstruirInstrucciones(sub, opts);
        return vm;
    }

    public async Task<RedPagoVm> RegistrarManualAsync(ApplicationUser user, RegistrarPagoManualRequest req)
    {
        var opts = await _config.ObtenerSettingsAsync();
        var ctx = await ResolverContextoPagoAsync(user);

        if (!opts.ManualHabilitado)
            throw new InvalidOperationException("Pagos manuales no están habilitados.");

        var metodo = req.Metodo.Trim();
        if (metodo is not ("ManualYape" or "ManualPlin"))
            throw new InvalidOperationException("Método inválido. Use ManualYape o ManualPlin.");

        if (string.IsNullOrWhiteSpace(req.ReferenciaOperacion))
            throw new InvalidOperationException("Indique el número de operación del yapeo/plin.");

        if (ctx.EsGratis || ctx.MontoMensual <= 0)
            throw new InvalidOperationException("Su plan no requiere pago en este momento.");

        var meses = req.Meses is >= 1 and <= 12 ? req.Meses : 1;
        var monto = req.Monto ?? ctx.MontoMensual * meses;
        if (monto <= 0)
            throw new InvalidOperationException("Monto inválido.");

        var refNorm = req.ReferenciaOperacion.Trim();
        if (await _context.RedPagos.AnyAsync(p =>
                p.ReferenciaOperacion == refNorm && p.Estado != "Rechazado"))
        {
            throw new InvalidOperationException("Esa operación ya fue registrada.");
        }

        var pago = new RedPago
        {
            IdRed = ctx.IdRed,
            IdWorkspace = ctx.IdWorkspace,
            Monto = monto,
            Moneda = ctx.Moneda,
            Meses = meses,
            Metodo = metodo,
            Estado = "Pendiente",
            ReferenciaOperacion = refNorm,
            IdUsuarioRegistro = user.Id,
            Notas = req.Notas?.Trim(),
            FechaRegistro = DateTime.Now
        };

        _context.RedPagos.Add(pago);
        await _context.SaveChangesAsync();

        if (opts.AutoAprobarManual)
            return await AprobarInternoAsync(pago, "Aprobado automáticamente.");

        return MapVm(pago, ctx.EtiquetaCliente);
    }

    public async Task<List<RedPagoVm>> ListarPendientesAsync()
    {
        var pagos = await _context.RedPagos.AsNoTracking()
            .Where(p => p.Estado == "Pendiente")
            .OrderByDescending(p => p.FechaRegistro)
            .ToListAsync();

        return await MapListAsync(pagos);
    }

    public async Task<List<RedPagoVm>> ListarPorRedAsync(int idRed)
    {
        var pagos = await _context.RedPagos.AsNoTracking()
            .Where(p => p.IdRed == idRed)
            .OrderByDescending(p => p.FechaRegistro)
            .Take(50)
            .ToListAsync();

        return await MapListAsync(pagos);
    }

    public async Task<List<RedPagoVm>> ListarPorWorkspaceAsync(int idWorkspace)
    {
        var pagos = await _context.RedPagos.AsNoTracking()
            .Where(p => p.IdWorkspace == idWorkspace)
            .OrderByDescending(p => p.FechaRegistro)
            .Take(50)
            .ToListAsync();

        return await MapListAsync(pagos);
    }

    public async Task<RedPagoVm> AprobarAsync(int idPago, string? notas = null)
    {
        var pago = await _context.RedPagos.FindAsync(idPago)
            ?? throw new InvalidOperationException("Pago no encontrado.");

        if (pago.Estado != "Pendiente")
            throw new InvalidOperationException($"El pago ya está en estado {pago.Estado}.");

        if (!string.IsNullOrWhiteSpace(notas))
            pago.Notas = string.IsNullOrWhiteSpace(pago.Notas) ? notas.Trim() : $"{pago.Notas} | {notas.Trim()}";

        return await AprobarInternoAsync(pago, notas);
    }

    public async Task<RedPagoVm> RechazarAsync(int idPago, string? motivo = null)
    {
        var pago = await _context.RedPagos.FindAsync(idPago)
            ?? throw new InvalidOperationException("Pago no encontrado.");

        if (pago.Estado != "Pendiente")
            throw new InvalidOperationException($"El pago ya está en estado {pago.Estado}.");

        pago.Estado = "Rechazado";
        pago.FechaProcesado = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(motivo))
            pago.Notas = string.IsNullOrWhiteSpace(pago.Notas) ? motivo.Trim() : $"{pago.Notas} | {motivo.Trim()}";

        await _context.SaveChangesAsync();
        var etiqueta = await EtiquetaPagoAsync(pago);
        return MapVm(pago, etiqueta);
    }

    public async Task ProcesarCulqiChargeAsync(string chargeId, int? idRed, int? idWorkspace, decimal monto, int meses, string? email)
    {
        if (await _context.RedPagos.AnyAsync(p => p.IdPasarela == chargeId))
            return;

        var moneda = SaasPricing.Moneda;
        var pago = new RedPago
        {
            IdRed = idRed,
            IdWorkspace = idWorkspace,
            Monto = monto,
            Moneda = moneda,
            Meses = meses,
            Metodo = "Culqi",
            Estado = "Completado",
            IdPasarela = chargeId,
            ReferenciaOperacion = chargeId,
            Notas = email != null ? $"Culqi — {email}" : "Culqi webhook",
            FechaRegistro = DateTime.Now,
            FechaProcesado = DateTime.Now
        };

        _context.RedPagos.Add(pago);
        await _context.SaveChangesAsync();

        if (idWorkspace.HasValue)
            await _licencias.ExtenderMesesProfesionalAsync(idWorkspace.Value, meses);
        else if (idRed.HasValue)
            await _licencias.ExtenderMesesAsync(idRed.Value, meses);
    }

    public async Task ProcesarCulqiChargeAsync(string chargeId, int idRed, decimal monto, int meses, string? email) =>
        await ProcesarCulqiChargeAsync(chargeId, idRed, null, monto, meses, email);

    public async Task<CulqiIniciarPagoVm> IniciarCulqiAsync(ApplicationUser user, int meses, bool usarOrden)
    {
        var (opts, ctx, monto, centimos) = await ValidarCulqiAsync(user, meses);
        var titulo = opts.RazonSocial ?? "UGKUM INNOVA — Licencia CRED";
        var email = user.Email ?? opts.EmailComprobante ?? "";

        var vm = new CulqiIniciarPagoVm
        {
            PublicKey = opts.CulqiPublicKey!,
            AmountCentimos = centimos,
            Monto = monto,
            Meses = meses,
            Titulo = titulo,
            EmailSugerido = email,
            Modo = usarOrden ? "order" : "token"
        };

        if (usarOrden)
        {
            var refId = ctx.IdWorkspace ?? ctx.IdRed ?? 0;
            var orderNumber = $"LIC-{refId}-{DateTime.UtcNow:yyyyMMddHHmmss}";
            var orden = await _culqi.CrearOrdenAsync(opts.CulqiSecretKey!, new CulqiOrderBody
            {
                Amount = centimos,
                CurrencyCode = "PEN",
                Description = $"Licencia CRED {meses} mes(es) — {ctx.EtiquetaCliente}",
                OrderNumber = orderNumber,
                ExpirationDate = (int)DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds(),
                ClientDetails = new CulqiClientDetails { Email = email },
                Metadata = Meta(ctx, meses)
            });
            vm.OrderId = orden.Id;
        }

        return vm;
    }

    public async Task<RedPagoVm> ConfirmarCargoCulqiAsync(ApplicationUser user, CulqiCargoRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.TokenId))
            throw new InvalidOperationException("Token Culqi requerido.");

        var (opts, ctx, monto, centimos) = await ValidarCulqiAsync(user, req.Meses);
        var email = req.Email?.Trim() ?? user.Email ?? opts.EmailComprobante ?? "cliente@ugkum.pe";

        var cargo = await _culqi.CrearCargoAsync(opts.CulqiSecretKey!, new CulqiChargeBody
        {
            Amount = centimos,
            CurrencyCode = "PEN",
            Email = email,
            SourceId = req.TokenId.Trim(),
            Description = $"Licencia CRED {req.Meses} mes(es)",
            Metadata = Meta(ctx, req.Meses)
        });

        if (cargo.Id == null)
            throw new InvalidOperationException("Culqi no devolvió ID de cargo.");

        if (cargo.Outcome?.Type != null && cargo.Outcome.Type != "venta_exitosa")
            throw new InvalidOperationException(cargo.Outcome.UserMessage ?? cargo.Outcome.MerchantMessage ?? "Pago rechazado por el banco.");

        await ProcesarCulqiChargeAsync(cargo.Id, ctx.IdRed, ctx.IdWorkspace, monto, req.Meses, email);
        var pago = await _context.RedPagos.AsNoTracking().FirstAsync(p => p.IdPasarela == cargo.Id);
        return MapVm(pago, ctx.EtiquetaCliente);
    }

    public async Task<RedPagoVm> ConfirmarOrdenCulqiAsync(ApplicationUser user, CulqiOrdenConfirmarRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.OrderId))
            throw new InvalidOperationException("ID de orden Culqi requerido.");

        var opts = await _config.ObtenerSettingsAsync();
        if (!opts.CulqiHabilitado || string.IsNullOrWhiteSpace(opts.CulqiSecretKey))
            throw new InvalidOperationException("Culqi no está configurado.");

        if (await _context.RedPagos.AnyAsync(p => p.IdPasarela == req.OrderId && p.Estado == "Completado"))
        {
            var existente = await _context.RedPagos.AsNoTracking().FirstAsync(p => p.IdPasarela == req.OrderId);
            return MapVm(existente, await EtiquetaPagoAsync(existente));
        }

        var orden = await _culqi.ConsultarOrdenAsync(opts.CulqiSecretKey, req.OrderId.Trim());
        if (!EsOrdenPagada(orden.State))
            throw new InvalidOperationException("El pago aún no está confirmado. Espere unos segundos e intente de nuevo.");

        var ctx = await ResolverContextoPagoAsync(user);
        var montoOrden = orden.Amount / 100m;
        var monto = montoOrden > 0 ? montoOrden : ctx.MontoMensual * req.Meses;
        await ProcesarCulqiChargeAsync(req.OrderId.Trim(), ctx.IdRed, ctx.IdWorkspace, monto, req.Meses, user.Email);
        var pago = await _context.RedPagos.AsNoTracking().FirstAsync(p => p.IdPasarela == req.OrderId);
        return MapVm(pago, ctx.EtiquetaCliente);
    }

    private sealed record PagoContext(
        int? IdRed,
        int? IdWorkspace,
        decimal MontoMensual,
        string Moneda,
        bool EsGratis,
        string EtiquetaCliente);

    private async Task<PagoContext> ResolverContextoPagoAsync(ApplicationUser user)
    {
        if (user.IdWorkspace.HasValue)
        {
            var ws = await _context.Workspaces.AsNoTracking()
                .FirstOrDefaultAsync(w => w.IdWorkspace == user.IdWorkspace);
            var psub = await _context.ProfesionalSuscripciones.FindAsync(user.IdWorkspace.Value);
            var monto = psub?.MontoMensual > 0 ? psub.MontoMensual : SaasPricing.MontoProfesionalMensual;
            return new PagoContext(
                null,
                user.IdWorkspace,
                monto,
                psub?.Moneda ?? SaasPricing.Moneda,
                psub?.EsGratis ?? false,
                ws?.Nombre ?? "Plan Profesional");
        }

        if (!user.IdRed.HasValue)
            throw new InvalidOperationException("Su usuario no está asociado a una red ni workspace.");

        var sub = await _licencias.AsegurarSuscripcionAsync(user.IdRed.Value);
        var red = await _context.Redes.AsNoTracking().FirstAsync(r => r.IdRed == user.IdRed);
        return new PagoContext(user.IdRed, null, sub.MontoMensual, sub.Moneda, sub.EsGratis, red.Nombre);
    }

    private async Task<(SaasPagoSettings opts, PagoContext ctx, decimal monto, int centimos)> ValidarCulqiAsync(
        ApplicationUser user, int meses)
    {
        var ctx = await ResolverContextoPagoAsync(user);
        var opts = await _config.ObtenerSettingsAsync();
        if (!opts.CulqiHabilitado || string.IsNullOrWhiteSpace(opts.CulqiPublicKey) || string.IsNullOrWhiteSpace(opts.CulqiSecretKey))
            throw new InvalidOperationException("Culqi no está configurado. SuperAdmin debe completar Cobro y pagos.");

        if (meses is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(meses), "Meses debe ser entre 1 y 12.");

        if (ctx.EsGratis && ctx.IdWorkspace == null)
            throw new InvalidOperationException("Esta licencia no requiere pago.");

        var monto = ctx.MontoMensual * meses;
        var centimos = MontoCentimos(monto);
        if (centimos < 100)
            throw new InvalidOperationException("Monto mínimo Culqi: S/ 1.00");

        return (opts, ctx, monto, centimos);
    }

    private static int MontoCentimos(decimal soles) =>
        (int)Math.Round(soles * 100m, MidpointRounding.AwayFromZero);

    private static Dictionary<string, string> Meta(PagoContext ctx, int meses)
    {
        var d = new Dictionary<string, string> { ["meses"] = meses.ToString() };
        if (ctx.IdRed.HasValue) d["id_red"] = ctx.IdRed.Value.ToString();
        if (ctx.IdWorkspace.HasValue) d["id_workspace"] = ctx.IdWorkspace.Value.ToString();
        return d;
    }

    private static bool EsOrdenPagada(string? state) =>
        state is "paid" or "confirmado" or "confirmed";

    private static PagoOpcionesVm MapOpciones(SaasPagoSettings opts, bool puedePagar) => new()
    {
        PuedePagar = puedePagar,
        ManualHabilitado = opts.ManualHabilitado,
        CulqiHabilitado = opts.CulqiHabilitado && !string.IsNullOrWhiteSpace(opts.CulqiPublicKey),
        CulqiPublicKey = opts.CulqiPublicKey,
        NumeroYape = opts.NumeroYape,
        NumeroPlin = opts.NumeroPlin,
        TitularCuenta = opts.TitularCuenta,
        RazonSocial = opts.RazonSocial,
        InstruccionesCliente = opts.InstruccionesCliente
    };

    private async Task<RedPagoVm> AprobarInternoAsync(RedPago pago, string? notas)
    {
        pago.Estado = "Completado";
        pago.FechaProcesado = DateTime.Now;
        await _context.SaveChangesAsync();

        if (pago.IdWorkspace.HasValue)
            await _licencias.ExtenderMesesProfesionalAsync(pago.IdWorkspace.Value, pago.Meses);
        else if (pago.IdRed.HasValue)
            await _licencias.ExtenderMesesAsync(pago.IdRed.Value, pago.Meses);

        return MapVm(pago, await EtiquetaPagoAsync(pago));
    }

    private static string? ConstruirInstruccionesProfesional(decimal monto, SaasPagoSettings opts)
    {
        if (!opts.ManualHabilitado) return opts.InstruccionesCliente;
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(opts.NumeroYape)) partes.Add($"Yape: {opts.NumeroYape}");
        if (!string.IsNullOrWhiteSpace(opts.NumeroPlin)) partes.Add($"Plin: {opts.NumeroPlin}");
        var titular = opts.RazonSocial ?? opts.TitularCuenta ?? "UGKUM INNOVA";
        return $"Pague S/ {monto:N2}/mes a {titular} ({string.Join(" · ", partes)}). Registre el número de operación.";
    }

    private static string? ConstruirInstrucciones(RedSuscripcion sub, SaasPagoSettings opts)
    {
        if (!opts.ManualHabilitado) return opts.InstruccionesCliente;

        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(opts.NumeroYape))
            partes.Add($"Yape: {opts.NumeroYape}");
        if (!string.IsNullOrWhiteSpace(opts.NumeroPlin))
            partes.Add($"Plin: {opts.NumeroPlin}");

        var titular = opts.RazonSocial ?? opts.TitularCuenta ?? "UGKUM INNOVA";
        if (partes.Count == 0)
            return opts.InstruccionesCliente ?? "Contacte a UGKUM INNOVA para datos de pago.";

        var baseText = $"Pague S/ {sub.MontoMensual:N2} a {titular} ({string.Join(" · ", partes)}). Registre el número de operación.";
        return string.IsNullOrWhiteSpace(opts.InstruccionesCliente)
            ? baseText
            : $"{baseText} {opts.InstruccionesCliente}";
    }

    private async Task<string> EtiquetaPagoAsync(RedPago pago)
    {
        if (pago.IdWorkspace.HasValue)
        {
            var ws = await _context.Workspaces.AsNoTracking()
                .FirstOrDefaultAsync(w => w.IdWorkspace == pago.IdWorkspace);
            return ws?.Nombre ?? "Plan Profesional";
        }
        if (pago.IdRed.HasValue)
        {
            var red = await _context.Redes.AsNoTracking().FirstOrDefaultAsync(r => r.IdRed == pago.IdRed);
            return red?.Nombre ?? "Red";
        }
        return "UGKUM INNOVA";
    }

    private async Task<List<RedPagoVm>> MapListAsync(List<RedPago> pagos)
    {
        if (pagos.Count == 0) return [];
        var result = new List<RedPagoVm>(pagos.Count);
        foreach (var p in pagos)
            result.Add(MapVm(p, await EtiquetaPagoAsync(p)));
        return result;
    }

    private static RedPagoVm MapVm(RedPago p, string nombreRed) => new()
    {
        Id = p.Id,
        IdRed = p.IdRed,
        IdWorkspace = p.IdWorkspace,
        NombreRed = nombreRed,
        Monto = p.Monto,
        Moneda = p.Moneda,
        Meses = p.Meses,
        Metodo = p.Metodo,
        Estado = p.Estado,
        ReferenciaOperacion = p.ReferenciaOperacion,
        IdPasarela = p.IdPasarela,
        Notas = p.Notas,
        FechaRegistro = p.FechaRegistro,
        FechaProcesado = p.FechaProcesado
    };
}
