namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

public enum CredLabTipo
{
    SinLab,
    LabExacto
}

/// <summary>Ítem del paquete HIS CRED &lt;1 año (código + regla LAB).</summary>
public sealed record CredPaqueteItem(
    string Codigo,
    CredLabTipo LabTipo = CredLabTipo.SinLab,
    string? LabValor = null);

/// <summary>Códigos alternativos — basta con uno (ej. 85018 o 85018.01).</summary>
public sealed record CredPaqueteAlternativa(
    string[] Codigos,
    CredLabTipo LabTipo = CredLabTipo.SinLab,
    string? LabValor = null);

/// <summary>Visita mensual CRED niño normal &lt;1 año (NTS 238-2025).</summary>
public sealed record CredMenor1VisitaDef(
    int EdadMeses,
    string LabControl,
    string Categoria,
    string PrefijoObs,
    CredPaqueteItem[] PaqueteBase,
    CredPaqueteItem[] PaqueteLicenciada,
    bool RequiereControlPersonal = true,
    CredPaqueteAlternativa[]? Alternativas = null);

/// <summary>
/// Paquetes HIS CRED &lt;1 año — meses 1–11 (niño normal).
/// Z001 sin LAB · 99211 LAB = nº control (99381) · visitas 5/8/10/11 solo suplementación.
/// </summary>
public static class CoquitoCredMenor1AnoCatalog
{
    public const string CodigoControlEnfermera = "Z001";
    public const string CodigoControlTecnico = "99211";
    public const string CodigoCredMenor1 = "99381";
    public const string CodigoTamizajeViolencia = "96150.01";
    public const string CodigoConsejeriaSm = "99402.09";
    public const string CodigoExamenVision = "Z010";
    public const string CodigoConsejeriaLm = "99401.03";
    public const string CodigoConsejeriaAlimentacion = "99403.01";
    public const string CodigoPlanIntegral = "99801";
    public const string CodigoTamizajeDesarrollo = "99411.01";
    public const string SuplementacionHierro = "99199.17";
    public const string VitaminaA = "99199.27";
    public const string HemoglobinaLab = "85018";
    public const string HemoglobinaHemoglobinometro = "85018.01";
    public const string VacunaNeumococica = "90670";
    public const string VacunaIpv = "90713";
    public const string VacunaIpv6M = "90712";
    public const string VacunaRotavirus = "90681";
    public const string VacunaPentavalente = "90722";
    public const string VacunaInfluenza = "90657";

    public static readonly CredPaqueteItem[] VacunasMes2Dosis1 =
    [
        new(VacunaNeumococica, CredLabTipo.LabExacto, "1"),
        new(VacunaIpv, CredLabTipo.LabExacto, "1"),
        new(VacunaRotavirus, CredLabTipo.LabExacto, "1"),
        new(VacunaPentavalente, CredLabTipo.LabExacto, "1")
    ];

    public static readonly CredPaqueteItem[] VacunasMes4Dosis2 =
    [
        new(VacunaNeumococica, CredLabTipo.LabExacto, "2"),
        new(VacunaIpv, CredLabTipo.LabExacto, "2"),
        new(VacunaRotavirus, CredLabTipo.LabExacto, "2"),
        new(VacunaPentavalente, CredLabTipo.LabExacto, "2")
    ];

    public static readonly CredPaqueteAlternativa[] AlternativaHemoglobina =
    [
        new([HemoglobinaLab, HemoglobinaHemoglobinometro], CredLabTipo.SinLab)
    ];

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoControlEnfermera] = "Control de salud de rutina del niño (enfermera licenciada)",
        [CodigoControlTecnico] = "Consulta ambulatoria — paciente continuador (técnico enfermería)",
        [CodigoCredMenor1] = "Atención integral de salud del niño — menor de 1 año",
        [CodigoTamizajeViolencia] = "Tamizaje de salud mental en violencia",
        [CodigoConsejeriaSm] = "Consejería en salud mental",
        [CodigoExamenVision] = "Examen de los ojos y de la visión",
        [CodigoConsejeriaLm] = "Consejería en lactancia materna exclusiva hasta los 6 meses",
        [CodigoConsejeriaAlimentacion] = "Consejería en alimentación saludable",
        [CodigoPlanIntegral] = "Plan de atención integral",
        [CodigoTamizajeDesarrollo] = "Tamizaje / vigilancia del desarrollo — Huanca Test",
        [SuplementacionHierro] = "Polimaltosado o hierro en gotas",
        [VitaminaA] = "Suplementación vitamina A 100.000 UI",
        [HemoglobinaLab] = "Dosaje de hemoglobina (laboratorio)",
        [HemoglobinaHemoglobinometro] = "Dosaje de hemoglobina (hemoglobinómetro)",
        [VacunaNeumococica] = "Vacuna antineumocócica",
        [VacunaIpv] = "Vacuna IPV",
        [VacunaIpv6M] = "Vacuna IPV (6 meses)",
        [VacunaRotavirus] = "Vacuna rotavirus",
        [VacunaPentavalente] = "Vacuna pentavalente",
        [VacunaInfluenza] = "Vacuna influenza"
    };

    /// <summary>LAB en 99381/99211 = nº de control CRED (no siempre = mes calendario).</summary>
    public static string LabControlPorMes(int mes) => mes switch
    {
        1 => "1",
        2 => "2",
        3 => "3",
        4 => "4",
        6 => "5",
        7 => "6",
        9 => "7",
        _ => mes.ToString(System.Globalization.CultureInfo.InvariantCulture)
    };

    public static readonly CredMenor1VisitaDef Visita1Mes = CrearControl(
        1, "1", "CredMenor1Mes1", "CRED-M1",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "1"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoExamenVision, CredLabTipo.LabExacto, "N"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "1")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "1")]);

    public static readonly CredMenor1VisitaDef Visita2Mes = CrearControl(
        2, "2", "CredMenor1Mes2", "CRED-M2",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab),
            ..VacunasMes2Dosis1
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)]);

    public static readonly CredMenor1VisitaDef Visita3Mes = CrearControl(
        3, "3", "CredMenor1Mes3", "CRED-M3",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "3"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)]);

    public static readonly CredMenor1VisitaDef Visita4Mes = CrearControl(
        4, "4", "CredMenor1Mes4", "CRED-M4",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "4"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab),
            ..VacunasMes4Dosis2
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)]);

    public static readonly CredMenor1VisitaDef Visita5Mes = CrearSuplementacion(
        5, "CredMenor1Mes5", "CRED-M5",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaLm, CredLabTipo.SinLab)
        ]);

    public static readonly CredMenor1VisitaDef Visita6Mes = CrearControl(
        6, "5", "CredMenor1Mes6", "CRED-M6",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "5"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "TA"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "1"),
            new(VitaminaA, CredLabTipo.LabExacto, "VA1"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(VacunaIpv6M, CredLabTipo.LabExacto, "3"),
            new(VacunaPentavalente, CredLabTipo.LabExacto, "3"),
            new(VacunaInfluenza, CredLabTipo.LabExacto, "1")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "2")],
        AlternativaHemoglobina);

    public static readonly CredMenor1VisitaDef Visita7Mes = CrearControl(
        7, "6", "CredMenor1Mes7", "CRED-M7",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "6"),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "2"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(VacunaInfluenza, CredLabTipo.LabExacto, "2")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.SinLab)]);

    public static readonly CredMenor1VisitaDef Visita8Mes = CrearSuplementacion(
        8, "CredMenor1Mes8", "CRED-M8",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "3"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly CredMenor1VisitaDef Visita9Mes = CrearControl(
        9, "7", "CredMenor1Mes9", "CRED-M9",
        [
            new(CodigoCredMenor1, CredLabTipo.LabExacto, "7"),
            new(CodigoTamizajeViolencia, CredLabTipo.LabExacto, "VIF"),
            new(CodigoConsejeriaSm, CredLabTipo.SinLab),
            new(SuplementacionHierro, CredLabTipo.LabExacto, "4"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab),
            new(CodigoPlanIntegral, CredLabTipo.LabExacto, "TA")
        ],
        [new(CodigoTamizajeDesarrollo, CredLabTipo.LabExacto, "3")],
        AlternativaHemoglobina);

    public static readonly CredMenor1VisitaDef Visita10Mes = CrearSuplementacion(
        10, "CredMenor1Mes10", "CRED-M10",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "5"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly CredMenor1VisitaDef Visita11Mes = CrearSuplementacion(
        11, "CredMenor1Mes11", "CRED-M11",
        [
            new(SuplementacionHierro, CredLabTipo.LabExacto, "6"),
            new(CodigoConsejeriaAlimentacion, CredLabTipo.SinLab)
        ]);

    public static readonly CredMenor1VisitaDef[] Visitas =
    [
        Visita1Mes, Visita2Mes, Visita3Mes, Visita4Mes, Visita5Mes,
        Visita6Mes, Visita7Mes, Visita8Mes, Visita9Mes, Visita10Mes, Visita11Mes
    ];

    private static CredMenor1VisitaDef CrearControl(
        int mes, string labControl, string categoria, string prefijo,
        CredPaqueteItem[] paqueteBase, CredPaqueteItem[] licenciada,
        CredPaqueteAlternativa[]? alternativas = null) =>
        new(mes, labControl, categoria, prefijo, paqueteBase, licenciada,
            RequiereControlPersonal: true, Alternativas: alternativas);

    private static CredMenor1VisitaDef CrearSuplementacion(
        int mes, string categoria, string prefijo, CredPaqueteItem[] paqueteBase) =>
        new(mes, LabControlPorMes(mes), categoria, prefijo, paqueteBase, [],
            RequiereControlPersonal: false);

    public static bool EsEdadVisita(CalidadFila f, CredMenor1VisitaDef v) =>
        CoquitoEdadDiagnostico.EdadMeses(f) == v.EdadMeses;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool EsCitaLicenciada(CalidadDataset ds, long idCita) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera);

    public static bool EsCitaTecnico(CalidadDataset ds, long idCita) =>
        ds.FilasCita(idCita).Any(f => CalidadCodigos.DxEq(f.Dx, CodigoControlTecnico));

    public static IEnumerable<CredPaqueteItem> ItemsPaquete(CalidadDataset ds, long idCita, CredMenor1VisitaDef v)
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

    public static bool PertenecePaquete(CalidadFila f, CredMenor1VisitaDef v)
    {
        if (CoquitoVacunaCatalog.EsCodigoVacuna(f.Dx))
            return false;
        if (v.RequiereControlPersonal &&
            CalidadCodigos.DxIn(f.Dx, CodigoControlEnfermera, CodigoControlTecnico, CodigoCredMenor1))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.PaqueteBase))
            return true;

        if (ItemCoincide(f.Dx, f.Lab, v.PaqueteLicenciada))
            return true;

        if (v.Alternativas == null)
            return false;

        return v.Alternativas.Any(alt =>
            alt.Codigos.Any(c => CalidadCodigos.DxEq(f.Dx, c)) &&
            (alt.LabTipo == CredLabTipo.SinLab ||
             (alt.LabValor != null && LabCoincide(f.Lab, alt.LabValor))));
    }

    public static bool EsCodigoSinLabObligatorio(string? dx) =>
        CalidadCodigos.DxIn(dx,
            CodigoControlEnfermera, CodigoConsejeriaSm, CodigoConsejeriaLm,
            CodigoConsejeriaAlimentacion, HemoglobinaLab, HemoglobinaHemoglobinometro);

    public static IEnumerable<CredPaqueteItem> ItemsParaCodigo(string? dx, CredMenor1VisitaDef v)
    {
        foreach (var item in v.PaqueteBase.Concat(v.PaqueteLicenciada))
        {
            if (CalidadCodigos.DxEq(dx, item.Codigo))
                yield return item;
        }
    }

    public static bool EsCitaVisita(CalidadDataset ds, long idCita, CredMenor1VisitaDef v) =>
        ds.FilasCita(idCita).Any(f => EsEdadVisita(f, v) && PertenecePaquete(f, v));

    public static bool CitaTieneItem(CalidadDataset ds, long idCita, CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? ds.CitaTiene(idCita, item.Codigo, item.LabValor)
            : ds.CitaTiene(idCita, item.Codigo);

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

    public static bool CitaTieneControlPersonal(CalidadDataset ds, long idCita, CredMenor1VisitaDef v) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera) ||
        ds.CitaTiene(idCita, CodigoControlTecnico, v.LabControl);

    public static bool LabCoincide(string? lab, string? esperado) =>
        string.Equals(lab?.Trim(), esperado?.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool LabValidoEnVisita(CalidadFila f, CredMenor1VisitaDef v)
    {
        var items = ItemsParaCodigo(f.Dx, v).ToList();
        if (items.Count == 0)
            return true;

        return items.Any(item =>
            item.LabTipo == CredLabTipo.SinLab
                ? string.IsNullOrWhiteSpace(f.Lab)
                : LabCoincide(f.Lab, item.LabValor));
    }

    public static bool DebeValidarEdad(CalidadDataset ds, CalidadFila f, CredMenor1VisitaDef v)
    {
        if (!PertenecePaquete(f, v))
            return false;

        if (EsEdadVisita(f, v))
            return false;

        if (EsComboValidoEnEdadPaciente(f))
            return false;

        if (CoquitoRnControlDiasCatalog.EsComboEnCatalogoRn(f.Dx, f.Lab))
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
             v.PaqueteBase.Concat(v.PaqueteLicenciada).Any(i => CalidadCodigos.DxEq(i.Codigo, dx)) ||
             v.Alternativas?.Any(a => a.Codigos.Any(c => CalidadCodigos.DxEq(dx, c))) == true));
    }

    private static bool ComboValidoEnVisita(CalidadFila f, CredMenor1VisitaDef v)
    {
        if (!PertenecePaquete(f, v))
            return false;

        if (EsCodigoSinLabObligatorio(f.Dx))
            return string.IsNullOrWhiteSpace(f.Lab);

        if (CalidadCodigos.DxEq(f.Dx, CodigoCredMenor1))
            return LabCoincide(f.Lab, v.LabControl);

        if (ItemsParaCodigo(f.Dx, v).Any())
            return LabValidoEnVisita(f, v);

        return true;
    }

    public static bool ComboSoloEnVisita(string? dx, string? lab, CredMenor1VisitaDef v)
    {
        var items = v.PaqueteBase.Concat(v.PaqueteLicenciada).ToList();
        if (!ItemCoincide(dx, lab, items))
            return false;

        if (CoquitoRnControlDiasCatalog.EsComboEnCatalogoRn(dx, lab))
            return false;

        return !Visitas
            .Where(x => x.EdadMeses != v.EdadMeses)
            .Any(x => ItemCoincide(dx, lab, x.PaqueteBase.Concat(x.PaqueteLicenciada)));
    }

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoPaqueteEsperado(CredMenor1VisitaDef v, bool licenciada)
    {
        var baseItems = v.PaqueteBase.Where(i => !CoquitoVacunaCatalog.EsCodigoVacuna(i.Codigo)).ToArray();

        if (!v.RequiereControlPersonal)
        {
            return $"CRED {v.EdadMeses} mes(es) — visita suplementación: " +
                   string.Join(" + ", baseItems.Select(FormatearItem)) +
                   " — mismo Id_Cita, tipo D";
        }

        var baseTxt = string.Join(" + ", baseItems.Select(FormatearItem));
        var licTxt = licenciada && v.PaqueteLicenciada.Length > 0
            ? " + " + string.Join(" + ", v.PaqueteLicenciada.Select(FormatearItem))
            : "";
        var altTxt = v.Alternativas?.Length > 0
            ? " + (" + string.Join(" o ", v.Alternativas.Select(a => string.Join("/", a.Codigos))) + ")"
            : "";
        return $"CRED {v.EdadMeses} mes(es): Z001 (sin LAB) o 99211 LAB {v.LabControl} + {baseTxt}{licTxt}{altTxt} — mismo Id_Cita, tipo D";
    }

    public static string TextoControlTecnicoEsperado(CredMenor1VisitaDef v) =>
        $"99211 LAB {v.LabControl} — mismo nº control que 99381 (técnico enfermería, HIS {v.EdadMeses} mes)";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);

    public static string LabelCategoria(string categoria)
    {
        if (categoria.StartsWith("CredMenor1Mes", StringComparison.Ordinal) &&
            int.TryParse(categoria["CredMenor1Mes".Length..], out var mes))
        {
            return mes == 1
                ? "CRED <1 año — 1 mes"
                : $"CRED <1 año — {mes} meses";
        }

        return categoria;
    }

    private static bool ItemCoincide(string? dx, string? lab, IEnumerable<CredPaqueteItem> items) =>
        items.Any(item =>
            CalidadCodigos.DxEq(dx, item.Codigo) &&
            (item.LabTipo == CredLabTipo.SinLab || LabCoincide(lab, item.LabValor)));

    private static string FormatearItem(CredPaqueteItem item) =>
        item.LabTipo == CredLabTipo.LabExacto
            ? $"{item.Codigo} LAB {item.LabValor}"
            : item.Codigo;
}
