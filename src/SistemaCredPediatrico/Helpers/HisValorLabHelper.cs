using System.Globalization;
using System.Text.RegularExpressions;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Normaliza Valor_Lab del HIS (dosis de vacunas, suplementos, etc.).
/// En campo se registran variantes: 1, 01, d01, d1, DU, DDU, DA…
/// </summary>
public static partial class HisValorLabHelper
{
    private static readonly HashSet<string> DosisUnica = new(StringComparer.OrdinalIgnoreCase)
    {
        "DU", "DDU", "DA", "D", "DOSISUNICA", "DOSISÚNICA", "U", "UNICA", "ÚNICA"
    };

    public static string? Resolver(string? valorLab, int? idDosis = null)
    {
        var normalizado = Normalizar(valorLab);
        if (normalizado != null) return normalizado;
        if (idDosis is > 0 and <= 9) return idDosis.Value.ToString(CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(valorLab) ? null : valorLab.Trim();
    }

    public static string? Normalizar(string? valorLab)
    {
        if (string.IsNullOrWhiteSpace(valorLab)) return null;

        var v = valorLab.Trim().ToUpperInvariant().Replace(" ", "");
        if (v.Length == 0) return null;

        if (DosisUnica.Contains(v)) return "DU";

        if (v is "VA1" or "VA2" or "TA" or "PO" or "SF" or "LEV" or "MOD" or "SEV" or "MN")
            return v;

        // Suplementación 99199.17 antes que vitamina A — "2" es SF2, no VA2
        var supl = NormalizarSuplementacion(v);
        if (supl != null) return supl;

        var vit = NormalizarVitaminaA(v);
        if (vit != null) return vit;

        var dMatch = DosisPrefijo().Match(v);
        if (dMatch.Success && int.TryParse(dMatch.Groups[1].Value, out var dPref) && dPref is >= 1 and <= 9)
            return dPref.ToString(CultureInfo.InvariantCulture);

        if (int.TryParse(v, out var n) && n is >= 1 and <= 9)
            return n.ToString(CultureInfo.InvariantCulture);

        return null;
    }

    /// <summary>Normaliza LAB de suplementación: 2, 01, SF2, PO2, P2, p01, AH1, TA, etc.</summary>
    public static string? NormalizarSuplementacion(string? valorLab)
    {
        if (string.IsNullOrWhiteSpace(valorLab)) return null;
        var v = valorLab.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "").Replace("/", "");
        if (v == "TA") return "TA";
        if (v is "AH" or "AH1" or "AH2" or "AH3") return v;

        var m = SupleLabPattern().Match(v);
        if (m.Success)
        {
            var tail = m.Groups[2].Value;
            if (tail == "TA") return "TA";
            if (int.TryParse(tail, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 9)
                return n.ToString(CultureInfo.InvariantCulture);
        }

        // P1, P01, p2 (sin "O") — error humano frecuente
        var pSolo = PSoloPattern().Match(v);
        if (pSolo.Success && int.TryParse(pSolo.Groups[1].Value, out var pNum) && pNum is >= 1 and <= 9)
            return pNum.ToString(CultureInfo.InvariantCulture);

        if (int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var solo) && solo is >= 1 and <= 9)
            return solo.ToString(CultureInfo.InvariantCulture);

        return null;
    }

    /// <summary>Normaliza LAB vitamina A 99199.27 — solo VA1/VA2 (acepta V1, V01, V02…).</summary>
    public static string? NormalizarVitaminaA(string? valorLab, int? edadMeses = null)
    {
        if (string.IsNullOrWhiteSpace(valorLab)) return null;
        var v = valorLab.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");

        if (CoquitoVitaminaCatalog.EsLabUiEnValorLab(v)) return null;

        return v switch
        {
            "VA1" or "V1" or "V01" or "VA01" => "VA1",
            "VA2" or "V2" or "V02" or "VA02" => "VA2",
            _ => null
        };
    }

    public static bool CoincideVitaminaA(string? valorLab, string? colLab, int? edadMesesAtencion = null) =>
        CoquitoVitaminaCatalog.CoincideColumna(colLab, valorLab, edadMesesAtencion);

    public static bool TieneLabSuplementacion(string? valorLab) =>
        !string.IsNullOrWhiteSpace(valorLab) && NormalizarSuplementacion(valorLab) != null;

    public static bool TieneLabVitaminaA(string? valorLab, int? edadMeses = null) =>
        !string.IsNullOrWhiteSpace(valorLab) && NormalizarVitaminaA(valorLab, edadMeses) != null;

    public static bool CoincideSuplementacion(string? valorLab, string? colLab, int? idDosis = null)
    {
        if (colLab == null) return true;

        var a = NormalizarSuplementacion(valorLab);
        if (a == null && idDosis is >= 1 and <= 9)
            a = idDosis.Value.ToString(CultureInfo.InvariantCulture);

        var b = NormalizarSuplementacion(colLab) ?? colLab.Trim().ToUpperInvariant();

        if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        return string.Equals(valorLab?.Trim(), colLab.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static bool Coincide(string? valorLab, string? colLab, int? idDosis = null)
    {
        if (colLab == null) return true;

        if (EsLabSuplementacion(colLab))
            return CoincideSuplementacion(valorLab, colLab, idDosis);

        if (EsLabVitaminaA(colLab))
            return CoincideVitaminaA(valorLab, colLab);

        var aGen = NormalizarSuplementacion(valorLab)
            ?? NormalizarVitaminaA(valorLab)
            ?? Normalizar(Resolver(valorLab, idDosis))
            ?? Resolver(valorLab, idDosis);
        var bGen = NormalizarSuplementacion(colLab)
            ?? NormalizarVitaminaA(colLab)
            ?? Normalizar(colLab)
            ?? colLab.Trim();

        if (!string.IsNullOrEmpty(aGen) && !string.IsNullOrEmpty(bGen))
            return string.Equals(aGen, bGen, StringComparison.OrdinalIgnoreCase);

        return string.Equals(valorLab?.Trim(), colLab.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsLabSuplementacion(string colLab)
    {
        var n = NormalizarSuplementacion(colLab);
        return n is "1" or "2" or "3" or "4" or "5" or "6" or "TA"
            or "AH" or "AH1" or "AH2" or "AH3";
    }

    private static bool EsLabVitaminaA(string colLab) =>
        colLab.Trim().StartsWith("VA", StringComparison.OrdinalIgnoreCase);

    /// <summary>Etiqueta para celda de suplementación 99199.17 — solo número (1-6), TA o AH.</summary>
    public static string EtiquetaCeldaSuplementacion(string? valorLab, int? idDosis = null)
    {
        var norm = NormalizarSuplementacion(valorLab);
        if (norm != null) return norm;
        if (idDosis is >= 1 and <= 9)
            return idDosis.Value.ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(valorLab)) return valorLab.Trim();
        return "✓";
    }

    /// <summary>Etiqueta para celda vitamina A 99199.27 — solo VA1 o VA2.</summary>
    public static string EtiquetaCeldaVitaminaA(string? valorLab, int? edadMeses = null, int? idDosis = null) =>
        CoquitoVitaminaCatalog.EtiquetaCelda(valorLab, edadMeses);

    public static string EtiquetaCelda(string? valorLab, string? colLab, int? idDosis = null)
    {
        if (colLab != null && EsLabSuplementacion(colLab))
            return EtiquetaCeldaSuplementacion(valorLab, idDosis);

        if (colLab != null && EsLabVitaminaA(colLab))
            return EtiquetaCeldaVitaminaA(valorLab, idDosis: idDosis);

        var norm = NormalizarSuplementacion(valorLab)
            ?? NormalizarVitaminaA(valorLab)
            ?? Normalizar(Resolver(valorLab, idDosis));
        if (norm != null)
        {
            if (norm.Length == 1 && char.IsDigit(norm[0])) return norm;
            if (norm == "DU") return "DU";
            if (norm is "VA1" or "VA2" or "TA" or "PO" or "SF" or "LEV" or "MOD" or "SEV") return norm;
        }

        if (!string.IsNullOrWhiteSpace(valorLab)) return valorLab.Trim();
        if (idDosis is > 0) return idDosis.Value.ToString(CultureInfo.InvariantCulture);
        return "✓";
    }

    [GeneratedRegex(@"^(SF|PO|AH)(\d+|TA)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SupleLabPattern();

    [GeneratedRegex(@"^P0*(\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PSoloPattern();

    [GeneratedRegex(@"^D0*(\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DosisPrefijo();
}
