namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

/// <summary>
/// Paquetes HIS CRED 5–11 años (NTS 238-2025).
/// Z002 sin LAB · 99211 LAB = nº control · 99383 LAB = nº control anual.
/// </summary>
public static class CoquitoCred5A11AnosCatalog
{
    public const string CodigoControlEnfermera = "Z002";
    public const string CodigoControlTecnico = "99211";
    public const string CodigoCred511 = "99383";
    public const string CodigoImc = "Z006";
    public const string CodigoTamizajeViolencia = "96150.01";
    public const string CodigoConsejeriaSm = "99402.09";
    public const string CodigoExamenVision = "Z010";
    public const string CodigoConsejeriaAlimentacion = "99403.01";
    public const string CodigoPlanIntegral = "99801";
    public const string ProfilaxisAntiparasitaria = "99199.28";
    public const string SuplementacionHierro = "99199.17";
    public const string HemoglobinaLab = "85018";
    public const string HemoglobinaHemoglobinometro = "85018.01";
    public const string ParasitologicoHeces = "87177.01";
    public const string TestGraham = "87178";
    public const string VacunaInfluenza = "90657";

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
        [CodigoControlEnfermera] = "Examen durante el periodo de crecimiento rápido (enfermera licenciada)",
        [CodigoControlTecnico] = "Consulta ambulatoria — paciente continuador (técnico enfermería)",
        [CodigoCred511] = "Atención integral de salud del niño — de 5 a 11 años",
        [CodigoImc] = "Normal — índice de masa corporal (IMC)",
        [CodigoTamizajeViolencia] = "Tamizaje de salud mental en violencia",
        [CodigoConsejeriaSm] = "Consejería en salud mental",
        [CodigoExamenVision] = "Examen de los ojos y de la visión",
        [CodigoConsejeriaAlimentacion] = "Consejería en alimentación saludable",
        [CodigoPlanIntegral] = "Plan de atención integral",
        [ProfilaxisAntiparasitaria] = "Profilaxis antiparasitaria",
        [SuplementacionHierro] = "Suplementación con sulfato ferroso",
        [HemoglobinaLab] = "Dosaje de hemoglobina (laboratorio)",
        [HemoglobinaHemoglobinometro] = "Dosaje de hemoglobina (hemoglobinómetro)",
        [ParasitologicoHeces] = "Estudio parasitológico de heces por 3",
        [TestGraham] = "Test de Graham",
        [VacunaInfluenza] = "Vacuna influenza"
    };

    public static readonly Cred1A4VisitaDef Visita60Meses = CrearControl(
        60, "1", "Cred5A11Mes60", "CRED-5A60",
        [
            new(CodigoCred511, CredLabTipo.LabExacto, "1"),
            new(CodigoImc, CredLabTipo.LabExacto, "IMC"),
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "1"),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(VacunaInfluenza, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ],
        [],
        AlternativaHemoglobina,
        AlternativaParasitologia);

    public static readonly Cred1A4VisitaDef Visita61Meses = CrearSuplementacion(
        61, "Cred5A11Mes61", "CRED-5A61",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita62Meses = CrearSuplementacion(
        62, "Cred5A11Mes62", "CRED-5A62",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita63Meses = CrearSuplementacion(
        63, "Cred5A11Mes63", "CRED-5A63",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly Cred1A4VisitaDef Visita66Meses = CrearSuplementacion(
        66, "Cred5A11Mes66", "CRED-5A66",
        [
            new(ProfilaxisAntiparasitaria, CredLabTipo.LabExacto, "2"),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ]);

    public static readonly Cred1A4VisitaDef[] Visitas =
    [
        Visita60Meses, Visita61Meses, Visita62Meses, Visita63Meses, Visita66Meses
    ];

    private static Cred1A4VisitaDef CrearControl(
        int mes, string labControl, string categoria, string prefijo,
        CredPaqueteItem[] paqueteBase, CredPaqueteItem[] licenciada,
        CredPaqueteAlternativa[]? alternativas = null,
        CredPaqueteAlternativa[]? alternativasExcluyentes = null) =>
        new(mes, labControl, categoria, prefijo, CodigoCred511, paqueteBase, licenciada,
            RequiereControlPersonal: true, alternativas, alternativasExcluyentes);

    private static Cred1A4VisitaDef CrearSuplementacion(
        int mes, string categoria, string prefijo, CredPaqueteItem[] paqueteBase) =>
        new(mes, "0", categoria, prefijo, CodigoCred511, paqueteBase, [],
            RequiereControlPersonal: false);

    public static string EdadLabel(Cred1A4VisitaDef v) => v.EdadMeses switch
    {
        60 => "60 meses (5 años)",
        61 => "61 meses (5 años 1 mes)",
        62 => "62 meses (5 años 2 meses)",
        63 => "63 meses (5 años 3 meses)",
        66 => "66 meses (5 años 6 meses)",
        _ => $"{v.EdadMeses} meses"
    };

    public static bool EsEdadVisita(CalidadFila f, Cred1A4VisitaDef v)
    {
        var meses = CoquitoEdadDiagnostico.EdadMeses(f);
        if (v.RequiereControlPersonal)
            return CoquitoVentanaEdad.CoincideControlCred(
                meses, CodigoCred511, v.LabControl, v.EdadMeses);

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
            HemoglobinaLab, HemoglobinaHemoglobinometro, VacunaInfluenza,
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

    public static bool EsComboValidoEnEdadPaciente(CalidadFila f) =>
        Visitas.Any(v => EsEdadVisita(f, v) && ComboValidoEnVisita(f, v));

    public static bool CodigoValidoEnEdad(CalidadFila f, string? dx)
    {
        if (string.IsNullOrWhiteSpace(dx)) return false;
        return Visitas.Any(v =>
            EsEdadVisita(f, v) &&
            (ItemsParaCodigo(dx, v).Any() ||
             v.PaqueteBase.Concat(v.PaqueteLicenciada).Any(i => CalidadCodigos.DxEq(i.Codigo, dx))));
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
            return $"CRED {EdadLabel(v)} — " +
                   string.Join(" + ", baseItems.Select(FormatearItem)) +
                   " — mismo Id_Cita, tipo D";
        }

        var baseTxt = string.Join(" + ", baseItems.Select(FormatearItem));

        var altHb = v.Alternativas?.Length > 0
            ? " + (" + string.Join(" o ", v.Alternativas.SelectMany(a => a.Codigos).Distinct()) + " Hb)"
            : "";

        var altParas = v.AlternativasExcluyentes?.Length > 0
            ? " + (" + string.Join(" o ", v.AlternativasExcluyentes[0].Codigos) + " — solo uno)"
            : "";

        return $"CRED {EdadLabel(v)}: Z002 (sin LAB) o 99211 LAB {v.LabControl} + {baseTxt}{altHb}{altParas} — mismo Id_Cita, tipo D";
    }

    public static string TextoControlTecnicoEsperado(Cred1A4VisitaDef v) =>
        $"99211 LAB {v.LabControl} — mismo nº control que {v.CodigoCred} (técnico enfermería, {EdadLabel(v)})";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);

    public static string LabelCategoria(string categoria) =>
        categoria switch
        {
            "Cred5A11Mes60" => "CRED 5–11 años — 60 meses (5 años — control anual)",
            "Cred5A11Mes61" => "CRED 5–11 años — 61 meses (5 años 1 mes — suplementación)",
            "Cred5A11Mes62" => "CRED 5–11 años — 62 meses (5 años 2 meses — suplementación)",
            "Cred5A11Mes63" => "CRED 5–11 años — 63 meses (5 años 3 meses — suplementación)",
            "Cred5A11Mes66" => "CRED 5–11 años — 66 meses (5 años 6 meses — profilaxis y plan TA)",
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
