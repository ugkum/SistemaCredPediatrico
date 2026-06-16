namespace SistemaCredPediatrico.Helpers;

/// <summary>Vitamina A (99199.27) — COQUITO: solo Valor_Lab VA1 (6M) o VA2 (12M).</summary>
public static class CoquitoVitaminaCatalog
{
    public const string Codigo = "99199.27";

    public static readonly string[] LabsValidos = ["VA1", "VA2"];

    public static bool EsCodigoVitaminaA(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo) &&
        codigo.Trim().StartsWith(Codigo, StringComparison.OrdinalIgnoreCase);

    public static bool EdadPermitida(int edadMeses, string tipoEdad = "M") =>
        tipoEdad == "M" && edadMeses is 6 or 12;

    public static string? LabEsperadoCoquito(int edadMeses) => edadMeses switch
    {
        6 => "VA1",
        12 => "VA2",
        _ => null
    };

    public static string? NormalizarLab(string? valorLab) =>
        HisValorLabHelper.NormalizarVitaminaA(valorLab);

    public static bool TieneLabRegistrado(string? valorLab) =>
        EtiquetaPresentacion(valorLab) != null;

    public static bool LabCoincide(string? valorLab, string? labEsperado) =>
        string.Equals(EtiquetaPresentacion(valorLab), labEsperado, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// ¿Esta fila nominal 99199.27 corresponde a la columna VA1/VA2 del esquema COQUITO?
    /// Acepta VA1/VA2, variantes V01/V02, UI legacy (100000→VA1, 200000→VA2) y, si falta LAB,
    /// infiere por edad en meses de la atención (6M→VA1, 12M→VA2).
    /// </summary>
    public static bool CoincideColumna(string? colLab, string? valorLab, int? edadMesesAtencion)
    {
        if (string.IsNullOrWhiteSpace(colLab)) return TieneLabRegistrado(valorLab);

        var lab = EtiquetaPresentacion(valorLab, edadMesesAtencion);
        if (lab != null && string.Equals(lab, colLab, StringComparison.OrdinalIgnoreCase))
            return true;

        if (edadMesesAtencion is 6 && colLab.Equals("VA1", StringComparison.OrdinalIgnoreCase))
            return string.IsNullOrWhiteSpace(valorLab);

        if (edadMesesAtencion is 12 && colLab.Equals("VA2", StringComparison.OrdinalIgnoreCase))
            return string.IsNullOrWhiteSpace(valorLab);

        return false;
    }

    /// <summary>Texto de celda en seguimiento — COQUITO VA1/VA2; s/LAB si falta valor.</summary>
    public static string EtiquetaCelda(string? valorLab, int? edadMesesAtencion = null)
    {
        var lab = EtiquetaPresentacion(valorLab, edadMesesAtencion);
        if (lab != null) return lab;
        if (string.IsNullOrWhiteSpace(valorLab) && edadMesesAtencion is 6 or 12)
            return edadMesesAtencion == 6 ? "s/LAB" : "s/LAB";
        if (!string.IsNullOrWhiteSpace(valorLab)) return valorLab.Trim();
        return "✓";
    }

    /// <summary>UI (100000/200000) mal puestas en Valor_Lab — error frecuente en HIS.</summary>
    public static bool EsLabUiEnValorLab(string? valorLab)
    {
        if (string.IsNullOrWhiteSpace(valorLab)) return false;
        var v = valorLab.Trim().ToUpperInvariant().Replace(" ", "").Replace(",", "").Replace(".", "");
        return v is "10000" or "20000" or "100000" or "200000"
            or "100000UI" or "200000UI"
            || v.Contains("100000", StringComparison.Ordinal)
            || v.Contains("200000", StringComparison.Ordinal);
    }

    public static string TextoLabEsperado() => "Valor_Lab = VA1 (6 meses) o VA2 (12 meses) — COQUITO";

    /// <summary>Presentación en pantallas — nunca UI (100000/200000); solo VA1 o VA2.</summary>
    public static string? EtiquetaPresentacion(string? valor, int? edadMeses = null)
    {
        var norm = NormalizarLab(valor);
        if (norm == null && !string.IsNullOrWhiteSpace(valor))
            norm = NormalizarLabDesdeUiLegacy(valor);
        return norm;
    }

    private static string? NormalizarLabDesdeUiLegacy(string valor)
    {
        var v = valor.Trim().ToUpperInvariant().Replace(" ", "").Replace(",", "").Replace(".", "");
        if (v.Contains("200000", StringComparison.Ordinal)) return "VA2";
        if (v.Contains("100000", StringComparison.Ordinal)) return "VA1";
        return null;
    }
}
