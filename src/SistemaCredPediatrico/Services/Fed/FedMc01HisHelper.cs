using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal sealed record FedEventoMaterno(
    DateTime Fecha,
    long IdCita,
    string Codigo,
    string? ValorLab,
    decimal? Hemoglobina,
    int? SemanasGestacion);

internal static class FedMc01HisHelper
{
    public static readonly string[] CodigosPrenatal =
        ["Z3491", "Z3492", "Z3493", "Z3591", "Z3592", "Z3593"];

    public static readonly string[] CodigosHb =
        ["85018", "85018.01", "85031"];

    public static readonly string[] CodigosSifilis =
        ["86780", "86592", "86593", "86318.01", "86780.01"];

    public static readonly string[] CodigosVih =
        ["86703", "86703.02", "87389", "86318.01", "86703.01"];

    public static readonly string[] CodigosOrina =
        ["81007", "81002", "81000.02"];

    public static readonly string[] CodigosSuplemento =
        ["99199.26", "O990"];

    public const string CodigoPerfilObstetrico = "80055.01";
    public const int SemanasMinParto = 37;
    public const int SemanasMaxPrimerTrim = 13;
    public const int SemanasMinSegundoTrim = 14;
    public const int SemanasMaxSegundoTrim = 27;
    public const int SemanasMinTercerTrim = 28;

    public static List<FedEventoMaterno> MapearEventos(IEnumerable<HisNominalStaging> rows) =>
        rows
            .OrderBy(r => r.FechaAtencion)
            .Select(r => new FedEventoMaterno(
                r.FechaAtencion.Date,
                r.IdCita,
                r.CodigoItem.Trim(),
                r.ValorLab,
                r.Hemoglobina,
                ResolverSemanasGestacion(r.CodigoItem.Trim(), r.ValorLab)))
            .ToList();

    public static bool EsPartoInstitucional(string codigo, string? lab) =>
        codigo.StartsWith("O800", StringComparison.OrdinalIgnoreCase);

    public static bool Coincide(string codigo, params string[] prefijos) =>
        prefijos.Any(p => codigo.StartsWith(p, StringComparison.OrdinalIgnoreCase));

    public static int? ParseSemanas(string? lab)
    {
        if (string.IsNullOrWhiteSpace(lab)) return null;
        var t = lab.Trim().Replace(',', '.');
        if (int.TryParse(t.Split('.')[0], out var sg) && sg is >= 4 and <= 45) return sg;
        return null;
    }

    public static int? ResolverSemanasGestacion(string codigo, string? lab)
    {
        var sg = ParseSemanas(lab);
        if (sg.HasValue) return sg;

        if (Coincide(codigo, "Z3591", "Z3491")) return 10;
        if (Coincide(codigo, "Z3592", "Z3492")) return 20;
        if (Coincide(codigo, "Z3593", "Z3493")) return 32;
        return null;
    }

    public static int? SemanasAlParto(IReadOnlyList<FedEventoMaterno> ev, DateTime fechaParto)
    {
        var delParto = ev
            .Where(e => EsPartoInstitucional(e.Codigo, e.ValorLab) && e.Fecha == fechaParto)
            .Select(e => ParseSemanas(e.ValorLab))
            .FirstOrDefault(x => x.HasValue);
        if (delParto.HasValue) return delParto;

        return ev
            .Where(e => e.Fecha <= fechaParto && e.SemanasGestacion.HasValue)
            .OrderByDescending(e => e.Fecha)
            .Select(e => e.SemanasGestacion)
            .FirstOrDefault();
    }

    public static bool TienePerfilObstetrico1erTrim(IReadOnlyList<FedEventoMaterno> ev) =>
        ev.Any(e => Coincide(e.Codigo, CodigoPerfilObstetrico)
            && e.SemanasGestacion is <= SemanasMaxPrimerTrim);

    public static bool TieneExamen1erTrim(IReadOnlyList<FedEventoMaterno> ev, string[] codigos) =>
        ev.Any(e => Coincide(e.Codigo, codigos)
            && e.SemanasGestacion is <= SemanasMaxPrimerTrim);

    public static int ContarPrenatalesPorTrimestre(IReadOnlyList<FedEventoMaterno> ev, int trimestre)
    {
        var dias = new HashSet<DateTime>();
        foreach (var e in ev.Where(x => Coincide(x.Codigo, CodigosPrenatal)))
        {
            var sg = e.SemanasGestacion;
            if (!sg.HasValue) continue;
            var esT1 = sg <= SemanasMaxPrimerTrim;
            var esT2 = sg >= SemanasMinSegundoTrim && sg <= SemanasMaxSegundoTrim;
            var esT3 = sg >= SemanasMinTercerTrim;
            var ok = trimestre switch
            {
                1 => esT1,
                2 => esT2,
                3 => esT3,
                _ => false
            };
            if (ok) dias.Add(e.Fecha);
        }
        return dias.Count;
    }

    public static int ContarSuplementosConIntervalo(IReadOnlyList<FedEventoMaterno> ev)
    {
        var fechas = ev
            .Where(e => Coincide(e.Codigo, "99199.26")
                || (Coincide(e.Codigo, "O990") && ev.Any(x => x.IdCita == e.IdCita && Coincide(x.Codigo, "99199.26"))))
            .Select(e => e.Fecha)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (fechas.Count < 5) return fechas.Count;

        var cadena = 1;
        for (var i = 1; i < fechas.Count; i++)
        {
            var dias = (fechas[i] - fechas[i - 1]).Days;
            if (dias is >= 21 and <= 45) cadena++;
        }
        return cadena >= 5 ? fechas.Count : Math.Min(fechas.Count, cadena);
    }

    public static bool CumplePaqueteIntegrado(IReadOnlyList<FedEventoMaterno> ev, out List<(string Codigo, bool Cumple)> checks)
    {
        var perfil = TienePerfilObstetrico1erTrim(ev);
        var hb = TieneExamen1erTrim(ev, CodigosHb);
        var sif = TieneExamen1erTrim(ev, CodigosSifilis);
        var vih = TieneExamen1erTrim(ev, CodigosVih);
        var oru = TieneExamen1erTrim(ev, CodigosOrina);
        var examenes = perfil || (hb && sif && vih && oru);

        var t1 = ContarPrenatalesPorTrimestre(ev, 1) >= 1;
        var t2 = ContarPrenatalesPorTrimestre(ev, 2) >= 2;
        var t3 = ContarPrenatalesPorTrimestre(ev, 3) >= 3;
        var supl = ContarSuplementosConIntervalo(ev) >= 5;

        checks =
        [
            ("PERFIL-OBS", perfil),
            ("EXAM-HB", hb),
            ("EXAM-SIF", sif),
            ("EXAM-VIH", vih),
            ("EXAM-ORU", oru),
            ("EXAM-1T", examenes),
            ("PREN-T1", t1),
            ("PREN-T2", t2),
            ("PREN-T3", t3),
            ("SUPL-5", supl)
        ];

        return examenes && t1 && t2 && t3 && supl;
    }
}
