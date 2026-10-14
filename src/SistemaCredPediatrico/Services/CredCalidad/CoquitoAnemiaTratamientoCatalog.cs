namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Visita mensual tratamiento de anemia (NTS 213-2024).</summary>
public sealed record AnemiaTratVisitaDef(
    int EdadMeses,
    string Categoria,
    string PrefijoObs,
    CredPaqueteItem[] Paquete,
    CredPaqueteAlternativa[]? Alternativas = null,
    bool RequiereDxAnemia = true,
    bool AnemiaDxDefinitivo = false,
    string[]? LabsAnemia = null);

/// <summary>
/// Tratamiento terapéutico por anemia — meses 6–18.
/// Ítems pueden ir en la misma Id_Cita del control o en atenciones separadas del mismo mes de edad.
/// </summary>
public static class CoquitoAnemiaTratamientoCatalog
{
    public const string CodigoAnemiaMedico = "D509";
    public const string CodigoAnemiaSinMedico = "D649";
    public const string TratamientoHierro = "99199.17";
    public const string VitaminaA = "99199.27";
    public const string CodigoConsejeriaAlimentacion = "99403.01";
    public const string HemoglobinaLab = "85018";
    public const string HemoglobinaHemoglobinometro = "85018.01";

    public static readonly string[] CodigosAnemia = [CodigoAnemiaMedico, CodigoAnemiaSinMedico];
    public static readonly string[] LabsSeveridad = ["LEV", "MOD", "SEV"];
    public static readonly string[] LabsSeveridadResolucion = ["PR"];

    public static readonly CredPaqueteAlternativa[] AlternativaHemoglobina =
    [
        new([HemoglobinaLab, HemoglobinaHemoglobinometro], CredLabTipo.SinLab)
    ];

    public static readonly CredPaqueteAlternativa[] AlternativaDxAnemia =
    [
        new(CodigosAnemia, CredLabTipo.SinLab)
    ];

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoAnemiaMedico] = "Anemia por deficiencia de hierro (médico)",
        [CodigoAnemiaSinMedico] = "Anemia de tipo no especificado (IPRESS sin médico)",
        [TratamientoHierro] = "Administración de tratamiento / suplementación hierro",
        [VitaminaA] = "Suplementación vitamina A",
        [CodigoConsejeriaAlimentacion] = "Consejería en alimentación saludable",
        [HemoglobinaLab] = "Dosaje de hemoglobina (laboratorio)",
        [HemoglobinaHemoglobinometro] = "Dosaje de hemoglobina (hemoglobinómetro)"
    };

    public static readonly AnemiaTratVisitaDef Visita6Meses = CrearTratamiento(6, true,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita7Meses = CrearTratamiento(7, false,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita8Meses = CrearTratamiento(8, false,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita9Meses = CrearTratamiento(9, false,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "4"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita10Meses = CrearTratamiento(10, false,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        alternativasHb: null, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita11Meses = CrearTratamiento(11, false,
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "6"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        alternativasHb: null, LabsSeveridad);

    public static readonly AnemiaTratVisitaDef Visita12Meses = new(
        12, "AnemiaTratMes12", "ANEM-T12",
        [
            new(TratamientoHierro, CredLabTipo.LabExacto, "TA"),
            new(TratamientoHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina,
        RequiereDxAnemia: true,
        AnemiaDxDefinitivo: false,
        LabsAnemia: LabsSeveridadResolucion);

    public static readonly AnemiaTratVisitaDef Visita13Meses = CrearPost(13,
        [new(TratamientoHierro, CredLabTipo.LabExacto, "2"), new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)]);

    public static readonly AnemiaTratVisitaDef Visita14Meses = CrearPost(14,
        [new(TratamientoHierro, CredLabTipo.LabExacto, "3"), new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)]);

    public static readonly AnemiaTratVisitaDef Visita15Meses = CrearPost(15,
        [new(TratamientoHierro, CredLabTipo.LabExacto, "4"), new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)],
        AlternativaHemoglobina);

    public static readonly AnemiaTratVisitaDef Visita16Meses = CrearPost(16,
        [new(TratamientoHierro, CredLabTipo.LabExacto, "5"), new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)]);

    public static readonly AnemiaTratVisitaDef Visita17Meses = CrearPost(17,
        [new(TratamientoHierro, CredLabTipo.LabExacto, "6"), new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)]);

    public static readonly AnemiaTratVisitaDef Visita18Meses = new(
        18, "AnemiaTratMes18", "ANEM-T18",
        [
            new(VitaminaA, CredLabTipo.LabExacto, "VA2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        AlternativaHemoglobina,
        RequiereDxAnemia: false);

    public static readonly AnemiaTratVisitaDef[] Visitas =
    [
        Visita6Meses, Visita7Meses, Visita8Meses, Visita9Meses, Visita10Meses, Visita11Meses,
        Visita12Meses, Visita13Meses, Visita14Meses, Visita15Meses, Visita16Meses, Visita17Meses,
        Visita18Meses
    ];

    private static AnemiaTratVisitaDef CrearTratamiento(
        int mes, bool dxDefinitivo, CredPaqueteItem[] paquete,
        CredPaqueteAlternativa[]? alternativasHb, string[] labsAnemia) =>
        new(mes, $"AnemiaTratMes{mes}", $"ANEM-T{mes}", paquete, alternativasHb,
            RequiereDxAnemia: true, AnemiaDxDefinitivo: dxDefinitivo, LabsAnemia: labsAnemia);

    private static AnemiaTratVisitaDef CrearPost(
        int mes, CredPaqueteItem[] paquete, CredPaqueteAlternativa[]? alternativasHb = null) =>
        new(mes, $"AnemiaTratMes{mes}", $"ANEM-T{mes}", paquete, alternativasHb,
            RequiereDxAnemia: false);

    public static string EdadLabel(AnemiaTratVisitaDef v) => v.EdadMeses switch
    {
        6 => "6 meses (inicio tratamiento anemia)",
        12 => "12 meses (cierre tratamiento + reinicio preventivo)",
        18 => "18 meses (control 6.º mes post-tratamiento)",
        _ => $"{v.EdadMeses} mes(es)"
    };

    public static bool EsCodigoAnemia(string? dx) =>
        CodigosAnemia.Any(c => CalidadCodigos.DxEq(dx, c));

    public static bool EsEdadVisita(CalidadFila f, AnemiaTratVisitaDef v) =>
        CoquitoEdadDiagnostico.EdadMeses(f) == v.EdadMeses;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool EsPacienteEnTratamiento(CalidadFila f) =>
        EsCodigoAnemia(f.Dx) && LabAnemiaValido(f.Lab, LabsSeveridad) ||
        EsCodigoAnemia(f.Dx) && LabAnemiaValido(f.Lab, LabsSeveridadResolucion);

    public static bool PertenecePaquete(CalidadFila f, AnemiaTratVisitaDef v)
    {
        if (EsCodigoAnemia(f.Dx))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.Paquete))
            return true;

        return v.Alternativas?.Any(alt => alt.Codigos.Any(c => CalidadCodigos.DxEq(f.Dx, c))) == true;
    }

    public static bool TieneActividadMes(CalidadFila f, AnemiaTratVisitaDef v) =>
        EsEdadVisita(f, v) && PertenecePaquete(f, v);

    public static bool EsCodigoSinLabObligatorio(string? dx) =>
        CalidadCodigos.DxIn(dx,
            CodigoAnemiaMedico, CodigoAnemiaSinMedico,
            CodigoConsejeriaAlimentacion, HemoglobinaLab, HemoglobinaHemoglobinometro);

    public static IEnumerable<CredPaqueteItem> ItemsParaCodigo(string? dx, AnemiaTratVisitaDef v)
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

    public static bool LabValidoEnVisita(CalidadFila f, AnemiaTratVisitaDef v)
    {
        if (EsCodigoAnemia(f.Dx))
            return LabAnemiaValido(f.Lab, v.LabsAnemia ?? LabsSeveridad);

        var items = ItemsParaCodigo(f.Dx, v).ToList();
        if (items.Count == 0)
            return true;

        return items.Any(item => LabCoincideItem(f.Lab, item));
    }

    public static bool TipoAnemiaEsperado(AnemiaTratVisitaDef v, string? tdx) =>
        v.AnemiaDxDefinitivo ? CalidadCodigos.EsSoloDefinitivo(tdx) : CalidadCodigos.EsRepetitivo(tdx);

    public static bool LabAnemiaValido(string? lab, IEnumerable<string> labsPermitidos) =>
        labsPermitidos.Any(l => string.Equals(lab?.Trim(), l, StringComparison.OrdinalIgnoreCase));

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoPaqueteEsperado(AnemiaTratVisitaDef v)
    {
        var dxTxt = v.RequiereDxAnemia
            ? $"(D509 o D649 LAB {string.Join("/", v.LabsAnemia ?? LabsSeveridad)} — tipo {(v.AnemiaDxDefinitivo ? "D" : "R")}) + "
            : "";

        var hbTxt = v.Alternativas?.Length > 0
            ? " + (" + string.Join(" o ", v.Alternativas.SelectMany(a => a.Codigos).Distinct()) + " Hb)"
            : "";

        return $"ANEMIA {EdadLabel(v)}: {dxTxt}" +
               string.Join(" + ", v.Paquete.Select(FormatearItem)) + hbTxt +
               " — mismo mes de edad (control o atención separada)";
    }

    public static string LabelCategoria(string categoria) =>
        categoria switch
        {
            "AnemiaTratMes6" => "Anemia — 6 meses (inicio tratamiento)",
            "AnemiaTratMes7" => "Anemia — 7 meses (tratamiento mes 1)",
            "AnemiaTratMes8" => "Anemia — 8 meses (tratamiento mes 2)",
            "AnemiaTratMes9" => "Anemia — 9 meses (tratamiento mes 3)",
            "AnemiaTratMes10" => "Anemia — 10 meses (tratamiento mes 4)",
            "AnemiaTratMes11" => "Anemia — 11 meses (tratamiento mes 5)",
            "AnemiaTratMes12" => "Anemia — 12 meses (cierre TA + reinicio)",
            "AnemiaTratMes13" => "Anemia — 13 meses (suplementación post-tratamiento)",
            "AnemiaTratMes14" => "Anemia — 14 meses (suplementación post-tratamiento)",
            "AnemiaTratMes15" => "Anemia — 15 meses (suplementación + control Hb)",
            "AnemiaTratMes16" => "Anemia — 16 meses (suplementación post-tratamiento)",
            "AnemiaTratMes17" => "Anemia — 17 meses (suplementación post-tratamiento)",
            "AnemiaTratMes18" => "Anemia — 18 meses (control final VA2 + Hb)",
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
