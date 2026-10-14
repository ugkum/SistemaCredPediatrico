using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Saas;

namespace SistemaCredPediatrico.Services.Interfaces;

public interface ISaasConfiguracionService
{
    Task<SaasConfiguracionPagoVm> ObtenerParaAdminAsync();
    Task<SaasConfiguracionPagoVm> GuardarAsync(SaasConfiguracionPagoGuardarRequest req);
    Task<SaasPagoSettings> ObtenerSettingsAsync();
}

/// <summary>Configuración efectiva de pagos (BD + fallback appsettings).</summary>
public class SaasPagoSettings
{
    public bool ManualHabilitado { get; set; }
    public string? NumeroYape { get; set; }
    public string? NumeroPlin { get; set; }
    public string? TitularCuenta { get; set; }
    public bool AutoAprobarManual { get; set; }
    public bool CulqiHabilitado { get; set; }
    public string? CulqiPublicKey { get; set; }
    public string? CulqiSecretKey { get; set; }
    public string? Ruc { get; set; }
    public string? RazonSocial { get; set; }
    public string Banco { get; set; } = "BCP";
    public string? NumeroCuenta { get; set; }
    public string? Cci { get; set; }
    public string? EmailComprobante { get; set; }
    public string? InstruccionesCliente { get; set; }
}
