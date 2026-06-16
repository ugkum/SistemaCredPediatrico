using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedCriterioHelper
{
    public static FedSi02CriterioVm Criterio(
        string cod, string desc, bool ok, DateTime fnac, int edadMin, int edadMax,
        DateTime? fechaRecibida, string? valor = null)
    {
        var recibida = fechaRecibida?.ToString("yyyy-MM-dd");
        return new FedSi02CriterioVm
        {
            Codigo = cod,
            Descripcion = desc,
            Cumple = ok,
            Fecha = recibida,
            FechaEsperada = ok ? null : FormatearVentana(fnac, edadMin, edadMax),
            Valor = valor ?? (ok ? recibida : null)
        };
    }

    public static FedSi02CriterioVm CriterioSinVentana(
        string cod, string desc, bool ok, DateTime? fechaRecibida, string? valor,
        string? fechaEsperadaTexto = null) => new()
    {
        Codigo = cod,
        Descripcion = desc,
        Cumple = ok,
        Fecha = fechaRecibida?.ToString("yyyy-MM-dd"),
        FechaEsperada = ok ? null : fechaEsperadaTexto,
        Valor = valor
    };

    public static FedSi02CriterioVm CriterioDni(DateTime fnac, bool tieneDni) =>
        Criterio("DNI-30D", "DNI emitido ≤30 días", tieneDni, fnac, 0, 30, tieneDni ? fnac : null);

    private static string FormatearVentana(DateTime fnac, int edadMin, int edadMax)
    {
        var d1 = fnac.AddDays(edadMin).ToString("dd/MM/yy");
        if (edadMin == edadMax) return d1;
        var d2 = fnac.AddDays(edadMax).ToString("dd/MM/yy");
        return $"{d1}–{d2}";
    }
}
