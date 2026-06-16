using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal sealed record FedEventoAdolescente(
    DateTime Fecha,
    long IdCita,
    int IdEstablecimiento,
    string Codigo,
    string? ValorLab,
    decimal? Hemoglobina);

internal static class FedSi03HisHelper
{
    public static readonly Dictionary<string, (string Titulo, string Meta)> Fichas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["SI-03.01"] = (
                "Condición previa — dosaje de hemoglobina (adolescente 12-17)",
                "Meta ref. ~70% · Verif. Mayo/Nov 2026"),
            ["SI-03.02"] = (
                "Prestaciones priorizadas — hierro, consejería y 2do Hb",
                "Meta ref. ~4% · Verif. Mayo/Nov 2026"),
        };

    public static readonly string[] CodigosHb = ["85018", "85018.01", "85031"];
    public static readonly string[] CodigosAnemia = ["D509", "D649"];
    public static readonly string[] CodigosHierro = ["99199.26"];
    public static readonly string[] CodigosConsejeria = ["99403.01", "99403"];
    public static readonly string[] CodigosGestante =
        ["Z3491", "Z3492", "Z3493", "Z3591", "Z3592", "Z3593", "Z349", "Z359"];
    public static readonly string[] CodigosVacuna =
        ["90649", "90670", "90717", "90658", "90688", "90746", "90714", "90749.05"];
    public const string CodigoTelemedicina = "99499";
    public const int DiasMesesPreviosHb = 119;
    public const int DiasSegundoHbMin = 75;
    public const int DiasSegundoHbMax = 105;

    public static List<FedEventoAdolescente> MapearEventos(IEnumerable<HisNominalStaging> rows) =>
        rows
            .OrderBy(r => r.FechaAtencion)
            .Select(r => new FedEventoAdolescente(
                r.FechaAtencion.Date,
                r.IdCita,
                r.IdEstablecimiento,
                r.CodigoItem.Trim(),
                r.ValorLab,
                r.Hemoglobina))
            .ToList();

    public static bool Coincide(string codigo, params string[] prefijos) =>
        prefijos.Any(p => codigo.StartsWith(p, StringComparison.OrdinalIgnoreCase));

    public static int EdadAnios(DateTime fechaNacimiento, DateTime fecha)
    {
        var edad = fecha.Year - fechaNacimiento.Year;
        if (fecha.Date < fechaNacimiento.Date.AddYears(edad)) edad--;
        return edad;
    }

    public static bool EsAdolescenteMujer(DateTime fechaNacimiento, string genero, DateTime fecha) =>
        genero.Equals("F", StringComparison.OrdinalIgnoreCase)
        && EdadAnios(fechaNacimiento, fecha) is >= 12 and <= 17;

    public static bool EsHb(string codigo) => Coincide(codigo, CodigosHb);
    public static bool EsAnemia(string codigo) => Coincide(codigo, CodigosAnemia);
    public static bool EsHierro(string codigo) => Coincide(codigo, CodigosHierro);
    public static bool EsConsejeria(string codigo) => Coincide(codigo, CodigosConsejeria);
    public static bool EsGestante(string codigo) => Coincide(codigo, CodigosGestante);
    public static bool EsVacuna(string codigo) => Coincide(codigo, CodigosVacuna);
    public static bool EsTelemedicina(string codigo) => Coincide(codigo, CodigoTelemedicina);

    public static bool PacienteGestante(IReadOnlyList<FedEventoAdolescente> ev) =>
        ev.Any(e => EsGestante(e.Codigo));

    public static bool AtencionExcluida(IReadOnlyList<FedEventoAdolescente> delDia)
    {
        if (delDia.Count == 0) return true;
        if (delDia.All(e => EsVacuna(e.Codigo))) return true;
        if (delDia.All(e => EsTelemedicina(e.Codigo))) return true;
        return false;
    }

    public static bool TieneHbMismoDia(IReadOnlyList<FedEventoAdolescente> delDia) =>
        delDia.Any(e => EsHb(e.Codigo));

    public static IEnumerable<DateTime> DiasAtencionMes(
        IReadOnlyList<FedEventoAdolescente> ev, DateTime inicioMes, DateTime finMes)
    {
        var dias = new HashSet<DateTime>();
        foreach (var g in ev.Where(e => e.Fecha >= inicioMes && e.Fecha <= finMes).GroupBy(e => e.Fecha))
        {
            if (!AtencionExcluida(g.ToList()))
                dias.Add(g.Key);
        }
        return dias;
    }

    public static bool EvaluarSi0301(
        IReadOnlyList<FedEventoAdolescente> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        if (PacienteGestante(ev))
        {
            checks = [("NO-GEST", false)];
            return false;
        }

        var diasAtencion = DiasAtencionMes(ev, inicioMes, finMes).ToList();
        var enDenominador = diasAtencion.Count > 0;

        var hbMismoDia = diasAtencion.Any(dia =>
        {
            var delDia = ev.Where(e => e.Fecha == dia).ToList();
            return TieneHbMismoDia(delDia);
        });

        checks =
        [
            ("ATEN-MES", enDenominador),
            ("HB-DIA", hbMismoDia)
        ];

        return enDenominador && hbMismoDia;
    }

    public static DateTime? FechaHbIndiceSinAnemia(
        IReadOnlyList<FedEventoAdolescente> ev, DateTime inicioMes)
    {
        var objetivo = inicioMes.AddDays(-DiasMesesPreviosHb);
        var ventanaDesde = objetivo.AddDays(-15);
        var ventanaHasta = objetivo.AddDays(15);

        foreach (var fecha in ev.Where(e => EsHb(e.Codigo))
                     .Select(e => e.Fecha)
                     .Distinct()
                     .Where(f => f >= ventanaDesde && f <= ventanaHasta)
                     .OrderBy(f => f))
        {
            var delDia = ev.Where(e => e.Fecha == fecha).ToList();
            if (delDia.Any(e => EsAnemia(e.Codigo)))
                continue;
            return fecha;
        }

        return null;
    }

    public static bool EvaluarSi0302(
        IReadOnlyList<FedEventoAdolescente> ev, DateTime inicioMes, DateTime finMes,
        out List<(string Codigo, bool Cumple)> checks)
    {
        if (PacienteGestante(ev))
        {
            checks = [("NO-GEST", false)];
            return false;
        }

        var diasMes = DiasAtencionMes(ev, inicioMes, finMes).Any();
        var fechaIndice = FechaHbIndiceSinAnemia(ev, inicioMes);
        var enDenominador = diasMes && fechaIndice.HasValue;

        var delIndice = fechaIndice.HasValue
            ? ev.Where(e => e.Fecha == fechaIndice.Value).ToList()
            : [];

        var hierroIndice = delIndice.Any(e => EsHierro(e.Codigo));
        var consejeria = delIndice.Any(e => EsConsejeria(e.Codigo));
        var paqueteIndice = hierroIndice && consejeria;

        var segundoHb = false;
        if (fechaIndice.HasValue && hierroIndice)
        {
            var desde = fechaIndice.Value.AddDays(DiasSegundoHbMin);
            var hasta = fechaIndice.Value.AddDays(DiasSegundoHbMax);
            segundoHb = ev.Any(e => EsHb(e.Codigo) && e.Fecha >= desde && e.Fecha <= hasta);
        }

        var cumple = enDenominador && paqueteIndice && segundoHb;

        checks =
        [
            ("ATEN-MES", diasMes),
            ("HB-119D", fechaIndice.HasValue),
            ("SIN-ANEM", fechaIndice.HasValue && !delIndice.Any(e => EsAnemia(e.Codigo))),
            ("HIERRO-IDX", hierroIndice),
            ("CONSEJ-IDX", consejeria),
            ("HB-3M", segundoHb)
        ];

        return cumple;
    }
}
