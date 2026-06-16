using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal sealed record FedEventoViolencia(
    DateTime Fecha,
    long IdCita,
    int IdEstablecimiento,
    string Codigo,
    string? TipoDiagnostico);

internal static class FedVi01HisHelper
{
    public static readonly Dictionary<string, (string Titulo, string Meta)> Fichas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["VI-01.01"] = (
                "Tamizaje positivo de violencia contra la mujer (gestante)",
                "Meta ref. ~10% · Verif. Mayo/Nov 2026"),
            ["VI-01.02"] = (
                "Paquete mínimo intervenciones — CSM + psicoterapia",
                "Meta ref. ~60% · Verif. Mayo/Nov 2026"),
        };

    public const string CodigoTamizaje = "96150.01";
    public const string CodigoTamizajePositivo = "R456";

    public static readonly string[] CodigosConsultaSm =
        ["99207", "99214.06", "99215"];

    public static readonly string[] CodigosPsicoterapia =
        ["99207.01", "90806", "90834", "90860"];

    public static readonly string[] CodigosDiagnosticoViolencia =
        ["T740", "T741", "T742", "T743", "T748", "T749", "Y04", "Y05", "Y06", "Y07", "Y08"];

    public static List<FedEventoViolencia> MapearEventos(IEnumerable<HisNominalStaging> rows) =>
        rows
            .OrderBy(r => r.FechaAtencion)
            .Select(r => new FedEventoViolencia(
                r.FechaAtencion.Date,
                r.IdCita,
                r.IdEstablecimiento,
                r.CodigoItem.Trim(),
                r.TipoDiagnostico?.Trim()))
            .ToList();

    public static bool Coincide(string codigo, params string[] prefijos) =>
        prefijos.Any(p => codigo.StartsWith(p, StringComparison.OrdinalIgnoreCase));

    public static bool EsPrenatal(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, FedMc01HisHelper.CodigosPrenatal);

    public static bool EsTamizaje(string codigo) =>
        Coincide(codigo, CodigoTamizaje);

    public static bool EsR456Definitivo(FedEventoViolencia e) =>
        Coincide(e.Codigo, CodigoTamizajePositivo)
        && string.Equals(e.TipoDiagnostico, "D", StringComparison.OrdinalIgnoreCase);

    public static bool EsDiagnosticoViolencia(FedEventoViolencia e) =>
        Coincide(e.Codigo, CodigosDiagnosticoViolencia)
        && (string.Equals(e.TipoDiagnostico, "D", StringComparison.OrdinalIgnoreCase)
            || string.Equals(e.TipoDiagnostico, "P", StringComparison.OrdinalIgnoreCase));

    public static bool EsCsm(string codigo) => Coincide(codigo, CodigosConsultaSm);
    public static bool EsPsicoterapia(string codigo) => Coincide(codigo, CodigosPsicoterapia);

    public static bool TieneCodigoViolenciaAsociado(IReadOnlyList<FedEventoViolencia> delDia) =>
        delDia.Any(EsDiagnosticoViolencia)
        || delDia.Any(e => Coincide(e.Codigo, CodigosDiagnosticoViolencia));

    public static bool DiaConTamizajeAplicado(IReadOnlyList<FedEventoViolencia> delDia) =>
        delDia.Any(e => EsPrenatal(e.Codigo)) && delDia.Any(e => EsTamizaje(e.Codigo));

    public static bool EvaluarVi0101(
        IReadOnlyList<FedEventoViolencia> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        var diasDenom = ev
            .Where(e => e.Fecha >= inicioMes && e.Fecha <= finMes)
            .GroupBy(e => e.Fecha)
            .Where(g => DiaConTamizajeAplicado(g.ToList()))
            .Select(g => g.Key)
            .ToList();

        var enDenominador = diasDenom.Count > 0;

        var positivo = diasDenom.Any(dia =>
        {
            var delDia = ev.Where(e => e.Fecha == dia).ToList();
            return delDia.Any(EsR456Definitivo);
        });

        checks =
        [
            ("APN-TAM", enDenominador),
            ("R456-D", positivo)
        ];

        return enDenominador && positivo;
    }

    public static DateTime? FechaTamizajePositivo(IReadOnlyList<FedEventoViolencia> ev)
    {
        foreach (var dia in ev.GroupBy(e => e.Fecha).OrderBy(g => g.Key))
        {
            var delDia = dia.ToList();
            if (DiaConTamizajeAplicado(delDia) && delDia.Any(EsR456Definitivo))
                return dia.Key;
        }

        return null;
    }

    public static DateTime? FechaDiagnosticoViolencia(
        IReadOnlyList<FedEventoViolencia> ev, DateTime? fechaTamizajePos)
    {
        if (!fechaTamizajePos.HasValue) return null;

        var limite = fechaTamizajePos.Value.AddDays(15);
        return ev
            .Where(e => EsDiagnosticoViolencia(e)
                && e.Fecha >= fechaTamizajePos.Value
                && e.Fecha <= limite)
            .Select(e => e.Fecha)
            .OrderBy(f => f)
            .Cast<DateTime?>()
            .FirstOrDefault();
    }

    public static int ContarSesionesConIntervalo(
        IReadOnlyList<FedEventoViolencia> ev, DateTime desde, Func<string, bool> filtro,
        int minimo, int diasMin = 7, int diasMax = 30)
    {
        var fechas = ev
            .Where(e => e.Fecha >= desde && filtro(e.Codigo))
            .Select(e => e.Fecha)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (fechas.Count < minimo) return fechas.Count;

        var cadena = 1;
        for (var i = 1; i < fechas.Count; i++)
        {
            var diff = (fechas[i] - fechas[i - 1]).Days;
            if (diff >= diasMin && diff <= diasMax) cadena++;
        }

        return cadena >= minimo ? fechas.Count : Math.Min(fechas.Count, cadena);
    }

    public static bool EvaluarVi0102(
        IReadOnlyList<FedEventoViolencia> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        var fechaPos = FechaTamizajePositivo(ev);
        var fechaDx = FechaDiagnosticoViolencia(ev, fechaPos);

        var ventanaDesde = finMes.AddDays(-180);
        var enVentana = fechaDx.HasValue && fechaDx >= ventanaDesde && fechaDx <= finMes;

        var partoAntesMes = ev.Any(e =>
            FedMc01HisHelper.EsPartoInstitucional(e.Codigo, null) && e.Fecha < inicioMes);

        var atencionMes = ev.Any(e =>
            e.Fecha >= inicioMes && e.Fecha <= finMes && (EsPrenatal(e.Codigo) || EsCsm(e.Codigo) || EsPsicoterapia(e.Codigo)));

        var enDenominador = enVentana && !partoAntesMes && (atencionMes || (fechaDx >= inicioMes && fechaDx <= finMes));

        var csm = fechaDx.HasValue
            ? ContarSesionesConIntervalo(ev, fechaDx.Value, EsCsm, 2) >= 2
            : false;

        var psico = fechaDx.HasValue
            ? ContarSesionesConIntervalo(ev, fechaDx.Value, EsPsicoterapia, 6) >= 6
            : false;

        checks =
        [
            ("TAM-R456", fechaPos.HasValue),
            ("DX-VIO", fechaDx.HasValue),
            ("NO-PARTO-PREV", !partoAntesMes),
            ("CSM-2", csm),
            ("PSICO-6", psico)
        ];

        return enDenominador && csm && psico;
    }

    public static bool EnDenominadorVi0102(
        IReadOnlyList<FedEventoViolencia> ev, DateTime inicioMes, DateTime finMes,
        List<(string Codigo, bool Cumple)> checks)
    {
        var fechaPos = FechaTamizajePositivo(ev);
        var fechaDx = FechaDiagnosticoViolencia(ev, fechaPos);
        var ventanaDesde = finMes.AddDays(-180);
        var enVentana = fechaDx.HasValue && fechaDx >= ventanaDesde && fechaDx <= finMes;
        var partoAntesMes = ev.Any(e =>
            FedMc01HisHelper.EsPartoInstitucional(e.Codigo, null) && e.Fecha < inicioMes);
        var atencionMes = ev.Any(e =>
            e.Fecha >= inicioMes && e.Fecha <= finMes);

        return fechaPos.HasValue && enVentana && !partoAntesMes
            && (atencionMes || (fechaDx.HasValue && fechaDx >= inicioMes && fechaDx <= finMes));
    }
}
