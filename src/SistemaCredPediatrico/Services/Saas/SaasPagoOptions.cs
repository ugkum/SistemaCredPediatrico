namespace SistemaCredPediatrico.Services.Saas;

public class SaasPagoOptions
{
    public const string SectionName = "SaasPago";

    /// <summary>Yape/Plin manual: cliente paga y registra operación; SuperAdmin aprueba.</summary>
    public bool ManualHabilitado { get; set; } = true;

    public string? NumeroYape { get; set; }
    public string? NumeroPlin { get; set; }
    public string? TitularCuenta { get; set; } = "UGKUM INNOVA";

    /// <summary>Si true, al registrar Yape/Plin se extiende licencia sin esperar SuperAdmin.</summary>
    public bool AutoAprobarManual { get; set; }

    /// <summary>Culqi: tarjetas, Yape vía API, PagoEfectivo. Requiere comercio afiliado.</summary>
    public bool CulqiHabilitado { get; set; }

    public string? CulqiPublicKey { get; set; }
    public string? CulqiSecretKey { get; set; }
}
