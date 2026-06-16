using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedMc03HisHelper
{
    public const string CodigoBcg = "90585";
    public const string CodigoHvb = "90744";
    public const string CodigoCredRn = "99381.01";
    public const string CodigoTamizaje = "36416";

    public static int EdadDias(DateTime fnac, DateTime fecha) =>
        (fecha.Date - fnac.Date).Days;

    public static List<FedEventoHis> MapearEventos(IEnumerable<HisNominalStaging> rows, DateTime fnac) =>
        rows
            .OrderBy(r => r.FechaAtencion)
            .Select(r => new FedEventoHis(
                r.FechaAtencion.Date,
                EdadDias(fnac, r.FechaAtencion),
                r.CodigoItem.Trim(),
                r.ValorLab,
                r.TipoDiagnostico,
                r.Hemoglobina))
            .ToList();

    /// <summary>El 29.º día de vida cae dentro del mes de medición.</summary>
    public static bool EsDenominador29DiasEnMes(DateTime fnac, int anio, int mes)
    {
        var dia29 = fnac.Date.AddDays(29);
        return dia29.Year == anio && dia29.Month == mes;
    }

    public static bool CoincideCodigo(string codigo, string esperado) =>
        codigo.StartsWith(esperado, StringComparison.OrdinalIgnoreCase);

    public static FedEventoHis? PrimeraVacuna(IReadOnlyList<FedEventoHis> ev, string codigo, int edadMax) =>
        ev.FirstOrDefault(e => CoincideCodigo(e.Codigo, codigo) && e.EdadDias >= 0 && e.EdadDias <= edadMax);

    public static FedEventoHis? PrimerCredEnVentana(IReadOnlyList<FedEventoHis> ev, int edadMin, int edadMax) =>
        ev.FirstOrDefault(e => CoincideCodigo(e.Codigo, CodigoCredRn) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static FedEventoHis? PrimerTamizaje(IReadOnlyList<FedEventoHis> ev) =>
        ev.FirstOrDefault(e => CoincideCodigo(e.Codigo, CodigoTamizaje) && e.EdadDias >= 2 && e.EdadDias <= 6);
}
