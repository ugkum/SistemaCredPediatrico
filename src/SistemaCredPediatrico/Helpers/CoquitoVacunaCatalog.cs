using System.Globalization;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Esquema de vacunación COQUITO / SYMAD.
/// En nominal HIS: todas las vacunas pediátricas van en lote <c>ACT</c>;
/// la antirrábica (90675) es la única que puede registrarse en cualquier lote.
/// </summary>
public static class CoquitoVacunaCatalog
{
    public const string LoteEsquemaPediatrico = "ACT";
    public const string CodigoAntirrabica = "90675";

    public static bool EsAntirrabica(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        return codigo.Trim().StartsWith(CodigoAntirrabica, StringComparison.OrdinalIgnoreCase);
    }

    public static bool EsCodigoVacuna(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo) &&
        (HisCredMapper.EsVacuna(codigo.Trim()) || EsAntirrabica(codigo));

    /// <summary>Lote válido para la vacuna según COQUITO (ACT o cualquiera si es 90675).</summary>
    public static bool EsLoteValido(string? codigoItem, string? codigoLote)
    {
        if (!EsCodigoVacuna(codigoItem)) return false;
        if (EsAntirrabica(codigoItem)) return true;
        return string.Equals(NormalizarLote(codigoLote), LoteEsquemaPediatrico, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Incluir fila nominal en seguimiento/import de vacunas.</summary>
    public static bool IncluirNominal(string? codigoItem, string? codigoLote) =>
        EsCodigoVacuna(codigoItem) && EsLoteValido(codigoItem, codigoLote);

    public static string? NormalizarLote(string? codigoLote) =>
        string.IsNullOrWhiteSpace(codigoLote) ? null : codigoLote.Trim().ToUpperInvariant();

    /// <summary>Valor de celda: tal cual Valor_Lab del HIS (sin normalizar).</summary>
    public static string EtiquetaCelda(string? valorLab, int? idDosis = null)
    {
        if (!string.IsNullOrWhiteSpace(valorLab)) return valorLab.Trim();
        if (idDosis is > 0 and <= 9)
            return idDosis.Value.ToString(CultureInfo.InvariantCulture);
        return "✓";
    }

    public static string FormatearEntregas(IEnumerable<(string Codigo, string? ValorLab, int? Dosis)> vacunas) =>
        string.Join(" | ", vacunas.Select(v =>
        {
            var lab = EtiquetaCelda(v.ValorLab, v.Dosis);
            return lab == "✓" ? v.Codigo : $"{v.Codigo} {lab}";
        }));
}
