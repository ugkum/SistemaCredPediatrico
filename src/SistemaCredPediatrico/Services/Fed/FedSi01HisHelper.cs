namespace SistemaCredPediatrico.Services.Fed;

internal static class FedSi01HisHelper
{
    public static readonly Dictionary<string, (string Titulo, string Meta)> Fichas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["SI-01.01"] = (
                "Captación temprana — 1ra atención prenatal 1er trimestre",
                "Meta ref. ~71% · Verif. Mayo/Nov 2026"),
            ["SI-01.02"] = (
                "Gestantes con anemia — tratamiento hierro + dosajes Hb",
                "Meta ref. ~57% · Verif. Mayo/Nov 2026"),
            ["SI-01.03"] = (
                "Parto sin anemia — suplementación preventiva + dosajes Hb",
                "Meta ref. ~26% · Verif. Mayo/Nov 2026"),
        };

    public static bool EsPrenatal(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, FedMc01HisHelper.CodigosPrenatal);

    public static bool EsPrimeraCaptacion(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, "Z3491", "Z3591");

    public static bool EsLabPrimeraVisita(string? lab) =>
        string.IsNullOrWhiteSpace(lab) || lab.Trim() == "1";

    public static bool EsHb(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, "85018", "85018.01", "85031", "80055.01");

    public static bool EsHierro(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, "99199.26");

    public static bool EsAnemia(string codigo) =>
        FedMc01HisHelper.Coincide(codigo, "O990");

    public static FedEventoMaterno? PrimeraPrenatalHistorica(IReadOnlyList<FedEventoMaterno> ev) =>
        ev.Where(e => EsPrenatal(e.Codigo) && EsLabPrimeraVisita(e.ValorLab))
            .OrderBy(e => e.Fecha)
            .ThenBy(e => e.IdCita)
            .FirstOrDefault();

    public static bool EvaluarSi0101(
        IReadOnlyList<FedEventoMaterno> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        var primera = PrimeraPrenatalHistorica(ev);
        var enMes = primera != null && primera.Fecha >= inicioMes && primera.Fecha <= finMes;
        var sg = primera?.SemanasGestacion;
        var captacionTemprana = enMes
            && EsPrimeraCaptacion(primera!.Codigo)
            && sg is <= FedMc01HisHelper.SemanasMaxPrimerTrim;

        checks =
        [
            ("PREN-1RA", enMes),
            ("CAPT-T1", captacionTemprana),
            ("SG-14", !sg.HasValue || sg <= FedMc01HisHelper.SemanasMaxPrimerTrim)
        ];

        return enMes && captacionTemprana;
    }

    public static DateTime? FechaInicioAnemia(IReadOnlyList<FedEventoMaterno> ev)
    {
        foreach (var fecha in ev.Select(e => e.Fecha).Distinct().OrderBy(d => d))
        {
            var delDia = ev.Where(e => e.Fecha == fecha).ToList();
            var porCita = delDia.GroupBy(e => e.IdCita);
            foreach (var cita in porCita)
            {
                var items = cita.ToList();
                if (items.Any(e => EsHb(e.Codigo))
                    && items.Any(e => EsAnemia(e.Codigo))
                    && items.Any(e => EsHierro(e.Codigo)))
                    return fecha;
            }

            if (delDia.Any(e => EsHb(e.Codigo))
                && delDia.Any(e => EsAnemia(e.Codigo))
                && delDia.Any(e => EsHierro(e.Codigo)))
                return fecha;
        }

        return null;
    }

    public static bool EvaluarSi0102(
        IReadOnlyList<FedEventoMaterno> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        var inicioAnemia = FechaInicioAnemia(ev);
        var ventanaDesde = finMes.AddDays(-120);
        var enVentana = inicioAnemia.HasValue && inicioAnemia >= ventanaDesde && inicioAnemia <= finMes;

        var partoAntesMes = ev.Any(e =>
            FedMc01HisHelper.EsPartoInstitucional(e.Codigo, e.ValorLab) && e.Fecha < inicioMes);
        var enDenominador = enVentana && !partoAntesMes;

        var postInicio = inicioAnemia.HasValue
            ? ev.Where(e => e.Fecha >= inicioAnemia.Value).ToList()
            : [];

        var entregasHierro = postInicio
            .Where(e => EsHierro(e.Codigo))
            .Select(e => e.Fecha)
            .Distinct()
            .Count();

        var dosajesHb = postInicio
            .Where(e => EsHb(e.Codigo))
            .Select(e => e.Fecha)
            .Distinct()
            .Count();

        var cumple = enDenominador && entregasHierro >= 4 && dosajesHb >= 3;

        checks =
        [
            ("INIC-ANEM", enVentana),
            ("NO-PARTO-PREV", !partoAntesMes),
            ("HIERRO-4", entregasHierro >= 4),
            ("HB-3", dosajesHb >= 3)
        ];

        return cumple;
    }

    public static bool EvaluarSi0103(
        IReadOnlyList<FedEventoMaterno> ev, DateTime fechaParto,
        out List<(string Codigo, bool Cumple)> checks)
    {
        var sgParto = FedMc01HisHelper.SemanasAlParto(ev, fechaParto);
        var ge37 = !sgParto.HasValue || sgParto >= FedMc01HisHelper.SemanasMinParto;

        var hb1erTrim = ev.Any(e =>
            EsHb(e.Codigo) && e.SemanasGestacion is <= FedMc01HisHelper.SemanasMaxPrimerTrim);

        var tuvoAnemia = ev.Any(e => EsAnemia(e.Codigo));
        var enDenominador = ge37 && hb1erTrim && !tuvoAnemia;

        var hierroPost14 = ev
            .Where(e => EsHierro(e.Codigo) && e.SemanasGestacion is >= FedMc01HisHelper.SemanasMinSegundoTrim)
            .Select(e => e.Fecha)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        var supl5 = FedMc01HisHelper.ContarSuplementosConIntervalo(
            ev.Where(e => e.SemanasGestacion is null or >= FedMc01HisHelper.SemanasMinSegundoTrim).ToList()) >= 5
            || hierroPost14.Count >= 5;

        var hb2 = ev.Any(e => EsHb(e.Codigo) && e.SemanasGestacion is >= 25 and <= 28);
        var hb3 = ev.Any(e => EsHb(e.Codigo) && e.SemanasGestacion is >= 37 and <= 40);
        var dosajes = hb2 && hb3;

        var cumple = enDenominador && supl5 && dosajes;

        checks =
        [
            ("PARTO-GE37", ge37),
            ("HB-1T", hb1erTrim),
            ("SIN-ANEM", !tuvoAnemia),
            ("SUPL-5", supl5),
            ("HB-25-28", hb2),
            ("HB-37-40", hb3),
            ("DOSAJES", dosajes)
        ];

        return cumple;
    }
}
