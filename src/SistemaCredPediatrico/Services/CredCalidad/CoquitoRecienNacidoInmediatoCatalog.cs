namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Atención inmediata del recién nacido normal (HIS ENFERMERÍA UPS 301203).
/// Trío obligatorio en un mismo Id_Cita, sin LAB, solo 0 día(s) de vida.
/// </summary>
public static class CoquitoRecienNacidoInmediatoCatalog
{
    /// <summary>Solo auditar nacimientos recientes (evita miles de obs. en cargas 2020–2021).</summary>
    public const int AniosVigenciaAuditoria = 3;

    public const string CodigoAtencionInmediata = "99436";
    public const string CodigoContactoPiel = "99436.02";
    public const string CodigoExamenFisico = "99431";

    public static readonly string[] CodigosRequeridos =
    {
        CodigoAtencionInmediata,
        CodigoContactoPiel,
        CodigoExamenFisico
    };

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoAtencionInmediata] = "Atención inmediata del recién nacido",
        [CodigoContactoPiel] = "Contacto piel a piel",
        [CodigoExamenFisico] = "Examen físico del RN normal"
    };

    public static bool EsCodigo(string? dx) =>
        CodigosRequeridos.Any(c => CalidadCodigos.DxEq(dx, c));

    public static bool EsRn0Dias(CalidadFila f) =>
        f.TipoEdad == "D" && f.EdadReg == 0;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        fechaNacimiento.Date >= DateTime.Today.AddYears(-AniosVigenciaAuditoria);

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoTrioEsperado() =>
        "RN 0 día(s): 99436 + 99436.02 + 99431 en el mismo Id_Cita, tipo D, sin LAB (HIS ENFERMERÍA)";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);
}
