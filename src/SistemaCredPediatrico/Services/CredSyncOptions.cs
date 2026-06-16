namespace SistemaCredPediatrico.Services;

public class CredSyncOptions
{
    public const string SectionName = "CredSync";

    /// <summary>Sincronización automática de staging HIS → CRED.</summary>
    public bool Habilitado { get; set; } = true;

    /// <summary>Intervalo entre ciclos (minutos). Default: 120 = 2 horas.</summary>
    public int IntervaloMinutos { get; set; } = 120;

    /// <summary>Espera inicial tras arrancar la app antes del primer ciclo.</summary>
    public int RetardoInicioMinutos { get; set; } = 3;

    /// <summary>Pacientes a materializar por ciclo si faltan alertas en caché.</summary>
    public int MaterializarLote { get; set; } = 250;

    /// <summary>Minutos de caché en memoria para eventos del calendario.</summary>
    public int CacheCalendarioMinutos { get; set; } = 3;
}
