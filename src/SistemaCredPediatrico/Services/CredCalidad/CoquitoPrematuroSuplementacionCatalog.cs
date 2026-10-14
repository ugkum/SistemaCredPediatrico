namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Visita mensual suplementación preventiva RN prematuro / bajo peso (NTS 213-2024).</summary>
public sealed record PrematuroSupVisitaDef(
    int EdadMeses,
    string Categoria,
    string PrefijoObs,
    CredPaqueteItem[] Paquete,
    CredPaqueteAlternativa[]? Alternativas = null);

/// <summary>
/// Paquetes suplementación prematuro/bajo peso — meses 1–12.
/// P0712 o P073 (1M tipo D · 2–12M tipo R). Ítems pueden ir en la misma Id_Cita o en atenciones distintas del mismo mes de edad.
/// </summary>
public static class CoquitoPrematuroSuplementacionCatalog
{
    public const string CodigoPrematuro = "P073";
    public const string CodigoBajoPeso = "P0712";
    public const string CodigoBajoPesoAlt = "P07.3";
    public const string SuplementacionHierro = "99199.17";
    public const string CodigoConsejeriaLm = "99401.03";
    public const string CodigoConsejeriaAlimentacion = "99403.01";
    public const string VitaminaA = "99199.27";
    public const string HemoglobinaLab = "85018";
    public const string HemoglobinaHemoglobinometro = "85018.01";

    public static readonly string[] CodigosCondicion =
    [
        CodigoPrematuro, CodigoBajoPeso, CodigoBajoPesoAlt
    ];

    public static readonly CredPaqueteAlternativa[] AlternativaHemoglobina =
    [
        new([HemoglobinaLab, HemoglobinaHemoglobinometro], CredLabTipo.SinLab)
    ];

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoPrematuro] = "RN prematuro",
        [CodigoBajoPeso] = "RN bajo peso al nacer",
        [CodigoBajoPesoAlt] = "RN bajo peso al nacer",
        [SuplementacionHierro] = "Polimaltosado o hierro en gotas",
        [CodigoConsejeriaLm] = "Consejería en lactancia materna exclusiva hasta los 6 meses",
        [CodigoConsejeriaAlimentacion] = "Consejería en alimentación saludable",
        [VitaminaA] = "Suplementación vitamina A",
        [HemoglobinaLab] = "Dosaje de hemoglobina (laboratorio)",
        [HemoglobinaHemoglobinometro] = "Dosaje de hemoglobina (hemoglobinómetro)"
    };

    public static readonly PrematuroSupVisitaDef Visita1Mes = Crear(1,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina);

    public static readonly PrematuroSupVisitaDef Visita2Mes = Crear(2,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita3Mes = Crear(3,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita4Mes = Crear(4,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "4"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina);

    public static readonly PrematuroSupVisitaDef Visita5Mes = Crear(5,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita6Mes = Crear(6,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina);

    public static readonly PrematuroSupVisitaDef Visita7Mes = Crear(7,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita8Mes = Crear(8,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita9Mes = Crear(9,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "4"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina);

    public static readonly PrematuroSupVisitaDef Visita10Mes = Crear(10,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita11Mes = Crear(11,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "6"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly PrematuroSupVisitaDef Visita12Mes = Crear(12,
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina);

    public static readonly PrematuroSupVisitaDef[] Visitas =
    [
        Visita1Mes, Visita2Mes, Visita3Mes, Visita4Mes, Visita5Mes, Visita6Mes,
        Visita7Mes, Visita8Mes, Visita9Mes, Visita10Mes, Visita11Mes, Visita12Mes
    ];

    private static PrematuroSupVisitaDef Crear(
        int mes, CredPaqueteItem[] paquete, CredPaqueteAlternativa[]? alternativas = null) =>
        new(mes, $"PrematuroSupMes{mes}", $"PRE-SUP-M{mes}", paquete, alternativas);

    public static string EdadLabel(PrematuroSupVisitaDef v) =>
        v.EdadMeses == 12 ? "12 meses (cierre suplementación prematuro)" : $"{v.EdadMeses} mes(es)";

    public static bool EsCodigoCondicion(string? dx) =>
        CodigosCondicion.Any(c => CalidadCodigos.DxEq(dx, c));

    public static bool EsEdadVisita(CalidadFila f, PrematuroSupVisitaDef v) =>
        f.TipoEdad == "M" && f.EdadReg == v.EdadMeses;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool TipoCondicionEsperado(int mes, string? tdx) =>
        mes == 1 ? CalidadCodigos.EsSoloDefinitivo(tdx) : CalidadCodigos.EsRepetitivo(tdx);

    public static string TextoTipoCondicionEsperado(int mes) =>
        mes == 1 ? "tipo D (definitivo)" : "tipo R (repetitivo)";

    public static bool PertenecePaquete(CalidadFila f, PrematuroSupVisitaDef v)
    {
        if (EsCodigoCondicion(f.Dx))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.Paquete))
            return true;

        return v.Alternativas?.Any(alt => alt.Codigos.Any(c => CalidadCodigos.DxEq(f.Dx, c))) == true;
    }

    public static bool TieneActividadMes(CalidadFila f, PrematuroSupVisitaDef v) =>
        EsEdadVisita(f, v) && PertenecePaquete(f, v);

    public static bool EsCodigoSinLabObligatorio(string? dx) =>
        CalidadCodigos.DxIn(dx,
            CodigoPrematuro, CodigoBajoPeso, CodigoBajoPesoAlt,
            CodigoConsejeriaLm, CodigoConsejeriaAlimentacion,
            HemoglobinaLab, HemoglobinaHemoglobinometro);

    public static IEnumerable<CredPaqueteItem> ItemsParaCodigo(string? dx, PrematuroSupVisitaDef v)
    {
        foreach (var item in v.Paquete)
        {
            if (CalidadCodigos.DxEq(dx, item.Codigo))
                yield return item;
        }
    }

    public static bool LabCoincideItem(string? lab, CredPaqueteItem item)
    {
        if (item.LabTipo == CredLabTipo.SinLab)
            return string.IsNullOrWhiteSpace(lab);

        return string.Equals(lab?.Trim(), item.LabValor?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static bool LabValidoEnVisita(CalidadFila f, PrematuroSupVisitaDef v)
    {
        var items = ItemsParaCodigo(f.Dx, v).ToList();
        if (items.Count == 0)
            return true;

        return items.Any(item => LabCoincideItem(f.Lab, item));
    }

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoPaqueteEsperado(PrematuroSupVisitaDef v) =>
        $"PREMATURO {EdadLabel(v)}: (P0712 o P073 {TextoTipoCondicionEsperado(v.EdadMeses)}) + " +
        string.Join(" + ", v.Paquete.Select(FormatearItem)) +
        (v.Alternativas?.Length > 0
            ? " + (" + string.Join(" o ", v.Alternativas.SelectMany(a => a.Codigos).Distinct()) + " Hb)"
            : "") +
        " — mismo mes de edad (puede ser misma Id_Cita o atenciones separadas), tipo D/R según condición";

    public static string LabelCategoria(string categoria) =>
        categoria switch
        {
            "PrematuroSupMes1" => "Prematuro/BP — suplementación 1 mes",
            "PrematuroSupMes2" => "Prematuro/BP — suplementación 2 meses",
            "PrematuroSupMes3" => "Prematuro/BP — suplementación 3 meses",
            "PrematuroSupMes4" => "Prematuro/BP — suplementación 4 meses",
            "PrematuroSupMes5" => "Prematuro/BP — suplementación 5 meses",
            "PrematuroSupMes6" => "Prematuro/BP — suplementación 6 meses",
            "PrematuroSupMes7" => "Prematuro/BP — suplementación 7 meses",
            "PrematuroSupMes8" => "Prematuro/BP — suplementación 8 meses",
            "PrematuroSupMes9" => "Prematuro/BP — suplementación 9 meses",
            "PrematuroSupMes10" => "Prematuro/BP — suplementación 10 meses",
            "PrematuroSupMes11" => "Prematuro/BP — suplementación 11 meses",
            "PrematuroSupMes12" => "Prematuro/BP — suplementación 12 meses",
            _ => categoria
        };

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);

    private static bool ItemCoincide(string? dx, string? lab, IEnumerable<CredPaqueteItem> items) =>
        items.Any(item => CalidadCodigos.DxEq(dx, item.Codigo) && LabCoincideItem(lab, item));

    private static string FormatearItem(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? $"{item.Codigo} LAB {item.LabValor}"
            : item.Codigo;
}
