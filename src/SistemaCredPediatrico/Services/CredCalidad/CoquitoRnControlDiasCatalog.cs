namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Definición de paquete HIS por control neonato (&lt;30 días).</summary>
public sealed record RnControlVisitaDef(
    int EdadDias,
    string LabNumeroControl,
    string Categoria,
    string PrefijoObs,
    string[] CodigosSinLabRequeridos,
    (string Codigo, string Lab)[] CodigosConLabRequeridos,
    (string Codigo, string Lab)[] CodigosSoloLicenciada = null!)
{
    public (string Codigo, string Lab)[] CodigosSoloLicenciada { get; init; } =
        CodigosSoloLicenciada ?? [];
}

/// <summary>
/// Controles CRED del recién nacido por días de vida (3, 10 y 17 días — HIS).
/// Z001 sin LAB (licenciada) o 99211 LAB = nº control (técnico).
/// </summary>
public static class CoquitoRnControlDiasCatalog
{
    public const string CodigoControlEnfermera = "Z001";
    public const string CodigoControlTecnico = "99211";
    public const string CodigoCredRn = "99381.01";
    public const string CodigoConsejeriaLm = "99401.03";
    public const string CodigoConsejeriaCordon = "99401.04";
    public const string CodigoConsejeriaHigiene = "99401.1";
    public const string CodigoPlanIntegral = "99801";
    public const string CodigoTamizaje = "36416";
    public const string CodigoTamizajeDesarrollo = "99411.01";

    public static readonly string[] CodigosSinLabSiempre =
    {
        CodigoControlEnfermera,
        CodigoConsejeriaLm,
        CodigoConsejeriaCordon,
        CodigoConsejeriaHigiene
    };

    private static readonly Dictionary<string, string> Descripciones = new(StringComparer.OrdinalIgnoreCase)
    {
        [CodigoControlEnfermera] = "Control de salud de rutina del niño (enfermera licenciada)",
        [CodigoControlTecnico] = "Consulta ambulatoria — paciente continuador (técnico enfermería)",
        [CodigoCredRn] = "Atención integral de salud del niño — neonato",
        [CodigoConsejeriaLm] = "Consejería en lactancia materna exclusiva hasta los 6 meses",
        [CodigoConsejeriaCordon] = "Consejería en corte y cuidado del cordón umbilical",
        [CodigoConsejeriaHigiene] = "Consejería en higiene del RN y cuidados en el hogar",
        [CodigoPlanIntegral] = "Plan de atención integral",
        [CodigoTamizaje] = "Tamizaje neonatal (3.º–6.º día de vida)",
        [CodigoTamizajeDesarrollo] = "Tamizaje / vigilancia del desarrollo — Huanca Test"
    };

    public static readonly RnControlVisitaDef Visita3Dias = new(
        EdadDias: 3,
        LabNumeroControl: "1",
        Categoria: "RnControl3Dias",
        PrefijoObs: "RN-CTRL3",
        CodigosSinLabRequeridos: [CodigoConsejeriaLm, CodigoConsejeriaCordon],
        CodigosConLabRequeridos:
        [
            (CodigoCredRn, "1"),
            (CodigoPlanIntegral, "1"),
            (CodigoTamizaje, "1")
        ]);

    public static readonly RnControlVisitaDef Visita10Dias = new(
        EdadDias: 10,
        LabNumeroControl: "2",
        Categoria: "RnControl10Dias",
        PrefijoObs: "RN-CTRL10",
        CodigosSinLabRequeridos: [CodigoConsejeriaHigiene, CodigoConsejeriaLm],
        CodigosConLabRequeridos: [(CodigoCredRn, "2")]);

    public static readonly RnControlVisitaDef Visita17Dias = new(
        EdadDias: 17,
        LabNumeroControl: "3",
        Categoria: "RnControl17Dias",
        PrefijoObs: "RN-CTRL17",
        CodigosSinLabRequeridos: [CodigoConsejeriaLm],
        CodigosConLabRequeridos:
        [
            (CodigoCredRn, "3"),
            (CodigoPlanIntegral, "TA")
        ],
        CodigosSoloLicenciada: [(CodigoTamizajeDesarrollo, "1")]);

    public static readonly RnControlVisitaDef[] Visitas =
    {
        Visita3Dias,
        Visita10Dias,
        Visita17Dias
    };

    public static bool EsEdadVisita(CalidadFila f, RnControlVisitaDef v) =>
        f.TipoEdad == "D" && f.EdadReg == v.EdadDias;

    public static bool EsVigenteAuditoria(DateTime fechaNacimiento) =>
        CoquitoRecienNacidoInmediatoCatalog.EsVigenteAuditoria(fechaNacimiento);

    public static bool EsCodigoVisita(string? dx, RnControlVisitaDef v)
    {
        if (CalidadCodigos.DxIn(dx, CodigoControlEnfermera, CodigoControlTecnico, CodigoCredRn))
            return true;

        if (v.CodigosSinLabRequeridos.Any(c => DxEqCodigo(dx, c)))
            return true;

        if (v.CodigosConLabRequeridos.Any(p => CalidadCodigos.DxEq(dx, p.Codigo)))
            return true;

        return v.CodigosSoloLicenciada.Any(p => CalidadCodigos.DxEq(dx, p.Codigo));
    }

    public static bool EsCitaLicenciada(CalidadDataset ds, long idCita) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera);

    public static IEnumerable<(string Codigo, string Lab)> ItemsConLab(CalidadDataset ds, long idCita, RnControlVisitaDef v)
    {
        foreach (var p in v.CodigosConLabRequeridos)
            yield return p;

        if (EsCitaLicenciada(ds, idCita))
        {
            foreach (var p in v.CodigosSoloLicenciada)
                yield return p;
        }
    }

    public static bool EsCodigoSinLab(string? dx) =>
        CodigosSinLabSiempre.Any(c => DxEqCodigo(dx, c));

    public static bool EsCitaVisita(CalidadDataset ds, long idCita, RnControlVisitaDef v) =>
        ds.FilasCita(idCita).Any(f => EsEdadVisita(f, v) && EsCodigoVisita(f.Dx, v));

    public static bool DebeValidarEdad(CalidadDataset ds, CalidadFila f, RnControlVisitaDef v)
    {
        if (!EsCodigoVisita(f.Dx, v))
            return false;

        if (EsEdadVisita(f, v))
            return false;

        // Solo EDAD si el código/LAB es exclusivo de esta ventana RN (evita 99801 LAB 1 en 17d vs control 3d)
        return EsCodigoExclusivoVisita(f, v);
    }

    /// <summary>DX+LAB válido en alguna visita RN según los días reales del paciente.</summary>
    public static bool EsComboValidoEnEdadPaciente(CalidadFila f)
    {
        if (f.TipoEdad != "D")
            return false;

        return Visitas.Any(v =>
            EsEdadVisita(f, v) &&
            (LabValidoEnVisita(f, v) ||
             (EsCodigoSinLab(f.Dx) &&
              v.CodigosSinLabRequeridos.Any(c => DxEqCodigo(f.Dx, c))) ||
             v.CodigosSoloLicenciada.Any(p =>
                 CalidadCodigos.DxEq(f.Dx, p.Codigo) && CalidadCodigos.DxEq(f.Lab, p.Lab))));
    }

    public static bool LabValidoEnVisita(CalidadFila f, RnControlVisitaDef v)
    {
        if (CalidadCodigos.DxEq(f.Dx, CodigoCredRn))
            return CalidadCodigos.DxEq(f.Lab, v.LabNumeroControl);

        return v.CodigosConLabRequeridos.Any(p =>
            CalidadCodigos.DxEq(f.Dx, p.Codigo) && CalidadCodigos.DxEq(f.Lab, p.Lab)) ||
            v.CodigosSoloLicenciada.Any(p =>
                CalidadCodigos.DxEq(f.Dx, p.Codigo) && CalidadCodigos.DxEq(f.Lab, p.Lab));
    }

    /// <summary>Usado por catálogos mensuales: el combo también aplica en controles RN por días.</summary>
    public static bool EsComboEnCatalogoRn(string? dx, string? lab) =>
        Visitas.Any(v =>
            v.CodigosConLabRequeridos.Any(p =>
                CalidadCodigos.DxEq(dx, p.Codigo) && CalidadCodigos.DxEq(lab, p.Lab)));

    public static bool EsCodigoExclusivoVisita(CalidadFila f, RnControlVisitaDef v)
    {
        if (v.EdadDias == 3)
            return CalidadCodigos.DxIn(f.Dx, CodigoConsejeriaCordon, CodigoTamizaje);

        if (v.EdadDias == 10)
            return DxEqCodigo(f.Dx, CodigoConsejeriaHigiene);

        if (v.EdadDias == 17)
        {
            if (CalidadCodigos.DxEq(f.Dx, CodigoPlanIntegral) &&
                CalidadCodigos.DxEq(f.Lab, "TA"))
                return true;

            return CalidadCodigos.DxEq(f.Dx, CodigoTamizajeDesarrollo) &&
                   CalidadCodigos.DxEq(f.Lab, "1");
        }

        return false;
    }

    public static bool CitaTieneControlPersonal(CalidadDataset ds, long idCita, RnControlVisitaDef v) =>
        ds.CitaTiene(idCita, CodigoControlEnfermera) ||
        ds.CitaTiene(idCita, CodigoControlTecnico, v.LabNumeroControl);

    public static bool CitaTieneCodigo(CalidadDataset ds, long idCita, string codigo) =>
        DxEqCodigo(codigo, CodigoConsejeriaHigiene)
            ? ds.CitaTiene(idCita, "99401.1") || ds.CitaTiene(idCita, "99401.10")
            : ds.CitaTiene(idCita, codigo);

    public static bool CitaTieneCodigoLab(CalidadDataset ds, long idCita, string codigo, string lab) =>
        ds.CitaTiene(idCita, codigo, lab);

    public static string Descripcion(string codigo) =>
        Descripciones.TryGetValue(codigo, out var d) ? d : codigo;

    public static string TextoPaqueteEsperado(RnControlVisitaDef v)
    {
        var sinLab = string.Join(" + ", v.CodigosSinLabRequeridos);
        var conLab = string.Join(" + ", v.CodigosConLabRequeridos.Select(p => $"{p.Codigo} LAB {p.Lab}"));
        var licTxt = v.CodigosSoloLicenciada.Length > 0
            ? " + " + string.Join(" + ", v.CodigosSoloLicenciada.Select(p => $"{p.Codigo} LAB {p.Lab}")) +
              " (solo enfermera licenciada Z001)"
            : "";
        return $"RN {v.EdadDias} día(s): Z001 (sin LAB) o 99211 LAB {v.LabNumeroControl} + {conLab}{licTxt}" +
               (sinLab.Length > 0 ? $" + {sinLab}" : "") +
               " — mismo Id_Cita, tipo D";
    }

    public static string TextoControlTecnicoEsperado(RnControlVisitaDef v) =>
        $"99211 LAB {v.LabNumeroControl} — mismo número de control que 99381.01 (técnico enfermería, HIS {v.EdadDias} día(s))";

    public static string CodigoObs(string codigo) =>
        codigo.Replace(".", "", StringComparison.Ordinal);

    public static string LabelCategoria(string categoria) => categoria switch
    {
        "RnControl3Dias" => "RN — control 3 días",
        "RnControl10Dias" => "RN — control 10 días",
        "RnControl17Dias" => "RN — control 17 días",
        _ => categoria
    };

    private static bool DxEqCodigo(string? dx, string codigo) =>
        codigo switch
        {
            CodigoConsejeriaHigiene =>
                CalidadCodigos.DxEq(dx, "99401.1") || CalidadCodigos.DxEq(dx, "99401.10"),
            _ => CalidadCodigos.DxEq(dx, codigo)
        };
}
