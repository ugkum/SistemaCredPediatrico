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

    public static readonly string[] CodigosObsoletos =
    [
        "99199.11"
    ];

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

    /// <summary>LAB numérico esperado por mes (niño normal). TA es aparte a los 6M.</summary>
    public static string? LabEsperadoMesNormal(int mes) => mes switch
    {
        4 => "1",
        5 => "2",
        6 => "1",
        7 => "2",
        8 => "3",
        9 => "4",
        10 => "5",
        11 => "6",
        _ => null
    };

    public static string? LabTaEsperadoMes(int mes) => mes == 6 ? "TA" : null;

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
