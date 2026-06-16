namespace SistemaCredPediatrico.Services.IndicadoresMaterno;

internal static class HisMaternoGestionHelper
{
    public static readonly string[] Meses =
    [
        "", "Ene", "Feb", "Mar", "Abr", "May", "Jun",
        "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
    ];

    public static readonly string[] MesesLargos =
    [
        "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    ];

    public static string MesCorto(int mes) =>
        mes is >= 1 and <= 12 ? Meses[mes] : mes.ToString();

    public static string MesLargo(int mes) =>
        mes is >= 1 and <= 12 ? MesesLargos[mes] : mes.ToString();

    public static bool EsCodigoGestante(string codigo) =>
        EsCodigo(codigo, "Z3591", "Z3592", "Z3593");

    public static bool EsCodigo(string codigo, params string[] prefijos)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        var c = codigo.Trim();
        return prefijos.Any(p => c.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    public static bool LabEs(string? valorLab, params string[] valores)
    {
        var lab = NormalizarLab(valorLab);
        return valores.Any(v => string.Equals(lab, v, StringComparison.OrdinalIgnoreCase));
    }

    public static string? NormalizarLab(string? valorLab)
    {
        if (string.IsNullOrWhiteSpace(valorLab)) return null;
        return valorLab.Trim().ToUpperInvariant();
    }

    public static bool EsGestanteCaptada(string codigo, int correlativo, string? lab) =>
        EsCodigoGestante(codigo) && correlativo == 1 && LabEs(lab, "1");

    public static bool EsGestanteControlada(string codigo, int correlativo, string? lab) =>
        EsCodigo(codigo, "Z3592", "Z3593") && correlativo == 1 && LabEs(lab, "6");

    public static bool EsGestanteITrimestre(string codigo, int correlativo, string? lab) =>
        EsCodigo(codigo, "Z3591") && correlativo == 1 && LabEs(lab, "1");

    public static bool EsAdolescente(string codigo, int correlativo, string? lab, string tipoEdad, int edadReg) =>
        EsCodigoGestante(codigo) && correlativo == 1 && LabEs(lab, "1")
        && string.Equals(tipoEdad, "A", StringComparison.OrdinalIgnoreCase)
        && edadReg is >= 10 and <= 19;

    public static bool EsSuplementada(string codigo, int correlativo, string? lab, long idCita, HashSet<long> citasGestante) =>
        EsCodigo(codigo, "99199.26", "Z298")
        && correlativo == 1
        && LabEs(lab, "6", "SF6")
        && citasGestante.Contains(idCita);

    public static bool EsPartoInstitucional(string codigo, string? lab) =>
        EsCodigo(codigo, "O8000", "O8001") && string.IsNullOrWhiteSpace(lab);

    public static decimal Pct(int numerador, int denominador) =>
        denominador > 0 ? Math.Round(100m * numerador / denominador, 1) : 0m;

    public static string ResolverAgruparDefault(string rol, int? filtroIpress, int? filtroMicro)
    {
        if (rol is "Enfermero" or "Tecnico") return "mes";
        if (filtroIpress.HasValue) return "mes";
        if (rol == "JefeMicrored" || filtroMicro.HasValue) return "ipress";
        if (rol is "JefeRed" or "SuperAdmin" or "Informatica") return "microred";
        return "mes";
    }
}
