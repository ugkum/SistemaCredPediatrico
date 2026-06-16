namespace SistemaCredPediatrico.Services.IndicadoresBucal;

internal static class BucalMetaCatalogo
{
    internal readonly record struct MetaDef(
        string IdIndicador,
        string IdMeta,
        string ClaveGrafico,
        string ClaveCategoria,
        string DescripcionDefault);

    internal static readonly MetaDef[] Todas =
    [
        new("ODO-001", "NE-001", "preventivo-menor11", "eval-oral", "Evaluación oral completa"),
        new("ODO-001", "NE-002", "preventivo-menor11", "higiene", "Instrucción higiene oral"),
        new("ODO-001", "NE-003", "preventivo-menor11", "asesoria", "Asesoría nutricional"),
        new("ODO-001", "NE-004", "preventivo-menor11", "profilaxis", "Profilaxis dental"),
        new("ODO-001", "NE-005", "preventivo-menor11", "fluor", "Aplicación flúor barniz"),
        new("ODO-001", "NE-006", "preventivo-menor11", "sellantes", "Sellantes"),

        new("ODO-002", "PE-001", "alta-basica-3-11", "abo", "Alta básica odontológica"),

        new("ODO-003", "DE-001", "preventivo-adolescente", "a-eval", "Evaluación oral completa"),
        new("ODO-003", "DE-002", "preventivo-adolescente", "a-hig", "Instrucción higiene oral"),
        new("ODO-003", "DE-003", "preventivo-adolescente", "a-ases", "Asesoría nutricional"),
        new("ODO-003", "DE-004", "preventivo-adolescente", "a-prof", "Profilaxis dental"),
        new("ODO-003", "DE-005", "preventivo-adolescente", "a-fluor", "Aplicación flúor"),

        new("ODO-004", "LE-001", "recuperativo-todos", "ion-t", "Restauración ionómero"),
        new("ODO-004", "LE-002", "recuperativo-todos", "res-t", "Restauración resina"),
        new("ODO-004", "LE-003", "recuperativo-todos", "exo-t", "Exodoncia dentales"),
        new("ODO-004", "LE-004", "recuperativo-todos", "des-t", "Destartraje"),

        new("ODO-005", "RE-001", "recuperativo-menor11", "ion-m11", "Restauración ionómero"),
        new("ODO-005", "RE-002", "recuperativo-menor11", "res-m11", "Restauración resina"),

        new("ODO-006", "GE-001", "gestantes-odonto", "eval-g", "Evaluación oral completa"),
        new("ODO-006", "GE-002", "gestantes-odonto", "hig-g", "Instrucción higiene oral"),
        new("ODO-006", "GE-003", "gestantes-odonto", "ases-g", "Asesoría nutricional"),
        new("ODO-006", "GE-004", "gestantes-odonto", "prof-g", "Profilaxis dental"),
        new("ODO-006", "GE-005", "gestantes-odonto", "fluor-g", "Aplicación flúor")
    ];

    private static readonly Dictionary<string, MetaDef> PorIdMeta =
        Todas.ToDictionary(m => m.IdMeta, m => m, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, MetaDef> PorClave =
        Todas.ToDictionary(m => $"{m.ClaveGrafico}|{m.ClaveCategoria}", m => m, StringComparer.OrdinalIgnoreCase);

    public static bool TryPorIdMeta(string idMeta, out MetaDef def) =>
        PorIdMeta.TryGetValue(idMeta.Trim(), out def!);

    public static bool TryPorClave(string claveGrafico, string claveCategoria, out MetaDef def) =>
        PorClave.TryGetValue($"{claveGrafico}|{claveCategoria}", out def!);

    public static MetaDef? Buscar(string? idIndicador, string? idMeta)
    {
        if (!string.IsNullOrWhiteSpace(idMeta) && TryPorIdMeta(idMeta, out var d)) return d;
        if (string.IsNullOrWhiteSpace(idIndicador) || string.IsNullOrWhiteSpace(idMeta)) return null;
        return Todas.FirstOrDefault(m =>
            m.IdIndicador.Equals(idIndicador, StringComparison.OrdinalIgnoreCase)
            && m.IdMeta.Equals(idMeta, StringComparison.OrdinalIgnoreCase));
    }
}