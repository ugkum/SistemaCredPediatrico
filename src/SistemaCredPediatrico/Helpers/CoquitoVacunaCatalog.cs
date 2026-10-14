using System.Globalization;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Esquema de vacunación COQUITO / SYMAD (módulo Seguimiento Vacunas).
/// En nominal HIS las vacunas del módulo aparte suelen ir con lote <c>ACT</c>.
/// Antirrábica (90675) puede registrarse en cualquier lote.
/// No se auditan en Calidad de datos CRED.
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

    public static bool EsLoteValido(string? codigoItem, string? codigoLote)
    {
        if (!EsCodigoVacuna(codigoItem)) return false;
        if (EsAntirrabica(codigoItem)) return true;
        return string.Equals(NormalizarLote(codigoLote), LoteEsquemaPediatrico, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IncluirNominal(string? codigoItem, string? codigoLote) =>
        EsCodigoVacuna(codigoItem) && EsLoteValido(codigoItem, codigoLote);

    public static string? NormalizarLote(string? codigoLote) =>
        string.IsNullOrWhiteSpace(codigoLote) ? null : codigoLote.Trim().ToUpperInvariant();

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
