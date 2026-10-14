namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Calendario COQUITO CRED &lt;1 año (NTS 213/238): meses con control 99381 vs visitas solo suplementación.
/// En 5M no va 99381 — va 99199.17 (LAB 2) + 99401.03 (consejería LM exclusiva hasta 6M).
/// </summary>
public static class CoquitoVisitaCredCatalog
{
    /// <summary>Controles CRED mensuales 99381 con LAB = mes (COQUITO).</summary>
    public static readonly int[] MesesConControlCred99381 = [1, 2, 3, 4, 6, 7, 9];

    /// <summary>Meses sin 99381 — visita de suplementación (+ consejería COD según mes).</summary>
    public static readonly int[] MesesSoloSuplementacion = [5, 8, 10, 11];

    public static readonly string[] CodigosConsejeriaLm =
    [
        "99401.03", "99402.09", "99411.01", "99411.02"
    ];

    public static readonly string[] CodigosConsejeriaAlimentacion =
    [
        "99403.01"
    ];

    public static bool EsMesConControlCred(int mes) =>
        MesesConControlCred99381.Contains(mes);

    public static bool EsMesSoloSuplementacion(int mes) =>
        MesesSoloSuplementacion.Contains(mes);

    public static bool EsCodigoConsejeria(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        var c = codigo.Trim();
        return CodigosConsejeriaLm.Concat(CodigosConsejeriaAlimentacion).Any(x =>
            c.Equals(x, StringComparison.OrdinalIgnoreCase) ||
            c.StartsWith(x + ".", StringComparison.OrdinalIgnoreCase));
    }

    public static bool EsConsejeriaAlimentacion(string? codigo) =>
        CoquitoSuplementacionCatalog.EsConsejeriaAlimentacion(codigo);

    /// <summary>Consejería COD esperada en la visita de suplementación del mes.</summary>
    public static string? ConsejeriaEsperadaMes(int mes) => mes switch
    {
        5 => "99401.03",
        _ => null
    };

    public static string? DescripcionVisitaMes(int mes) => mes switch
    {
        5 => "Visita 5M: 99199.17 LAB 2 + 99401.03 (sin control 99381, COQUITO)",
        8 => "Visita 8M: suplementación LAB 3 (sin control 99381, COQUITO)",
        10 => "Visita 10M: suplementación LAB 5 (sin control 99381, COQUITO)",
        11 => "Visita 11M: suplementación LAB 6 (sin control 99381, COQUITO)",
        _ => null
    };

    public static string? ConsejeriaEsperadaTexto(int mes) => mes switch
    {
        5 => "99401.03 — consejería lactancia materna exclusiva hasta 6 meses (COQUITO)",
        _ => null
    };
}
