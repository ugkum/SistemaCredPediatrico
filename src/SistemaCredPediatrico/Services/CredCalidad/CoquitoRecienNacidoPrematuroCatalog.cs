namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>
/// Atención inmediata del recién nacido prematuro (HIS — RN menor a 37 semanas).
/// Cuádruplo en un mismo Id_Cita: 99436 + 99436.02 + 99431 + (P073 o P0712), sin LAB.
/// </summary>
public static class CoquitoRecienNacidoPrematuroCatalog
{
    public const string CodigoPrematuro = "P073";
    public const string CodigoBajoPeso = "P0712";
    public const string CodigoBajoPesoAlt = "P07.3";

    public static readonly string[] CodigosCondicion =
    {
        CodigoPrematuro,
        CodigoBajoPeso,
        CodigoBajoPesoAlt
    };

    public static readonly string[] CodigosBaseRequeridos = CoquitoRecienNacidoInmediatoCatalog.CodigosRequeridos;

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoPrematuro] = "RN prematuro",
        [CodigoBajoPeso] = "RN bajo peso al nacer",
        [CodigoBajoPesoAlt] = "RN bajo peso al nacer"
    };

    public static bool EsCodigoCondicion(string? dx) =>
        CodigosCondicion.Any(c => CalidadCodigos.DxEq(dx, c));

    public static bool EsCodigo(string? dx) =>
        CoquitoRecienNacidoInmediatoCatalog.EsCodigo(dx) || EsCodigoCondicion(dx);

    /// <summary>0–1 día(s) de vida (formulario HIS prematuro).</summary>
    public static bool EsEdadPrematuro(CalidadFila f) =>
        f.TipoEdad == "D" && f.EdadReg is >= 0 and <= 1;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool EsCitaPrematuro(CalidadDataset ds, long idCita) =>
        ds.CitaTieneAlguno(idCita, CodigoPrematuro, CodigoBajoPeso);

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d)
            ? d
            : CoquitoRecienNacidoInmediatoCatalog.Descripcion(codigo);

    public static string TextoCuadruploEsperado() =>
        "RN prematuro 0–1 día(s): 99436 + 99436.02 + 99431 + (P073 o P0712) en el mismo Id_Cita, tipo D, sin LAB";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);
}
