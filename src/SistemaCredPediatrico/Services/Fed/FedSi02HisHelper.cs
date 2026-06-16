using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services.Fed;

internal sealed record FedEventoHis(
    DateTime Fecha,
    int EdadDias,
    string Codigo,
    string? ValorLab,
    string? TipoDx,
    decimal? Hemoglobina);

internal static class FedSi02HisHelper
{
    public const int Dias6Meses = 209;
    public const int Dias12Meses29 = 394;

    public static int EdadDias(DateTime fnac, DateTime fecha) =>
        (fecha.Date - fnac.Date).Days;

    public static bool EsHb(string codigo) =>
        codigo.StartsWith("85018", StringComparison.OrdinalIgnoreCase) ||
        codigo.StartsWith("85031", StringComparison.OrdinalIgnoreCase);

    public static bool EsSuple(string codigo) =>
        CoquitoSuplementacionCatalog.EsCodigoSuplementacion(codigo);

    public static bool EsAnemia(string codigo, string? tdx) =>
        CalidadCodigos.DxIn(codigo, "D509", "D649") && CalidadCodigos.EsDefinitivo(tdx);

    public static List<FedEventoHis> MapearEventos(IEnumerable<HisNominalStaging> rows, DateTime fnac)
    {
        return rows
            .OrderBy(r => r.FechaAtencion)
            .Select(r => new FedEventoHis(
                r.FechaAtencion.Date,
                EdadDias(fnac, r.FechaAtencion),
                r.CodigoItem.Trim(),
                r.ValorLab,
                r.TipoDiagnostico,
                r.Hemoglobina))
            .ToList();
    }

    public static FedEventoHis? PrimerHb(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.FirstOrDefault(e => EsHb(e.Codigo) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static FedEventoHis? PrimerSuple(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.FirstOrDefault(e => EsSuple(e.Codigo) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static int ContarSuple(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.Count(e => EsSuple(e.Codigo) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static int ContarHb(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.Count(e => EsHb(e.Codigo) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static bool TieneAnemiaEntre(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.Any(e => EsAnemia(e.Codigo, e.TipoDx) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static bool EnVentana6M(int edadDiasRef) => edadDiasRef is >= 180 and <= 239;
    public static bool EnVentana12M29(int edadDiasRef) => edadDiasRef is >= 365 and <= 400;
    public static bool EnVentana4M(int edadDias) => edadDias is >= 105 and <= 135;
    public static bool EnVentana6MEvento(int edadDias) => edadDias is >= 180 and <= 239;
}
