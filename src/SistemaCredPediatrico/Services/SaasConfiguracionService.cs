using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Saas;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;
using SistemaCredPediatrico.Services.Saas;

namespace SistemaCredPediatrico.Services;

public class SaasConfiguracionService : ISaasConfiguracionService
{
    private readonly DatabaseContext _context;
    private readonly SaasPagoOptions _fallback;

    public SaasConfiguracionService(DatabaseContext context, IOptions<SaasPagoOptions> fallback)
    {
        _context = context;
        _fallback = fallback.Value;
    }

    public async Task<SaasConfiguracionPagoVm> ObtenerParaAdminAsync()
    {
        try
        {
            var cfg = await AsegurarAsync();
            return MapAdmin(cfg);
        }
        catch (Exception ex) when (EsEsquemaSaasPendiente(ex))
        {
            return MapAdminDesdeFallback(
                "Tablas de pagos aún no están listas. Espere 1 minuto tras el despliegue y pulse Recargar.");
        }
    }

    public async Task<SaasConfiguracionPagoVm> GuardarAsync(SaasConfiguracionPagoGuardarRequest req)
    {
        SaasConfiguracionPago cfg;
        try
        {
            cfg = await AsegurarAsync();
        }
        catch (Exception ex) when (EsEsquemaSaasPendiente(ex))
        {
            throw new InvalidOperationException(
                "No se puede guardar: las tablas SaaS aún no existen. Espere a que terminen las migraciones y recargue la página.",
                ex);
        }

        cfg.Ruc = TrimOrNull(req.Ruc);
        cfg.RazonSocial = TrimOrNull(req.RazonSocial);
        cfg.TitularCuenta = TrimOrNull(req.TitularCuenta) ?? "UGKUM INNOVA";
        cfg.Banco = string.IsNullOrWhiteSpace(req.Banco) ? "BCP" : req.Banco.Trim();
        cfg.NumeroCuenta = TrimOrNull(req.NumeroCuenta);
        cfg.Cci = TrimOrNull(req.Cci);
        cfg.EmailComprobante = TrimOrNull(req.EmailComprobante);

        cfg.ManualHabilitado = req.ManualHabilitado;
        cfg.NumeroYape = TrimOrNull(req.NumeroYape);
        cfg.NumeroPlin = TrimOrNull(req.NumeroPlin);
        cfg.AutoAprobarManual = req.AutoAprobarManual;

        cfg.CulqiHabilitado = req.CulqiHabilitado;
        cfg.CulqiPublicKey = TrimOrNull(req.CulqiPublicKey);
        if (!string.IsNullOrWhiteSpace(req.CulqiSecretKey) && req.CulqiSecretKey != "********")
            cfg.CulqiSecretKey = req.CulqiSecretKey.Trim();

        cfg.InstruccionesCliente = TrimOrNull(req.InstruccionesCliente);
        cfg.FechaActualizacion = DateTime.Now;

        await _context.SaveChangesAsync();
        return MapAdmin(cfg);
    }

    public async Task<SaasPagoSettings> ObtenerSettingsAsync()
    {
        try
        {
            var cfg = await _context.SaasConfiguracionPagos.AsNoTracking()
                .FirstOrDefaultAsync();

            if (cfg == null)
                return MapSettingsDesdeFallback();

            return new SaasPagoSettings
            {
                ManualHabilitado = cfg.ManualHabilitado,
                NumeroYape = cfg.NumeroYape,
                NumeroPlin = cfg.NumeroPlin,
                TitularCuenta = cfg.TitularCuenta ?? "UGKUM INNOVA",
                AutoAprobarManual = cfg.AutoAprobarManual,
                CulqiHabilitado = cfg.CulqiHabilitado,
                CulqiPublicKey = cfg.CulqiPublicKey,
                CulqiSecretKey = cfg.CulqiSecretKey,
                Ruc = cfg.Ruc,
                RazonSocial = cfg.RazonSocial,
                Banco = cfg.Banco,
                NumeroCuenta = cfg.NumeroCuenta,
                Cci = cfg.Cci,
                EmailComprobante = cfg.EmailComprobante,
                InstruccionesCliente = cfg.InstruccionesCliente
            };
        }
        catch (Exception ex) when (EsEsquemaSaasPendiente(ex))
        {
            return MapSettingsDesdeFallback();
        }
    }

    private async Task<SaasConfiguracionPago> AsegurarAsync()
    {
        var cfg = await _context.SaasConfiguracionPagos.FirstOrDefaultAsync();
        if (cfg != null) return cfg;

        cfg = new SaasConfiguracionPago
        {
            ManualHabilitado = _fallback.ManualHabilitado,
            NumeroYape = _fallback.NumeroYape,
            NumeroPlin = _fallback.NumeroPlin,
            TitularCuenta = _fallback.TitularCuenta ?? "UGKUM INNOVA",
            AutoAprobarManual = _fallback.AutoAprobarManual,
            CulqiHabilitado = _fallback.CulqiHabilitado,
            CulqiPublicKey = _fallback.CulqiPublicKey,
            CulqiSecretKey = _fallback.CulqiSecretKey,
            FechaActualizacion = DateTime.Now
        };
        _context.SaasConfiguracionPagos.Add(cfg);
        await _context.SaveChangesAsync();
        return cfg;
    }

    private SaasPagoSettings MapSettingsDesdeFallback() => new()
    {
        ManualHabilitado = _fallback.ManualHabilitado,
        NumeroYape = _fallback.NumeroYape,
        NumeroPlin = _fallback.NumeroPlin,
        TitularCuenta = _fallback.TitularCuenta ?? "UGKUM INNOVA",
        AutoAprobarManual = _fallback.AutoAprobarManual,
        CulqiHabilitado = _fallback.CulqiHabilitado,
        CulqiPublicKey = _fallback.CulqiPublicKey,
        CulqiSecretKey = _fallback.CulqiSecretKey,
        Banco = "BCP"
    };

    private SaasConfiguracionPagoVm MapAdminDesdeFallback(string? aviso) => new()
    {
        TitularCuenta = _fallback.TitularCuenta ?? "UGKUM INNOVA",
        Banco = "BCP",
        ManualHabilitado = _fallback.ManualHabilitado,
        NumeroYape = _fallback.NumeroYape,
        NumeroPlin = _fallback.NumeroPlin,
        AutoAprobarManual = _fallback.AutoAprobarManual,
        CulqiHabilitado = _fallback.CulqiHabilitado,
        CulqiPublicKey = _fallback.CulqiPublicKey,
        TieneCulqiSecretKey = !string.IsNullOrEmpty(_fallback.CulqiSecretKey),
        CulqiListo = _fallback.CulqiHabilitado
            && !string.IsNullOrWhiteSpace(_fallback.CulqiPublicKey)
            && !string.IsNullOrWhiteSpace(_fallback.CulqiSecretKey),
        ManualListo = _fallback.ManualHabilitado
            && (!string.IsNullOrWhiteSpace(_fallback.NumeroYape) || !string.IsNullOrWhiteSpace(_fallback.NumeroPlin)),
        Aviso = aviso,
        SoloLecturaFallback = true
    };

    private static SaasConfiguracionPagoVm MapAdmin(SaasConfiguracionPago c) => new()
    {
        Ruc = c.Ruc,
        RazonSocial = c.RazonSocial,
        TitularCuenta = c.TitularCuenta,
        Banco = c.Banco,
        NumeroCuenta = c.NumeroCuenta,
        Cci = c.Cci,
        EmailComprobante = c.EmailComprobante,
        ManualHabilitado = c.ManualHabilitado,
        NumeroYape = c.NumeroYape,
        NumeroPlin = c.NumeroPlin,
        AutoAprobarManual = c.AutoAprobarManual,
        CulqiHabilitado = c.CulqiHabilitado,
        CulqiPublicKey = c.CulqiPublicKey,
        CulqiSecretKeyEnmascarada = string.IsNullOrEmpty(c.CulqiSecretKey) ? null : "********",
        TieneCulqiSecretKey = !string.IsNullOrEmpty(c.CulqiSecretKey),
        InstruccionesCliente = c.InstruccionesCliente,
        FechaActualizacion = c.FechaActualizacion,
        CulqiListo = c.CulqiHabilitado && !string.IsNullOrWhiteSpace(c.CulqiPublicKey) && !string.IsNullOrWhiteSpace(c.CulqiSecretKey),
        ManualListo = c.ManualHabilitado && (!string.IsNullOrWhiteSpace(c.NumeroYape) || !string.IsNullOrWhiteSpace(c.NumeroPlin))
    };

    private static bool EsEsquemaSaasPendiente(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
        {
            if (e is SqlException sql && (sql.Number == 208 || sql.Number == 4060))
                return true;

            var msg = e.Message;
            if (msg.Contains("SaasConfiguracionPagos", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("Invalid object name", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("Cannot insert explicit value for identity column", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string? TrimOrNull(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
