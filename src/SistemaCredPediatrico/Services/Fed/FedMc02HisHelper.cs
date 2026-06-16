using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedMc02HisHelper
{
    public const string Penta = "90722";
    public const string Polio = "90713";
    public const string Neumo = "90670";
    public const string Rota = "90681";
    public const string CodigoHierro = "99199.17";
    public const string CodigoMicro = "99199.19";

    public const int M2Min = 58;
    public const int M2Max = 89;
    public const int M4Min = 118;
    public const int M4Max = 149;
    public const int M6Min = 178;
    public const int M6Max = 209;
    public const int M8Max = 240;
    public const int M4SupMin = 120;
    public const int M5SupMax = 179;

    public static int EdadDias(DateTime fnac, DateTime fecha) =>
        (fecha.Date - fnac.Date).Days;

    public static List<FedEventoHis> MapearEventos(IEnumerable<HisNominalStaging> rows, DateTime fnac) =>
        rows.OrderBy(r => r.FechaAtencion).Select(r => new FedEventoHis(
            r.FechaAtencion.Date,
            EdadDias(fnac, r.FechaAtencion),
            r.CodigoItem.Trim(),
            r.ValorLab,
            r.TipoDiagnostico,
            r.Hemoglobina)).ToList();

    public static bool EsDenominadorMc02(int edadDiasRef) => edadDiasRef < 365;

    public static bool CoincideVacuna(string codigo, string esperado) =>
        codigo.StartsWith(esperado, StringComparison.OrdinalIgnoreCase);

    public static FedEventoHis? PrimeraVacuna(IReadOnlyList<FedEventoHis> ev, string cod, int edadMin, int edadMax) =>
        ev.FirstOrDefault(e => CoincideVacuna(e.Codigo, cod) && e.EdadDias >= edadMin && e.EdadDias <= edadMax);

    public static bool EsHb(string codigo) =>
        codigo.StartsWith("85018", StringComparison.OrdinalIgnoreCase) ||
        codigo.StartsWith("85031", StringComparison.OrdinalIgnoreCase);

    public static FedEventoHis? PrimerHb6M(IReadOnlyList<FedEventoHis> ev) =>
        ev.FirstOrDefault(e => EsHb(e.Codigo) && e.EdadDias >= M6Min && e.EdadDias <= M6Max);

    /// <summary>Hierro preventivo COQUITO: 99199.17 o Z298 (no 99199.19 multimicronutrientes).</summary>
    public static bool EsHierro99199(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        var c = codigo.Trim().ToUpperInvariant();
        return c.StartsWith(CodigoHierro, StringComparison.OrdinalIgnoreCase)
            || c.StartsWith("Z298", StringComparison.OrdinalIgnoreCase);
    }

    public static bool EsMicro99199(string codigo) =>
        !string.IsNullOrWhiteSpace(codigo) &&
        codigo.Trim().StartsWith(CodigoMicro, StringComparison.OrdinalIgnoreCase);

    public static bool EsAnemia(string codigo, string? tdx) =>
        CalidadCodigos.DxIn(codigo, "D509", "D649") && CalidadCodigos.EsDefinitivo(tdx);

    public static int MesCoquito(DateTime fnac, DateTime fecha) =>
        CredGrupoEdadHelper.CalcularEdadMeses(fnac, fecha);

    /// <summary>99199.17 con Valor_Lab COQUITO válido para el mes de edad.</summary>
    public static bool LabCoquitoValido99199(DateTime fnac, FedEventoHis e)
    {
        if (!EsHierro99199(e.Codigo)) return false;
        if (!CoquitoSuplementacionCatalog.TieneLabRegistrado(e.ValorLab))
            return false;

        var mes = MesCoquito(fnac, e.Fecha);
        if (mes is < 4 or > 11) return false;

        var esperado = CoquitoSuplementacionCatalog.LabEsperadoMesNormal(mes);
        if (esperado != null && CoquitoSuplementacionCatalog.LabCoincide(e.ValorLab, esperado))
            return true;

        var ta = CoquitoSuplementacionCatalog.LabTaEsperadoMes(mes);
        return ta != null && CoquitoSuplementacionCatalog.LabCoincide(e.ValorLab, ta);
    }

    public static string EtiquetaLabCoquito(FedEventoHis e) =>
        CoquitoSuplementacionCatalog.NormalizarLab(e.ValorLab) ?? e.ValorLab ?? "✓";

    public static IEnumerable<FedEventoHis> EntregasHierro99199Coquito(
        IReadOnlyList<FedEventoHis> ev, DateTime fnac, int edadMin, int? edadMax = null)
    {
        foreach (var e in ev)
        {
            if (e.EdadDias < edadMin) continue;
            if (edadMax.HasValue && e.EdadDias > edadMax.Value) continue;
            if (LabCoquitoValido99199(fnac, e)) yield return e;
        }
    }

    public static bool Suplementacion4a5M(IReadOnlyList<FedEventoHis> ev, DateTime fnac) =>
        EntregasHierro99199Coquito(ev, fnac, M4SupMin, M5SupMax).Any();

    public static FedEventoHis? PrimeraSuplementacion4a5M(IReadOnlyList<FedEventoHis> ev, DateTime fnac) =>
        EntregasHierro99199Coquito(ev, fnac, M4SupMin, M5SupMax).FirstOrDefault();

    public static int ContarHierro99199Coquito(IReadOnlyList<FedEventoHis> ev, DateTime fnac, int edadMin) =>
        EntregasHierro99199Coquito(ev, fnac, edadMin).Count();

    public static int ContarMicro99199(IReadOnlyList<FedEventoHis> ev, int edadMin) =>
        ev.Count(e => EsMicro99199(e.Codigo) && e.EdadDias >= edadMin);

    public static bool TieneAnemiaRegistrada(IReadOnlyList<FedEventoHis> ev) =>
        ev.Any(e => EsAnemia(e.Codigo, e.TipoDx));

    /// <summary>
    /// 6-11M: ≥2 entregas 99199.17 COQUITO preventivo, o ≥6 multimicronutrientes 99199.19,
    /// o ≥3 entregas 99199.17 con dx anemia D509/D649 (tratamiento).
    /// </summary>
    public static bool Suplementacion6a11M(IReadOnlyList<FedEventoHis> ev, DateTime fnac, int edadRef)
    {
        if (edadRef < M6Min) return true;

        var hierro = ContarHierro99199Coquito(ev, fnac, M6Min);
        var micro = ContarMicro99199(ev, M6Min);
        var anemia = TieneAnemiaRegistrada(ev);

        if (anemia && hierro >= 3) return true;
        if (hierro >= 2) return true;
        if (micro >= 6) return true;
        return false;
    }

    public static (int Hierro, int Micro, bool Anemia, bool TratamientoOk) DetalleSuplementacion6a11M(
        IReadOnlyList<FedEventoHis> ev, DateTime fnac, int edadRef)
    {
        if (edadRef < M6Min) return (0, 0, false, true);
        var hierro = ContarHierro99199Coquito(ev, fnac, M6Min);
        var micro = ContarMicro99199(ev, M6Min);
        var anemia = TieneAnemiaRegistrada(ev);
        var tratOk = anemia && hierro >= 3;
        return (hierro, micro, anemia, tratOk);
    }

    public static bool RotavirusOk(IReadOnlyList<FedEventoHis> ev)
    {
        var d1 = PrimeraVacuna(ev, Rota, M2Min, M2Max);
        var d2 = PrimeraVacuna(ev, Rota, M4Min, Math.Min(M4Max, M8Max));
        if (d1 == null || d2 == null) return false;
        if (d2.EdadDias > M8Max) return false;
        return (d2.Fecha - d1.Fecha).Days >= 28;
    }

    public static (FedEventoHis? D1, FedEventoHis? D2) RotavirusDosis(IReadOnlyList<FedEventoHis> ev) =>
        (PrimeraVacuna(ev, Rota, M2Min, M2Max), PrimeraVacuna(ev, Rota, M4Min, Math.Min(M4Max, M8Max)));
}
