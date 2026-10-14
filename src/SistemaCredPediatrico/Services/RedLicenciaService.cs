using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class RedLicenciaService : IRedLicenciaService
{
    private const int DiasAviso = 14;
    private readonly DatabaseContext _context;

    public RedLicenciaService(DatabaseContext context) => _context = context;

    public async Task<List<RedLicenciaVm>> ListarAsync(string? busqueda = null)
    {
        var query = _context.Redes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var b = busqueda.Trim();
            query = query.Where(r => r.Nombre.Contains(b) || r.Region.Contains(b));
        }

        var redes = await query.OrderBy(r => r.Nombre).ToListAsync();
        var subs = await _context.RedSuscripciones.ToDictionaryAsync(s => s.IdRed);
        var result = new List<RedLicenciaVm>();

        foreach (var red in redes)
        {
            if (!subs.TryGetValue(red.IdRed, out var sub))
                sub = await CrearDefaultAsync(red.IdRed);

            result.Add(await MapVmAsync(red, sub));
        }

        return result;
    }

    public async Task<RedLicenciaVm?> ObtenerAsync(int idRed)
    {
        var red = await _context.Redes.AsNoTracking().FirstOrDefaultAsync(r => r.IdRed == idRed);
        if (red == null) return null;
        var sub = await AsegurarSuscripcionAsync(idRed);
        return await MapVmAsync(red, sub);
    }

    public async Task<RedSuscripcion> GuardarAsync(int idRed, RedLicenciaGuardarRequest req)
    {
        if (!await _context.Redes.AnyAsync(r => r.IdRed == idRed))
            throw new InvalidOperationException("Red no encontrada.");

        var sub = await AsegurarSuscripcionAsync(idRed);
        sub.Plan = req.Plan.Trim();
        sub.Estado = req.Estado.Trim();
        sub.EsGratis = req.EsGratis;
        sub.FechaInicio = req.FechaInicio?.Date;
        sub.FechaFin = req.FechaFin?.Date;
        sub.MontoMensual = req.MontoMensual;
        sub.Moneda = string.IsNullOrWhiteSpace(req.Moneda) ? "PEN" : req.Moneda.Trim().ToUpperInvariant();
        sub.Notas = req.Notas?.Trim();
        sub.FechaActualizacion = DateTime.Now;

        if (sub.EsGratis)
            sub.Estado = "Activo";

        await _context.SaveChangesAsync();
        return sub;
    }

    public async Task<RedSuscripcion> ExtenderMesesAsync(int idRed, int meses)
    {
        if (meses < 1 || meses > 36)
            throw new ArgumentOutOfRangeException(nameof(meses), "Meses debe ser entre 1 y 36.");

        var sub = await AsegurarSuscripcionAsync(idRed);
        var hoy = DateTime.Today;
        var baseDate = sub.FechaFin.HasValue && sub.FechaFin.Value >= hoy ? sub.FechaFin.Value : hoy;
        sub.FechaFin = baseDate.AddMonths(meses);
        sub.FechaInicio ??= hoy;
        if (sub.Estado is "Vencido" or "Suspendido")
            sub.Estado = sub.EsGratis ? "Activo" : "Activo";
        sub.FechaActualizacion = DateTime.Now;
        await _context.SaveChangesAsync();
        return sub;
    }

    public async Task<ProfesionalSuscripcion> ExtenderMesesProfesionalAsync(int idWorkspace, int meses)
    {
        if (meses < 1 || meses > 36)
            throw new ArgumentOutOfRangeException(nameof(meses), "Meses debe ser entre 1 y 36.");

        var sub = await _context.ProfesionalSuscripciones.FindAsync(idWorkspace)
                  ?? throw new InvalidOperationException("Suscripción Profesional no encontrada.");

        var hoy = DateTime.Today;
        var baseDate = sub.FechaFin.HasValue && sub.FechaFin.Value >= hoy ? sub.FechaFin.Value : hoy;
        sub.FechaFin = baseDate.AddMonths(meses);
        sub.FechaInicio ??= hoy;
        sub.EsGratis = false;
        sub.Estado = "Activo";
        sub.MontoMensual = SaasPricing.MontoProfesionalMensual;
        sub.FechaActualizacion = DateTime.Now;
        await _context.SaveChangesAsync();
        return sub;
    }

    public async Task<RedSuscripcion> CambiarSuspensionAsync(int idRed, bool suspendido)
    {
        var sub = await AsegurarSuscripcionAsync(idRed);
        sub.Estado = suspendido ? "Suspendido" : (sub.EsGratis ? "Activo" : DerivarEstadoPorFecha(sub));
        sub.FechaActualizacion = DateTime.Now;
        await _context.SaveChangesAsync();
        return sub;
    }

    public async Task<LicenciaAccesoVm> EvaluarAccesoAsync(ApplicationUser user, string? rol)
    {
        if (rol == "SuperAdmin")
        {
            return new LicenciaAccesoVm
            {
                PuedeAcceder = true,
                EsSuperAdmin = true
            };
        }

        if (rol == "Profesional")
            return await EvaluarAccesoProfesionalAsync(user);

        if (!user.IdRed.HasValue)
        {
            return new LicenciaAccesoVm { PuedeAcceder = true };
        }

        var red = await _context.Redes.AsNoTracking().FirstOrDefaultAsync(r => r.IdRed == user.IdRed);
        if (red == null || !red.Activo)
        {
            return Bloqueo(false, null, null, "La red asignada a su cuenta no está activa. Contacte a UGKUM INNOVA.");
        }

        var sub = await AsegurarSuscripcionAsync(user.IdRed.Value);
        var dias = DiasRestantes(sub);
        var esResponsable = rol is "JefeRed" or "Enterprise";

        if (sub.Estado == "Suspendido")
        {
            return Bloqueo(
                esResponsable,
                red,
                sub,
                esResponsable
                    ? "Servicio suspendido por falta de pago. Renueve la licencia para continuar."
                    : "El servicio de su red está suspendido. Contacte al Jefe de Red o a UGKUM INNOVA.");
        }

        if (!sub.EsGratis && sub.FechaFin.HasValue && sub.FechaFin.Value.Date < DateTime.Today)
        {
            if (sub.Estado != "Vencido")
            {
                sub.Estado = "Vencido";
                sub.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            return Bloqueo(
                esResponsable,
                red,
                sub,
                esResponsable
                    ? $"Licencia vencida el {sub.FechaFin:dd/MM/yyyy}. Renueve para continuar usando el sistema."
                    : "La licencia de su red ha vencido. Contacte al Jefe de Red.");
        }

        var vm = new LicenciaAccesoVm
        {
            PuedeAcceder = true,
            EsResponsablePago = esResponsable,
            IdRed = red.IdRed,
            NombreRed = red.Nombre,
            Plan = sub.Plan,
            Estado = sub.Estado,
            EsGratis = sub.EsGratis,
            MontoMensual = sub.MontoMensual,
            DiasRestantes = dias
        };

        if (sub.EsGratis)
        {
            vm.NivelBanner = "info";
            vm.MensajeBanner = $"Licencia cortesía UGKUM INNOVA — Red {red.Nombre}.";
            return vm;
        }

        if (dias.HasValue && dias.Value <= DiasAviso)
        {
            vm.NivelBanner = dias.Value <= 3 ? "danger" : "warning";
            vm.MensajeBanner = esResponsable
                ? $"Licencia vence en {dias} día(s) ({sub.FechaFin:dd/MM/yyyy}). Renueve con UGKUM INNOVA."
                : $"Licencia de la red vence en {dias} día(s). Informe al Jefe de Red.";
        }
        else if (sub.Estado == "Prueba")
        {
            vm.NivelBanner = "warning";
            vm.MensajeBanner = esResponsable
                ? $"Periodo de prueba — {dias ?? 0} día(s) restantes."
                : $"Red en periodo de prueba — {dias ?? 0} día(s) restantes.";
        }

        return vm;
    }

    public async Task<RedSuscripcion> AsegurarSuscripcionAsync(int idRed)
    {
        var sub = await _context.RedSuscripciones.FindAsync(idRed);
        if (sub != null) return sub;
        return await CrearDefaultAsync(idRed);
    }

    private async Task<RedSuscripcion> CrearDefaultAsync(int idRed)
    {
        var sub = new RedSuscripcion
        {
            IdRed = idRed,
            Plan = "Basico",
            Estado = "Prueba",
            EsGratis = true,
            FechaInicio = DateTime.Today,
            FechaFin = DateTime.Today.AddMonths(3),
            MontoMensual = 0,
            Moneda = "PEN",
            Notas = "Creada automáticamente — ajuste plan y cobro en Licencias.",
            FechaActualizacion = DateTime.Now
        };
        _context.RedSuscripciones.Add(sub);
        await _context.SaveChangesAsync();
        return sub;
    }

    private async Task<RedLicenciaVm> MapVmAsync(Red red, RedSuscripcion sub)
    {
        var idMicros = await _context.Microredes.AsNoTracking()
            .Where(m => m.IdRed == red.IdRed)
            .Select(m => m.IdMicrored)
            .ToListAsync();

        var ipressIds = idMicros.Count == 0
            ? new List<int>()
            : await _context.IpressList.AsNoTracking()
                .Where(i => idMicros.Contains(i.IdMicrored))
                .Select(i => i.IdIpress)
                .ToListAsync();

        return new RedLicenciaVm
        {
            IdRed = red.IdRed,
            NombreRed = red.Nombre,
            Region = red.Region,
            Plan = sub.Plan,
            Estado = sub.Estado,
            EsGratis = sub.EsGratis,
            FechaInicio = sub.FechaInicio,
            FechaFin = sub.FechaFin,
            MontoMensual = sub.MontoMensual,
            Moneda = sub.Moneda,
            Notas = sub.Notas,
            DiasRestantes = DiasRestantes(sub),
            Usuarios = await _context.Users.CountAsync(u => u.IdRed == red.IdRed && u.Activo),
            Microredes = idMicros.Count,
            Ipress = ipressIds.Count,
            Pacientes = ipressIds.Count == 0
                ? 0
                : await _context.Pacientes.CountAsync(p => p.IdIpress != null && ipressIds.Contains(p.IdIpress.Value))
        };
    }

    private static int? DiasRestantes(RedSuscripcion sub)
    {
        if (!sub.FechaFin.HasValue) return null;
        return (sub.FechaFin.Value.Date - DateTime.Today).Days;
    }

    private static string DerivarEstadoPorFecha(RedSuscripcion sub)
    {
        if (sub.EsGratis) return "Activo";
        if (sub.FechaFin.HasValue && sub.FechaFin.Value.Date < DateTime.Today) return "Vencido";
        return sub.Estado == "Prueba" ? "Prueba" : "Activo";
    }

    private static LicenciaAccesoVm Bloqueo(bool esResponsable, Red? red, RedSuscripcion? sub, string mensaje) =>
        new()
        {
            PuedeAcceder = false,
            EsResponsablePago = esResponsable,
            RequiereRenovacion = esResponsable,
            IdRed = red?.IdRed,
            NombreRed = red?.Nombre,
            Plan = sub?.Plan,
            Estado = sub?.Estado,
            EsGratis = sub?.EsGratis ?? false,
            MontoMensual = sub?.MontoMensual,
            DiasRestantes = sub != null ? DiasRestantes(sub) : null,
            MensajeBloqueo = mensaje
        };

    private async Task<LicenciaAccesoVm> EvaluarAccesoProfesionalAsync(ApplicationUser user)
    {
        if (!user.IdWorkspace.HasValue)
        {
            return Bloqueo(true, null, null,
                "Su cuenta Profesional no tiene espacio de trabajo. Contacte a soporte UGKUM INNOVA.");
        }

        var ws = await _context.Workspaces.AsNoTracking()
            .FirstOrDefaultAsync(w => w.IdWorkspace == user.IdWorkspace);
        if (ws == null || !ws.Activo)
        {
            return Bloqueo(true, null, null, "Su espacio de trabajo no está activo.");
        }

        var sub = await _context.ProfesionalSuscripciones.FindAsync(user.IdWorkspace.Value)
                  ?? await CrearSuscripcionProfesionalDefaultAsync(user.IdWorkspace.Value);

        if (sub.Estado == "Suspendido")
        {
            return new LicenciaAccesoVm
            {
                PuedeAcceder = false,
                EsResponsablePago = true,
                RequiereRenovacion = true,
                Plan = sub.Plan,
                Estado = sub.Estado,
                MensajeBloqueo = "Suscripción suspendida. Renueve para continuar."
            };
        }

        var dias = DiasRestantesProfesional(sub);
        if (!sub.EsGratis && sub.FechaFin.HasValue && sub.FechaFin.Value.Date < DateTime.Today)
        {
            if (sub.Estado != "Vencido")
            {
                sub.Estado = "Vencido";
                sub.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            return new LicenciaAccesoVm
            {
                PuedeAcceder = false,
                EsResponsablePago = true,
                RequiereRenovacion = true,
                Plan = sub.Plan,
                Estado = sub.Estado,
                MontoMensual = sub.MontoMensual,
                MensajeBloqueo = $"Licencia vencida el {sub.FechaFin:dd/MM/yyyy}. Renueve su plan Profesional."
            };
        }

        var vm = new LicenciaAccesoVm
        {
            PuedeAcceder = true,
            EsResponsablePago = true,
            Plan = sub.Plan,
            Estado = sub.Estado,
            EsGratis = sub.EsGratis,
            MontoMensual = sub.MontoMensual,
            DiasRestantes = dias
        };

        if (sub.EsGratis)
        {
            vm.NivelBanner = "info";
            vm.MensajeBanner = $"Plan Profesional — periodo de prueba ({dias ?? 0} día(s) restantes).";
        }
        else if (dias.HasValue && dias.Value <= DiasAviso)
        {
            vm.NivelBanner = dias.Value <= 3 ? "danger" : "warning";
            vm.MensajeBanner = $"Su plan vence en {dias} día(s) ({sub.FechaFin:dd/MM/yyyy}).";
        }

        return vm;
    }

    private async Task<ProfesionalSuscripcion> CrearSuscripcionProfesionalDefaultAsync(int idWorkspace)
    {
        var sub = new ProfesionalSuscripcion
        {
            IdWorkspace = idWorkspace,
            Plan = "Profesional",
            Estado = "Prueba",
            EsGratis = true,
            FechaInicio = DateTime.Today,
            FechaFin = DateTime.Today.AddDays(30),
            MontoMensual = SaasPricing.MontoProfesionalMensual,
            FechaActualizacion = DateTime.Now
        };
        _context.ProfesionalSuscripciones.Add(sub);
        await _context.SaveChangesAsync();
        return sub;
    }

    private static int? DiasRestantesProfesional(ProfesionalSuscripcion sub)
    {
        if (!sub.FechaFin.HasValue) return null;
        return (sub.FechaFin.Value.Date - DateTime.Today).Days;
    }
}
