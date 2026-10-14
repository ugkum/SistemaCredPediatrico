namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

/// <summary>Visita CRED 1–4 años (NTS 238-2025).</summary>
public sealed record Cred1A4VisitaDef(
    int EdadMeses,
    string LabControl,
    string Categoria,
    string PrefijoObs,
    string CodigoCred,
    CredPaqueteItem[] PaqueteBase,
    CredPaqueteItem[] PaqueteLicenciada,
    bool RequiereControlPersonal = true,
    CredPaqueteAlternativa[]? Alternativas = null,
    CredPaqueteAlternativa[]? AlternativasExcluyentes = null);

/// <summary>
/// Paquetes HIS CRED 1–4 años. Z001 sin LAB · 99211 LAB = nº control · 99382 LAB = nº control.
/// </summary>
public static class CoquitoCred1A4AnosCatalog
{
    public const string CodigoControlEnfermera = "Z001";
    public const string CodigoControlTecnico = "99211";
    public const string CodigoCred1A4 = "99382";
    public const string CodigoTamizajeViolencia = "96150.01";
    public const string CodigoConsejeriaSm = "99402.09";
    public const string CodigoExamenVision = "Z010";
    public const string CodigoConsejeriaAlimentacion = "99403.01";
    public const string CodigoPlanIntegral = "99801";
    public const string CodigoTamizajeDesarrollo = "99411.01";
    public const string SuplementacionHierro = "99199.17";
    public const string VitaminaA = "99199.27";
    public const string HemoglobinaLab = "85018";
    public const string HemoglobinaHemoglobinometro = "85018.01";
    public const string ParasitologicoHeces = "87177.01";
    public const string TestGraham = "87178";
    public const string VacunaNeumococica = "90670";
    public const string VacunaVaricela = "90716";
    public const string VacunaSpr = "90707";
    public const string VacunaInfluenza = "90657";
    public const string VacunaAntiamarilica = "90717";
    public const string VacunaHepatitisA = "90633.01";
    public const string VacunaDpt = "90701";
    public const string VacunaApo = "90712";
    public const string ProfilaxisAntiparasitaria = "99199.28";
    public const string SesionEstimulacionTemprana = "99411.02";

    public static readonly CredPaqueteAlternativa[] AlternativaHemoglobina =
    [
        new([HemoglobinaLab, HemoglobinaHemoglobinometro], CredLabTipo.SinLab)
    ];

    public static readonly CredPaqueteAlternativa[] AlternativaParasitologia =
    [
        new([ParasitologicoHeces, TestGraham], CredLabTipo.SinLab)
    ];

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoControlEnfermera] = "Control de salud de rutina del niño (enfermera licenciada)",
        [CodigoControlTecnico] = "Consulta ambulatoria — paciente continuador (técnico enfermería)",
        [CodigoCred1A4] = "Atención integral de salud del niño — de 1 a 4 años",
        [CodigoTamizajeViolencia] = "Tamizaje de salud mental en violencia",
        [CodigoConsejeriaSm] = "Consejería en salud mental",
        [CodigoExamenVision] = "Examen de los ojos y de la visión",
        [CodigoConsejeriaAlimentacion] = "Consejería en alimentación saludable",
        [CodigoPlanIntegral] = "Plan de atención integral",
        [CodigoTamizajeDesarrollo] = "Tamizaje / vigilancia del desarrollo — Huanca Test",
        [SuplementacionHierro] = "Polimaltosado o hierro en gotas",
        [VitaminaA] = "Suplementación vitamina A 200.000 UI",
        [HemoglobinaLab] = "Dosaje de hemoglobina (laboratorio)",
        [HemoglobinaHemoglobinometro] = "Dosaje de hemoglobina (hemoglobinómetro)",
        [ParasitologicoHeces] = "Estudio parasitológico de heces por 3",
        [TestGraham] = "Test de Graham",
        [VacunaNeumococica] = "Vacuna antineumocócica",
        [VacunaVaricela] = "Vacuna anti varicela",
        [VacunaSpr] = "Vacuna SPR",
        [VacunaInfluenza] = "Vacuna influenza",
        [VacunaAntiamarilica] = "Vacuna antiamarílica",
        [VacunaHepatitisA] = "Vacuna virus de hepatitis A",
        [VacunaDpt] = "Vacuna DPT (1.er refuerzo)",
        [VacunaApo] = "Vacuna APO (1.er refuerzo)",
        [ProfilaxisAntiparasitaria] = "Profilaxis antiparasitaria",
        [SesionEstimulacionTemprana] = "Sesión estimulación temprana"
    };

    public static readonly Cred1A4VisitaDef Visita12Meses = CrearControl(
        12, "1", "Cred1A4Mes12", "CRED-1A12",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1"),
            new(VacunaNeumococica, CredLabTipo.LabExacto, "3"),
            new(VacunaVaricela, CredLabTipo.SinLab),
            new(VacunaSpr, CredLabTipo.LabExacto, "1"),
            new(VacunaInfluenza, CredLabTipo.LabExacto, "1")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)],
        AlternativaHemoglobina,
        AlternativaParasitologia);

    public static readonly Cred1A4VisitaDef Visita15Meses = CrearControl(
        15, "2", "Cred1A4Mes15", "CRED-1A15",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "2"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(VacunaAntiamarilica, CredLabTipo.SinLab),
            new(VacunaHepatitisA, CredLabTipo.SinLab)
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)],
        AlternativaHemoglobina);

    public static readonly Cred1A4VisitaDef Visita16Meses = CrearSuplementacion(
        16, "Cred1A4Mes16", "CRED-1A16",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita17Meses = CrearSuplementacion(
        17, "Cred1A4Mes17", "CRED-1A17",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita18Meses = CrearControl(
        18, "3", "Cred1A4Mes18", "CRED-1A18",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "3"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "4"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(VacunaSpr, CredLabTipo.LabExacto, "2"),
            new(VacunaDpt, CredLabTipo.LabExacto, "1 REF"),
            new(VacunaApo, CredLabTipo.LabExacto, "1 REF")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "1")],
        AlternativaHemoglobina);

    public static readonly Cred1A4VisitaDef Visita19Meses = CrearSuplementacion(
        19, "Cred1A4Mes19", "CRED-1A19",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita20Meses = CrearSuplementacion(
        20, "Cred1A4Mes20", "CRED-1A20",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "6"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita21Meses = CrearControl(
        21, "4", "Cred1A4Mes21", "CRED-1A21",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "4"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)],
        AlternativaHemoglobina);

    public static readonly Cred1A4VisitaDef Visita24Meses = CrearControl(
        24, "1", "Cred1A4Mes24", "CRED-2A24",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "1"),
            new(SesionEstimulacionTemprana, CredLabTipo.LabExacto, "1"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1"),
            new(VacunaInfluenza, CredLabTipo.SinLab)
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)],
        AlternativaHemoglobina,
        AlternativaParasitologia);

    public static readonly Cred1A4VisitaDef Visita25Meses = CrearSuplementacion(
        25, "Cred1A4Mes25", "CRED-2A25",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita26Meses = CrearSuplementacion(
        26, "Cred1A4Mes26", "CRED-2A26",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita27Meses = CrearSuplementacion(
        27, "Cred1A4Mes27", "CRED-2A27",
        [
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "4"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita28Meses = CrearSuplementacion(
        28, "Cred1A4Mes28", "CRED-2A28",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita29Meses = CrearSuplementacion(
        29, "Cred1A4Mes29", "CRED-2A29",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "6"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita30Meses = CrearControl(
        30, "2", "Cred1A4Mes30", "CRED-2A30",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "2"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "2"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA2"),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "1")],
        AlternativaHemoglobina);

    public static readonly Cred1A4VisitaDef Visita36Meses = CrearControl(
        36, "1", "Cred1A4Mes36", "CRED-3A36",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "1"),
            new(SesionEstimulacionTemprana, CredLabTipo.LabExacto, "1"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1"),
            new(VacunaInfluenza, CredLabTipo.SinLab)
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)],
        AlternativaHemoglobina,
        AlternativaParasitologia);

    public static readonly Cred1A4VisitaDef Visita37Meses = CrearSuplementacion(
        37, "Cred1A4Mes37", "CRED-3A37",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita38Meses = CrearSuplementacion(
        38, "Cred1A4Mes38", "CRED-3A38",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita39Meses = new(
        39, "0", "Cred1A4Mes39", "CRED-3A39", CodigoCred1A4,
        [
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        [],
        RequiereControlPersonal: false,
        AlternativaHemoglobina);

    public static readonly Cred1A4VisitaDef Visita42Meses = CrearControl(
        42, "2", "Cred1A4Mes42", "CRED-3A42",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "2"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "2"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "1")]);

    public static readonly Cred1A4VisitaDef Visita48Meses = CrearControl(
        48, "1", "Cred1A4Mes48", "CRED-4A48",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1"),
            new(VacunaDpt, CredLabTipo.LabExacto, "2 REF"),
            new(VacunaApo, CredLabTipo.LabExacto, "2 REF"),
            new(VacunaInfluenza, CredLabTipo.SinLab)
        ],
        [],
        alternativasExcluyentes: AlternativaParasitologia);

    public static readonly Cred1A4VisitaDef Visita54Meses = CrearControl(
        54, "2", "Cred1A4Mes54", "CRED-4A54",
        [
            new(CodigoCred1A4, CredLabTipo.LabExacto, "2"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "2"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ],
        []);

    public static readonly Cred1A4VisitaDef[] Visitas =
    [
        Visita12Meses, Visita15Meses, Visita16Meses, Visita17Meses,
        Visita18Meses, Visita19Meses, Visita20Meses, Visita21Meses,
        Visita24Meses, Visita25Meses, Visita26Meses, Visita27Meses,
        Visita28Meses, Visita29Meses, Visita30Meses,
        Visita36Meses, Visita37Meses, Visita38Meses, Visita39Meses, Visita42Meses,
        Visita48Meses, Visita54Meses
    ];

    private static Cred1A4VisitaDef CrearControl(
        int mes, string labControl, string categoria, string prefijo,
        CredPaqueteItem[] paqueteBase, CredPaqueteItem[] licenciada,
        CredPaqueteAlternativa[]? alternativas = null,
        CredPaqueteAlternativa[]? alternativasExcluyentes = null) =>
        new(mes, labControl, categoria, prefijo, CodigoCred1A4, paqueteBase, licenciada,
            RequiereControlPersonal: true, alternativas, alternativasExcluyentes);

    private static Cred1A4VisitaDef CrearSuplementacion(
        int mes, string categoria, string prefijo, CredPaqueteItem[] paqueteBase) =>
        new(mes, CoquitoControlLabCatalog.LabEsperado(mes)?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "0",
            categoria, prefijo, CodigoCred1A4, paqueteBase, [],
            RequiereControlPersonal: false);

    public static string EdadLabel(Cred1A4VisitaDef v) => v.EdadMeses switch
    {
        12 => "12 meses (1 año)",
        15 => "15 meses (1 año 3 meses)",
        16 => "16 meses (1 año 4 meses)",
        17 => "17 meses (1 año 5 meses)",
        18 => "18 meses (1 año 6 meses)",
        19 => "19 meses (1 año 7 meses)",
        20 => "20 meses (1 año 8 meses)",
        21 => "21 meses (1 año 9 meses)",
        24 => "24 meses (2 años)",
        25 => "25 meses (2 años 1 mes)",
        26 => "26 meses (2 años 2 meses)",
        27 => "27 meses (2 años 3 meses)",
        28 => "28 meses (2 años 4 meses)",
        29 => "29 meses (2 años 5 meses)",
        30 => "30 meses (2 años 6 meses)",
        36 => "36 meses (3 años)",
        37 => "37 meses (3 años 1 mes)",
        38 => "38 meses (3 años 2 meses)",
        39 => "39 meses (3 años 3 meses)",
        42 => "42 meses (3 años 6 meses)",
        48 => "48 meses (4 años)",
        54 => "54 meses (4 años 6 meses)",
        _ => $"{v.EdadMeses} meses"
    };

    public static bool EsEdadVisita(CalidadFila f, Cred1A4VisitaDef v)
    {
        var meses = CoquitoEdadDiagnostico.EdadMeses(f);
        if (v.RequiereControlPersonal)
            return CoquitoVentanaEdad.CoincideControlCred(
                meses, v.CodigoCred, v.LabControl, v.EdadMeses);

        return meses == v.EdadMeses;
    }

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool EsCitaLicenciada(CalidadDataset ds, long idCita) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera);

    public static bool EsCitaTecnico(CalidadDataset ds, long idCita) =>
        ds.FilasCita(idCita).Any(f => CalidadCodigos.DxEq(f.Dx, CodigoControlTecnico));

    public static IEnumerable<CredPaqueteItem> ItemsPaquete(CalidadDataset ds, long idCita, Cred1A4VisitaDef v)
    {
        foreach (var item in v.PaqueteBase)
        {
            if (CoquitoVacunaCatalog.EsCodigoVacuna(item.Codigo)) continue;
            yield return item;
        }

        if (EsCitaLicenciada(ds, idCita))
        {
            foreach (var item in v.PaqueteLicenciada)
            {
                if (CoquitoVacunaCatalog.EsCodigoVacuna(item.Codigo)) continue;
                yield return item;
            }
        }
    }

    public static bool PertenecePaquete(CalidadFila f, Cred1A4VisitaDef v)
    {
        if (CoquitoVacunaCatalog.EsCodigoVacuna(f.Dx))
            return false;
        if (v.RequiereControlPersonal &&
            CalidadCodigos.DxIn(f.Dx, CodigoControlEnfermera, CodigoControlTecnico, v.CodigoCred))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.PaqueteBase))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.PaqueteLicenciada))
            return true;

        if (v.Alternativas?.Any(alt => alt.Codigos.Any(c => CalidadCodigos.DxEq(f.Dx, c))) == true)
            return true;

        return v.AlternativasExcluyentes?.Any(alt => alt.Codigos.Any(c => CalidadCodigos.DxEq(f.Dx, c))) == true;
    }

    public static bool EsCodigoSinLabObligatorio(string? dx) =>
        CalidadCodigos.DxIn(dx,
            CodigoControlEnfermera, CodigoConsejeriaSm, CodigoConsejeriaAlimentacion,
            HemoglobinaLab, HemoglobinaHemoglobinometro, VacunaVaricela,
            VacunaAntiamarilica, VacunaHepatitisA,
            ParasitologicoHeces, TestGraham);

    public static IEnumerable<CredPaqueteItem> ItemsParaCodigo(string? dx, Cred1A4VisitaDef v)
    {
        foreach (var item in v.PaqueteBase.Concat(v.PaqueteLicenciada))
        {
            if (CalidadCodigos.DxEq(dx, item.Codigo))
                yield return item;
        }
    }

    public static bool EsCitaVisita(CalidadDataset ds, long idCita, Cred1A4VisitaDef v) =>
        ds.FilasCita(idCita).Any(f => EsEdadVisita(f, v) && PertenecePaquete(f, v));

    public static bool CitaTieneItem(CalidadDataset ds, long idCita, CredPaqueteItem item)
    {
        if (item.LabTipo == CredLabTipo.SinLab)
            return ds.CitaTiene(idCita, item.Codigo);

        if (ds.CitaTiene(idCita, item.Codigo, item.LabValor))
            return true;

        return LabEsRefuerzo(item.LabValor) &&
               ds.CitaTiene(idCita, item.Codigo, LabNumeroRefuerzo(item.LabValor));
    }

    public static bool CitaTieneAlternativa(CalidadDataset ds, long idCita, CredPaqueteAlternativa alt)
    {
        foreach (var codigo in alt.Codigos)
        {
            if (alt.LabTipo == CredLabTipo.LabExacto)
            {
                if (ds.CitaTiene(idCita, codigo, alt.LabValor))
                    return true;
            }
            else if (ds.CitaTiene(idCita, codigo))
            {
                return true;
            }
        }

        return false;
    }

    public static bool CitaTieneTodosAlternativa(CalidadDataset ds, long idCita, CredPaqueteAlternativa alt) =>
        alt.Codigos.All(c => ds.CitaTiene(idCita, c));

    public static bool CitaTieneControlPersonal(CalidadDataset ds, long idCita, Cred1A4VisitaDef v) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera) ||
        ds.CitaTiene(idCita, CodigoControlTecnico, v.LabControl);

    public static bool LabCoincide(string? lab, string? esperado) =>
        string.Equals(lab?.Trim(), esperado?.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool LabCoincideItem(string? lab, CredPaqueteItem item)
    {
        if (item.LabTipo == CredLabTipo.SinLab)
            return string.IsNullOrWhiteSpace(lab);

        if (LabCoincide(lab, item.LabValor))
            return true;

        return LabEsRefuerzo(item.LabValor) && LabCoincide(lab, LabNumeroRefuerzo(item.LabValor));
    }

    public static bool LabValidoEnVisita(CalidadFila f, Cred1A4VisitaDef v)
    {
        var items = ItemsParaCodigo(f.Dx, v).ToList();
        if (items.Count == 0)
            return true;

        return items.Any(item => LabCoincideItem(f.Lab, item));
    }

    public static bool DebeValidarEdad(CalidadDataset ds, CalidadFila f, Cred1A4VisitaDef v)
    {
        if (!PertenecePaquete(f, v))
            return false;

        if (EsEdadVisita(f, v))
            return false;

        if (EsComboValidoEnEdadPaciente(f))
            return false;

        if (CalidadCodigos.DxEq(f.Dx, CodigoControlEnfermera))
            return false;

        return ComboSoloEnVisita(f.Dx, f.Lab, v);
    }

    /// <summary>DX/LAB coherente con el paquete COQUITO de la edad real del niño.</summary>
    public static bool EsComboValidoEnEdadPaciente(CalidadFila f) =>
        Visitas.Any(v => EsEdadVisita(f, v) && ComboValidoEnVisita(f, v));

    public static bool CodigoValidoEnEdad(CalidadFila f, string? dx)
    {
        if (string.IsNullOrWhiteSpace(dx)) return false;
        return Visitas.Any(v =>
            EsEdadVisita(f, v) &&
            (ItemsParaCodigo(dx, v).Any() ||
             v.PaqueteBase.Concat(v.PaqueteLicenciada).Any(i => CalidadCodigos.DxEq(i.Codigo, dx)) ||
             v.Alternativas?.Any(a => a.Codigos.Any(c => CalidadCodigos.DxEq(dx, c))) == true));
    }

    private static bool ComboValidoEnVisita(CalidadFila f, Cred1A4VisitaDef v)
    {
        if (!PertenecePaquete(f, v))
            return false;

        if (EsCodigoSinLabObligatorio(f.Dx))
            return string.IsNullOrWhiteSpace(f.Lab);

        if (CalidadCodigos.DxEq(f.Dx, v.CodigoCred))
            return LabCoincide(f.Lab, v.LabControl);

        if (ItemsParaCodigo(f.Dx, v).Any())
            return LabValidoEnVisita(f, v);

        return true;
    }

    public static bool ComboSoloEnVisita(string? dx, string? lab, Cred1A4VisitaDef v)
    {
        var items = v.PaqueteBase.Concat(v.PaqueteLicenciada).ToList();
        if (!ItemCoincide(dx, lab, items))
            return false;

        return !Visitas
            .Where(x => x.EdadMeses != v.EdadMeses)
            .Any(x => ItemCoincide(dx, lab, x.PaqueteBase.Concat(x.PaqueteLicenciada)));
    }

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoPaqueteEsperado(Cred1A4VisitaDef v, bool licenciada)
    {
        var baseItems = v.PaqueteBase.Where(i => !CoquitoVacunaCatalog.EsCodigoVacuna(i.Codigo)).ToArray();

        if (!v.RequiereControlPersonal)
        {
            return $"CRED {EdadLabel(v)} — visita suplementación: " +
                   string.Join(" + ", baseItems.Select(FormatearItem)) +
                   " — mismo Id_Cita, tipo D";
        }

        var baseTxt = string.Join(" + ", baseItems.Select(FormatearItem));
        var licTxt = licenciada && v.PaqueteLicenciada.Length > 0
            ? " + " + string.Join(" + ", v.PaqueteLicenciada.Select(FormatearItem))
            : "";

        var altHb = v.Alternativas?.Length > 0
            ? " + (" + string.Join(" o ", v.Alternativas.SelectMany(a => a.Codigos).Distinct()) + " Hb)"
            : "";

        var altParas = v.AlternativasExcluyentes?.Length > 0
            ? " + (" + string.Join(" o ", v.AlternativasExcluyentes[0].Codigos) + " — solo uno)"
            : "";

        return $"CRED {EdadLabel(v)}: Z001 (sin LAB) o 99211 LAB {v.LabControl} + {baseTxt}{licTxt}{altHb}{altParas} — mismo Id_Cita, tipo D";
    }

    public static string TextoControlTecnicoEsperado(Cred1A4VisitaDef v) =>
        $"99211 LAB {v.LabControl} — mismo nº control que {v.CodigoCred} (técnico enfermería, {EdadLabel(v)})";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);

    public static string LabelCategoria(string categoria) =>
        categoria switch
        {
            "Cred1A4Mes12" => "CRED 1–4 años — 12 meses (1.er control)",
            "Cred1A4Mes15" => "CRED 1–4 años — 15 meses (2.º control)",
            "Cred1A4Mes16" => "CRED 1–4 años — 16 meses (suplementación)",
            "Cred1A4Mes17" => "CRED 1–4 años — 17 meses (suplementación)",
            "Cred1A4Mes18" => "CRED 1–4 años — 18 meses (3.er control)",
            "Cred1A4Mes19" => "CRED 1–4 años — 19 meses (suplementación)",
            "Cred1A4Mes20" => "CRED 1–4 años — 20 meses (suplementación)",
            "Cred1A4Mes21" => "CRED 1–4 años — 21 meses (4.º control)",
            "Cred1A4Mes24" => "CRED 1–4 años — 24 meses (2 años — 1.er control anual)",
            "Cred1A4Mes25" => "CRED 1–4 años — 25 meses (2 años 1 mes — suplementación)",
            "Cred1A4Mes26" => "CRED 1–4 años — 26 meses (2 años 2 meses — suplementación)",
            "Cred1A4Mes27" => "CRED 1–4 años — 27 meses (2 años 3 meses — tamizaje VIF)",
            "Cred1A4Mes28" => "CRED 1–4 años — 28 meses (2 años 4 meses — suplementación)",
            "Cred1A4Mes29" => "CRED 1–4 años — 29 meses (2 años 5 meses — suplementación)",
            "Cred1A4Mes30" => "CRED 1–4 años — 30 meses (2 años 6 meses — 2.º control semestral)",
            "Cred1A4Mes36" => "CRED 1–4 años — 36 meses (3 años — 1.er control anual)",
            "Cred1A4Mes37" => "CRED 1–4 años — 37 meses (3 años 1 mes — suplementación)",
            "Cred1A4Mes38" => "CRED 1–4 años — 38 meses (3 años 2 meses — suplementación)",
            "Cred1A4Mes39" => "CRED 1–4 años — 39 meses (3 años 3 meses — tamizaje VIF + Hb)",
            "Cred1A4Mes42" => "CRED 1–4 años — 42 meses (3 años 6 meses — 2.º control semestral)",
            "Cred1A4Mes48" => "CRED 1–4 años — 48 meses (4 años — control final anual)",
            "Cred1A4Mes54" => "CRED 1–4 años — 54 meses (4 años 6 meses — control final semestral)",
            _ => categoria
        };

    private static bool ItemCoincide(string? dx, string? lab, IEnumerable<CredPaqueteItem> items) =>
        items.Any(item => CalidadCodigos.DxEq(dx, item.Codigo) && LabCoincideItem(lab, item));

    private static bool LabEsRefuerzo(string? labEsperado) =>
        labEsperado?.Contains("REF", StringComparison.OrdinalIgnoreCase) == true;

    private static string? LabNumeroRefuerzo(string? labEsperado) =>
        labEsperado?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    private static string FormatearItem(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? $"{item.Codigo} LAB {item.LabValor}"
            : item.Codigo;
}
