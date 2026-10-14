namespace SistemaCredPediatrico.Helpers;

using System.Globalization;

/// <summary>
/// Códigos y reglas de suplementación preventiva COQUITO (NTS 213/238-MINSA).
/// Fuente única para import HIS, seguimiento y calidad de datos.
/// </summary>
public static class CoquitoSuplementacionCatalog
{
    public static readonly string[] CodigosSuplementacion =
    [
        "99199.17", "99199.19", "99199.26", "Z298"
    ];

    public static readonly string[] CodigosPreventivos =
    [
        "99199.17", "99199.19", "Z298"
    ];

    /// <summary>99199.11 = suplementación con TARJETA (no CRED preventivo niño).</summary>
    public static readonly string[] CodigosObsoletos =
    [
        "99199.11"
    ];

    public static readonly string[] DxControlCredAncla =
    [
        "99381", "99381.01", "99382", "99383"
    ];

    public const string CodigoConsejeriaAlimentacion = "99403.01";

    /// <summary>LAB TA permitido: 6M (cierre &lt;1a) y 21M (1a 9m, COQUITO ene 2026).</summary>
    public static readonly int[] MesesPermitidosLabTa = [6, 21];

    public static readonly string[] LabsValidos =
    [
        "1", "2", "3", "4", "5", "6", "TA", "AH", "AH1", "AH2", "AH3"
    ];

    /// <summary>TA cierra el ciclo preventivo &lt;6 meses; a los 6M va junto con LAB 1 (reinicio).</summary>
    public static bool EsLabTa(string? valorLab) =>
        string.Equals(NormalizarLab(valorLab), "TA", StringComparison.OrdinalIgnoreCase);

    public static bool MesRequiereParTaYLab1(int mesEdad) => mesEdad == 6;

    public static bool EsCodigoSuplementacion(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        var c = codigo.Trim().ToUpperInvariant();
        return CodigosSuplementacion.Any(x =>
            c.Equals(x, StringComparison.OrdinalIgnoreCase) ||
            c.StartsWith(x + ".", StringComparison.OrdinalIgnoreCase) ||
            (x == "99199.17" && c.StartsWith("99199.17", StringComparison.OrdinalIgnoreCase)));
    }

    public static bool EsCodigoObsoleto(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo) &&
        CodigosObsoletos.Any(o => codigo.Trim().StartsWith(o, StringComparison.OrdinalIgnoreCase));

    public static string? NormalizarLab(string? valorLab) =>
        HisValorLabHelper.NormalizarSuplementacion(valorLab);

    public static bool LabCoincide(string? valorLab, string? labEsperado) =>
        HisValorLabHelper.CoincideSuplementacion(valorLab, labEsperado);

    public static bool TieneLabRegistrado(string? valorLab) =>
        HisValorLabHelper.TieneLabSuplementacion(valorLab);

    /// <summary>LAB numérico esperado por mes de edad (COQUITO ene 2026).</summary>
    public static string? LabEsperadoMesNormal(int mes) => LabEsperadoPorMeses(mes);

    /// <summary>LAB esperado por edad total en meses (0–4 años suplementación preventiva).</summary>
    public static string? LabEsperadoPorMeses(int meses) => meses switch
    {
        4 => "1",
        5 => "2",
        6 => "1",
        7 => "2",
        8 => "3",
        9 => "4",
        10 => "5",
        11 => "6",
        12 => "1",
        >= 13 and <= 15 => "2",
        16 => "2",
        17 => "3",
        18 => "4",
        19 => "5",
        20 => "6",
        24 => "1",
        25 => "2",
        26 => "3",
        28 => "5",
        29 => "6",
        36 => "1",
        37 => "2",
        38 => "3",
        48 => "1",
        49 => "2",
        50 => "3",
        _ => null
    };

    public static string? LabTaEsperadoMes(int mes) =>
        MesesPermitidosLabTa.Contains(mes) ? "TA" : null;

    public static bool EsLabTaPermitido(int mesesEdad) =>
        MesesPermitidosLabTa.Contains(mesesEdad);

    public static bool EsCodigoControlCredAncla(string? dx)
    {
        if (string.IsNullOrWhiteSpace(dx)) return false;
        var c = dx.Trim();
        return DxControlCredAncla.Any(a =>
            c.Equals(a, StringComparison.OrdinalIgnoreCase) ||
            c.StartsWith(a + ".", StringComparison.OrdinalIgnoreCase));
    }

    public static bool EsConsejeriaAlimentacion(string? dx) =>
        !string.IsNullOrWhiteSpace(dx) &&
        (dx.Trim().Equals(CodigoConsejeriaAlimentacion, StringComparison.OrdinalIgnoreCase) ||
         dx.Trim().StartsWith("99403.01", StringComparison.OrdinalIgnoreCase));

    public static bool RequiereConsejeria99403EnCita(int mesesEdad) => mesesEdad >= 12;

    public static string TextoParSuplConsejeria(int mesesEdad) =>
        $"99199.17 + {CodigoConsejeriaAlimentacion} en el mismo Id_Cita (COQUITO {TextoVentanaEdad(mesesEdad)})";

    public static string TextoAnclaSupl() =>
        "99199.17 debe ir con control CRED (99381/99382/99381.01/99383) o con 99403.01 — mismo Id_Cita (COQUITO)";

    public static string Texto99199_11() =>
        "99199.11 es suplementación con TARJETA — no corresponde a CRED preventivo; usar 99199.17 (COQUITO)";

    private static string TextoVentanaEdad(int meses) => meses switch
    {
        20 => "1 año 8 meses",
        16 => "1 año 4 meses",
        18 => "1 año 6 meses",
        21 => "1 año 9 meses",
        >= 12 and <= 23 => "1–2 años",
        >= 24 and <= 47 => "2–4 años",
        _ => $"{meses} meses"
    };

    public static string TextoPar6Meses() =>
        "6 meses: dos 99199.17 en la misma atención — LAB TA (cierra ciclo <6M) + LAB 1 (reinicio, COQUITO)";

    public static string FormatearEntregas(IEnumerable<string?> labsNormalizados)
    {
        var items = labsNormalizados
            .Select(NormalizarLab)
            .Where(l => !string.IsNullOrEmpty(l))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return items.Count == 0 ? "" : $"SUPL:{string.Join("+", items)}";
    }

    public static IEnumerable<string> LabsDesdeObservaciones(string? observaciones)
    {
        if (string.IsNullOrWhiteSpace(observaciones)) yield break;
        const string prefijo = "SUPL:";
        var idx = observaciones.IndexOf(prefijo, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) yield break;
        foreach (var parte in observaciones[(idx + prefijo.Length)..].Split('+'))
        {
            var p = parte.Trim();
            if (!string.IsNullOrEmpty(p)) yield return p;
        }
    }

    public static IEnumerable<string> LabsDesdeControl(string? observaciones, int? numeroSuplemento)
    {
        var desdeObs = LabsDesdeObservaciones(observaciones).ToList();
        if (desdeObs.Count > 0)
        {
            foreach (var l in desdeObs) yield return l;
            yield break;
        }
        if (numeroSuplemento is >= 1 and <= 9)
            yield return numeroSuplemento.Value.ToString(CultureInfo.InvariantCulture);
    }

    public static string? EtiquetaPresentacionControl(string? observaciones, int? numeroSuplemento, string? tipoSuplemento)
    {
        var labs = LabsDesdeControl(observaciones, numeroSuplemento)
            .Select(l => HisValorLabHelper.EtiquetaCeldaSuplementacion(l))
            .Where(l => l != "✓")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return labs.Count == 0 ? null : string.Join("+", labs);
    }

    public static int? LabANumero(string? valorLab)
    {
        var n = NormalizarLab(valorLab);
        if (n == null || n == "TA") return null;
        return int.TryParse(n, out var i) ? i : null;
    }

    public static string ResolverTipoSuplemento(string codigoItem)
    {
        var c = codigoItem.Trim().ToUpperInvariant();
        if (c.StartsWith("99199.26", StringComparison.OrdinalIgnoreCase)) return "SULFATO_FERROSO";
        if (c.StartsWith("99199.19", StringComparison.OrdinalIgnoreCase)) return "POLIMALTOSADO";
        return "SULFATO_FERROSO"; // 99199.17, Z298
    }

    public static string ResolverProtocolo(string codigoItem) =>
        codigoItem.Trim().StartsWith("99199.26", StringComparison.OrdinalIgnoreCase)
            ? "TRATAMIENTO"
            : "PREVENTIVO";
}
