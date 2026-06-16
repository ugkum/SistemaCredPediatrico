namespace SistemaCredPediatrico.Services.IndicadoresBucal;

internal static class HisSaludBucalHelper
{
    public static readonly string[] CodigosPreventivoMenor11 =
        ["D0150", "D1330", "D1310", "D1110", "D1206", "D1208", "D1351"];

    public static readonly string[] CodigosRecuperativo =
        ["D2395", "E2398", "E2395", "E2396", "D2330", "D2331", "D2391", "D2392",
         "D7140", "D7111", "D7176", "D4355", "D4341", "E1352"];

    public static bool EsMenor11(string tipoEdad, int edadReg) =>
        (string.Equals(tipoEdad, "D", StringComparison.OrdinalIgnoreCase) && edadReg is >= 0 and <= 29)
        || (string.Equals(tipoEdad, "M", StringComparison.OrdinalIgnoreCase) && edadReg is >= 1 and <= 11)
        || (string.Equals(tipoEdad, "A", StringComparison.OrdinalIgnoreCase) && edadReg <= 11);

    public static bool Es3a11Anios(string tipoEdad, int edadReg) =>
        string.Equals(tipoEdad, "A", StringComparison.OrdinalIgnoreCase) && edadReg is >= 3 and <= 11;

    public static bool EsAdolescente12a17(string tipoEdad, int edadReg) =>
        string.Equals(tipoEdad, "A", StringComparison.OrdinalIgnoreCase) && edadReg is >= 12 and <= 17;

    public static bool EsCodigo(string codigo, params string[] prefijos)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        var c = codigo.Trim().ToUpperInvariant();
        return prefijos.Any(p => c.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    public static string? NormalizarLab(string? lab)
    {
        if (string.IsNullOrWhiteSpace(lab)) return null;
        return lab.Trim().ToUpperInvariant();
    }

    public static bool LabEs(string? lab, string esperado) =>
        string.Equals(NormalizarLab(lab), esperado, StringComparison.OrdinalIgnoreCase);

    public static bool LabVacio(string? lab) => string.IsNullOrWhiteSpace(lab);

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

internal readonly record struct NominalBucalRow(
    int Mes,
    int IdEstablecimiento,
    long IdCita,
    long IdPacienteHis,
    string CodigoItem,
    string? ValorLab,
    int IdCorrelativo,
    string TipoEdad,
    int EdadReg);

internal sealed class BucalAcumulador
{
    public int Primera;
    public int Segunda;

    public void AddPrimera(int n = 1) => Primera += n;
    public void AddSegunda(int n = 1) => Segunda += n;

    public decimal PctAvance => HisSaludBucalHelper.Pct(Segunda, Primera);
}
