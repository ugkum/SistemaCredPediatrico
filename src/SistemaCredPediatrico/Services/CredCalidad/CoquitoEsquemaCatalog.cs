namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

/// <summary>Columnas de seguimiento por módulo — esquema COQUITO / SYMAD Red Chota.</summary>
public static class CoquitoEsquemaCatalog
{
    public record Columna(string Clave, string Etiqueta, string[] CodigosCpms, string? Lab = null);

    private static readonly string[] CodigosInfluenza = ["90657", "90687"];
    private static readonly string[] CodigosAnemiaDx = ["D509", "D649"];

    public static IReadOnlyList<Columna> ColumnasModulo(string modulo, string? tabGrupo) =>
        modulo switch
        {
            "vacunas" when tabGrupo == "monitoreo" => ColumnasVacunasMonitoreo(),
            "vacunas" => ColumnasVacunas(tabGrupo),
            "anemia" => ColumnasAnemia(tabGrupo),
            "suplementacion" => ColumnasSuplementacion(tabGrupo),
            _ => Array.Empty<Columna>()
        };

    /// <summary>Unión de columnas de todos los grupos etarios (pestaña Todos).</summary>
    public static IReadOnlyList<Columna> ColumnasModuloUnion(string modulo)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<Columna>();
        foreach (var tab in CredGrupoEdadHelper.TabsPediatricos.Select(t => t.Clave))
        {
            foreach (var col in ColumnasModulo(modulo, tab))
            {
                if (seen.Add(col.Clave))
                    list.Add(col);
            }
        }
        return list;
    }

    /// <summary>Matriz estilo Power BI / DATA_ETL VACUNAS — código CPMS × Lab.</summary>
    public static IReadOnlyList<Columna> ColumnasVacunasMonitoreo() =>
    [
        new("90633_du", "DU", ["90633", "90633.01"], "DU"),
        new("90657_1", "1", CodigosInfluenza, "1"),
        new("90657_2", "2", CodigosInfluenza, "2"),
        new("90670_1", "1", ["90670"], "1"),
        new("90670_2", "2", ["90670"], "2"),
        new("90670_3", "3", ["90670"], "3"),
        new("90681_1", "1", ["90681"], "1"),
        new("90681_2", "2", ["90681"], "2"),
        new("90701_da", "DA", ["90701"], "DA"),
        new("90707_1", "1", ["90707"], "1"),
        new("90707_2", "2", ["90707"], "2"),
        new("90707_da", "DA", ["90707"], "DA"),
        new("90712_du", "DU", ["90712"], "DU"),
        new("90713_3", "3", ["90713", "90712"], "3"),
        new("90713_da", "DA", ["90713"], "DA"),
        new("90716_du", "DU", ["90716"], "DU"),
        new("90717_du", "DU", ["90717"], "DU"),
        new("90722_1", "1", ["90722"], "1"),
        new("90722_2", "2", ["90722"], "2"),
        new("90722_3", "3", ["90722"], "3"),
    ];

    public static string EtiquetaGrupoVacuna(string clave) => clave switch
    {
        var k when k.StartsWith("90633") => "90633 HP-A",
        var k when k.StartsWith("90657") => "90657 INFLU",
        var k when k.StartsWith("90670") => "90670 NEUMO",
        var k when k.StartsWith("90681") => "90681 ROTA",
        var k when k.StartsWith("90701") => "90701 DPT",
        var k when k.StartsWith("90707") => "90707 SPR",
        var k when k.StartsWith("90712") => "90712 APO",
        var k when k.StartsWith("90713") => "90713 IPV",
        var k when k.StartsWith("90716") => "90716 VARICELA",
        var k when k.StartsWith("90717") => "90717 AMARILLA",
        var k when k.StartsWith("90722") => "90722 PENTA",
        _ => clave
    };

    public static IReadOnlyList<Columna> ColumnasVacunas(string? tab) => tab switch
    {
        "rn" =>
        [
            new("bcg", "BCG", ["90585"]),
            new("hvb", "HVB", ["90744"]),
            new("pai", "PAI", ["90723"]),
        ],
        "m1" =>
        [
            new("ipv1", "IPV1", ["90713"], "1"),
            new("ipv2", "IPV2", ["90713"], "2"),
            new("ipv3", "IPV3", ["90713", "90712"], "3"),
            new("rot1", "Rot1", ["90681"], "1"),
            new("rot2", "Rot2", ["90681"], "2"),
            new("pent1", "Pent1", ["90722"], "1"),
            new("pent2", "Pent2", ["90722"], "2"),
            new("pent3", "Pent3", ["90722"], "3"),
            new("neum1", "Neum1", ["90670"], "1"),
            new("neum2", "Neum2", ["90670"], "2"),
            new("neum3", "Neum3", ["90670"], "3"),
            new("influ1", "Infl1", CodigosInfluenza, "1"),
            new("influ2", "Infl2", CodigosInfluenza, "2"),
        ],
        "1" =>
        [
            new("spr1", "SPR", ["90707"], "1"),
            new("var", "Varic", ["90716"], "DU"),
            new("neum4", "Neum3", ["90670"], "3"),
            new("influ_du", "Infl DU", CodigosInfluenza, "DU"),
            new("ama", "AMA", ["90717"]),
            new("hpa", "HP-A", ["90633", "90633.01"], "DU"),
        ],
        "2" =>
        [
            new("spr2", "SPR2", ["90707"], "2"),
            new("dpt", "DPT", ["90701"], "DA"),
            new("apo", "APO", ["90712"], "DU"),
        ],
        "3" or "4" or "5" =>
        [
            new("ref", "Refuerzos", ["90707", "90701", "90712", .. CodigosInfluenza]),
        ],
        _ => ColumnasVacunasTodos()
    };

    private static Columna[] ColumnasVacunasTodos() =>
    [
        new("bcg", "BCG", ["90585"]),
        new("hvb", "HVB", ["90744"]),
        new("pent", "Pentaval", ["90722"]),
        new("ipv", "IPV", ["90713"]),
        new("rot", "Rotav", ["90681"]),
        new("neum", "Neumoc", ["90670"]),
        new("influ", "Influ", CodigosInfluenza),
        new("spr", "SPR", ["90707"]),
        new("var", "Varic", ["90716"]),
    ];

    public static IReadOnlyList<Columna> ColumnasAnemia(string? tab) => tab switch
    {
        "rn" or "m1" =>
        [
            new("hb_6", "Hb 6M", ["85018", "85018.01"]),
            new("hb_9", "Hb 9M", ["85018", "85018.01"]),
            new("hb_12", "Hb 12M", ["85018", "85018.01"]),
            new("d509", "Anemia", CodigosAnemiaDx),
            new("lev", "LEV", CodigosAnemiaDx, "LEV"),
            new("mod", "MOD", CodigosAnemiaDx, "MOD"),
            new("sev", "SEV", CodigosAnemiaDx, "SEV"),
        ],
        "1" or "2" =>
        [
            new("hb_12", "Hb 12M", ["85018", "85018.01"]),
            new("hb_15", "Hb 15M", ["85018", "85018.01"]),
            new("hb_18", "Hb 18M", ["85018", "85018.01"]),
            new("hb_21", "Hb 21M", ["85018", "85018.01"]),
            new("hb_24", "Hb 24M", ["85018", "85018.01"]),
            new("d509", "Anemia", CodigosAnemiaDx),
        ],
        "3" or "4" or "5" =>
        [
            new("hb_36", "Hb 36M", ["85018", "85018.01"]),
            new("d509", "Anemia", CodigosAnemiaDx),
        ],
        _ =>
        [
            new("hb_6", "Hb 6M", ["85018", "85018.01"]),
            new("hb_9", "Hb 9M", ["85018", "85018.01"]),
            new("hb_12", "Hb 12M", ["85018", "85018.01"]),
            new("hb_15", "Hb 15M", ["85018", "85018.01"]),
            new("hb_18", "Hb 18M", ["85018", "85018.01"]),
            new("hb_21", "Hb 21M", ["85018", "85018.01"]),
            new("hb_24", "Hb 24M", ["85018", "85018.01"]),
            new("hb_36", "Hb 36M", ["85018", "85018.01"]),
            new("d509", "Anemia", CodigosAnemiaDx),
        ]
    };

    public static IReadOnlyList<Columna> ColumnasSuplementacion(string? tab) => tab switch
    {
        "rn" or "m1" =>
        [
            new("sf1", "SF1/PO1", ["99199.17", "99199.19"], "1"),
            new("sf2", "SF2/PO2", ["99199.17", "99199.19"], "2"),
            new("sf3", "SF3/PO3", ["99199.17", "99199.19"], "3"),
            new("sf4", "SF4/PO4", ["99199.17", "99199.19"], "4"),
            new("sf5", "SF5/PO5", ["99199.17", "99199.19"], "5"),
            new("sf6", "SF6/PO6", ["99199.17", "99199.19"], "6"),
            new("ta", "TA", ["99199.17"], "TA"),
            new("va1", "VA1", ["99199.27"], "VA1"),
            new("va2", "VA2", ["99199.27"], "VA2"),
            new("mn", "MN", ["99199.19"]),
        ],
        "1" =>
        [
            new("ta_1a", "TA 1a", ["99199.17"], "TA"),
            new("sf1_1a", "SF1", ["99199.17"], "1"),
            new("va2", "VA2", ["99199.27"], "VA2"),
        ],
        _ =>
        [
            new("sf1", "SF1", ["99199.17"], "1"),
            new("sf2", "SF2", ["99199.17"], "2"),
            new("sf3", "SF3", ["99199.17"], "3"),
            new("ta", "TA", ["99199.17"], "TA"),
            new("va1", "VA1", ["99199.27"], "VA1"),
            new("va2", "VA2", ["99199.27"], "VA2"),
        ]
    };

    public static bool CoincideColumna(
        Columna col, string codigoItem, string? valorLab, decimal? hemoglobina,
        int? idDosis = null, int? edadMesesAtencion = null)
    {
        var dx = CalidadCodigos.Norm(codigoItem);
        var colEsSuple = col.CodigosCpms.Any(CoquitoSuplementacionCatalog.EsCodigoSuplementacion);

        if (colEsSuple && CoquitoSuplementacionCatalog.EsCodigoSuplementacion(dx))
        {
            if (col.Lab == null) return true;
            if (HisValorLabHelper.CoincideSuplementacion(valorLab, col.Lab, idDosis))
                return true;
            if (string.IsNullOrWhiteSpace(valorLab) && idDosis == null &&
                edadMesesAtencion is >= 4 and <= 11 &&
                col.Lab == CoquitoSuplementacionCatalog.LabEsperadoMesNormal(edadMesesAtencion.Value))
                return true;
            return false;
        }

        if (col.CodigosCpms.Any(c => c.StartsWith("99199.27", StringComparison.OrdinalIgnoreCase)) &&
            CoquitoVitaminaCatalog.EsCodigoVitaminaA(dx))
        {
            if (col.Lab == null) return CoquitoVitaminaCatalog.TieneLabRegistrado(valorLab);
            return CoquitoVitaminaCatalog.CoincideColumna(col.Lab, valorLab, edadMesesAtencion);
        }

        if (!col.CodigosCpms.Any(c => dx.StartsWith(CalidadCodigos.Norm(c), StringComparison.OrdinalIgnoreCase)))
            return false;

        if (col.CodigosCpms.Any(c => CalidadCodigos.DxIn(dx, "85018", "85018.01")))
            return hemoglobina.HasValue && CoincideHbTamizaje(col.Clave, edadMesesAtencion);

        if (col.CodigosCpms.Any(c => CalidadCodigos.DxEq(c, "D509") || CalidadCodigos.DxEq(c, "D649")) && col.Lab != null)
            return HisValorLabHelper.Coincide(valorLab, col.Lab, idDosis);

        if (col.CodigosCpms.Any(c => CalidadCodigos.DxEq(c, "D509") || CalidadCodigos.DxEq(c, "D649")) && col.Lab == null)
            return CalidadCodigos.DxIn(dx, "D509", "D649");

        if (col.Lab == null) return true;
        return HisValorLabHelper.Coincide(valorLab, col.Lab, idDosis);
    }

    /// <summary>COQUITO tamizaje Hb: 6, 9, 12, 15, 18, 21M y 24–36M (±1 mes tolerancia).</summary>
    public static bool CoincideHbTamizaje(string claveColumna, int? edadMesesAtencion)
    {
        if (edadMesesAtencion == null) return false;
        var m = edadMesesAtencion.Value;
        return claveColumna switch
        {
            "hb_6" => m is >= 5 and <= 7,
            "hb_9" => m is >= 8 and <= 10,
            "hb_12" => m is >= 11 and <= 13,
            "hb_15" => m is >= 14 and <= 16,
            "hb_18" => m is >= 17 and <= 19,
            "hb_21" => m is >= 20 and <= 22,
            "hb_24" => m is >= 23 and <= 25,
            "hb_36" => m is >= 24 and <= 36,
            _ => true
        };
    }
}
