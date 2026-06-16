namespace SistemaCredPediatrico.Services.Fed;

public enum FedMc01Variante
{
    Departamental,
    QuintilQ1Q2
}

internal static class FedMc01VarianteHelper
{
    public static FedMc01Variante Parse(string? raw) =>
        raw?.Trim().ToLowerInvariant() switch
        {
            "q1q2" or "q1-q2" or "quintil" => FedMc01Variante.QuintilQ1Q2,
            _ => FedMc01Variante.Departamental
        };

    public static string Slug(FedMc01Variante v) =>
        v == FedMc01Variante.QuintilQ1Q2 ? "q1q2" : "depto";

    public static (string Titulo, string Meta, string DenominadorNota) Info(FedMc01Variante v) =>
        v switch
        {
            FedMc01Variante.QuintilQ1Q2 => (
                "Paquete integrado — gestante Q1-Q2 pobreza (parto institucional)",
                "Verif. Sep–Nov 2026 · Distritos quintiles 1 y 2 · ref. ~41.5%",
                "Denominador: parto institucional (O800) · ≥37 SG · DNI · procedencia distrito Q1/Q2 (ubigeo adscripción HIS hasta CNV)"),
            _ => (
                "Paquete integrado — gestante (parto institucional del departamento)",
                "Verif. Sep–Nov 2026 · Todo el departamento · ref. ~41%",
                "Denominador: parto institucional (O800) en el mes · ≥37 SG · DNI (CNV pendiente)")
        };
}
