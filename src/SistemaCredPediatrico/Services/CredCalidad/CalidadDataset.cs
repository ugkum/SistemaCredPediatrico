namespace SistemaCredPediatrico.Services.CredCalidad;

using SistemaCredPediatrico.Helpers;

public sealed class CalidadFila
{
    public long IdCita { get; init; }
    public string? Microred { get; init; }
    public string? Establecimiento { get; init; }
    public string? TipoDoc { get; init; }
    public string? Dni { get; init; }
    public string? Paciente { get; init; }
    public DateTime FechaNacimiento { get; init; }
    public string? HistoriaClinica { get; init; }
    public string? Genero { get; init; }
    public int EdadReg { get; init; }
    public string TipoEdad { get; init; } = "M";
    /// <summary>Anio_Actual_Paciente (HIS).</summary>
    public int EdadAnio { get; init; }
    /// <summary>Mes_Actual_Paciente (HIS).</summary>
    public int EdadMes { get; init; }
    /// <summary>Dia_Actual_Paciente (HIS).</summary>
    public int EdadDia { get; init; }
    public DateTime FechaAtencion { get; init; }
    public string Dx { get; init; } = "";
    public string? Lab { get; init; }
    public string? Tdx { get; init; }
    public int IdCorrelativo { get; init; }
    public int IdImportacion { get; init; }
    public string? CodigoLote { get; init; }
    public int Pagina { get; init; }
    public int Registro { get; init; }

    public string TrazabilidadTexto =>
        CoquitoTrazabilidadHelper.Formatear(CodigoLote, Pagina, Registro);
    public string? CondicionGestante { get; init; }
    public decimal? Peso { get; init; }
    public decimal? Talla { get; init; }
    public decimal? Hemoglobina { get; init; }
    public string? Personal { get; init; }
    public string? Profesion { get; init; }
    public string? Registrador { get; init; }
    public int? IdIpress { get; init; }
    public int? IdMicrored { get; init; }
    public int? IdRed { get; init; }

    public string EdadTexto => CoquitoEdadFormato.TextoAtencion(this);
}

public sealed class CalidadDataset
{
    public List<CalidadFila> Filas { get; }
    public Dictionary<long, List<CalidadFila>> PorCita { get; }
    public Dictionary<string, int> DuplicadosDniDxLab { get; }

    public CalidadDataset(List<CalidadFila> filas)
    {
        Filas = filas;
        PorCita = filas.GroupBy(f => f.IdCita).ToDictionary(g => g.Key, g => g.ToList());
        DuplicadosDniDxLab = filas
            .Where(f => !string.IsNullOrWhiteSpace(f.Dni))
            .GroupBy(f => $"{f.Dni}|{CalidadCodigos.Norm(f.Dx)}|{f.Lab ?? ""}")
            .Where(g => g.Count() > 1)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public IEnumerable<CalidadFila> FilasCita(long idCita) =>
        PorCita.TryGetValue(idCita, out var list) ? list : Enumerable.Empty<CalidadFila>();

    public bool CitaTiene(long idCita, string dx, string? lab = null)
    {
        if (!PorCita.TryGetValue(idCita, out var items)) return false;
        return items.Any(i =>
            CalidadCodigos.DxEq(i.Dx, dx) &&
            (lab == null || string.Equals(i.Lab, lab, StringComparison.OrdinalIgnoreCase)));
    }

    public bool CitaTieneAlguno(long idCita, params string[] dxs) =>
        dxs.Any(dx => CitaTiene(idCita, dx));

    public bool CitaTieneLab(long idCita, string dx, string lab) => CitaTiene(idCita, dx, lab);

    public bool CitaSinItem(long idCita, string dx) => !CitaTiene(idCita, dx);

    public bool CitaTieneSuplementacion(long idCita, string? lab = null)
    {
        if (!PorCita.TryGetValue(idCita, out var items)) return false;
        return items.Any(i =>
            CoquitoSuplementacionCatalog.EsCodigoSuplementacion(i.Dx) &&
            CoquitoSuplementacionCatalog.TieneLabRegistrado(i.Lab) &&
            (lab == null || CoquitoSuplementacionCatalog.LabCoincide(i.Lab, lab)));
    }

    public bool PacienteTieneSuplementacionEnMes(string? dni, int anio, int mes, string? lab = null)
    {
        if (string.IsNullOrWhiteSpace(dni)) return false;
        var key = dni.Trim();
        return Filas.Any(f =>
            string.Equals(f.Dni?.Trim(), key, StringComparison.OrdinalIgnoreCase) &&
            f.FechaAtencion.Year == anio &&
            f.FechaAtencion.Month == mes &&
            CoquitoSuplementacionCatalog.EsCodigoSuplementacion(f.Dx) &&
            CoquitoSuplementacionCatalog.TieneLabRegistrado(f.Lab) &&
            (lab == null || CoquitoSuplementacionCatalog.LabCoincide(f.Lab, lab)));
    }

    public bool PacienteTieneParTaYLab1EnMes(string? dni, int anio, int mes) =>
        PacienteTieneSuplementacionEnMes(dni, anio, mes, "TA") &&
        PacienteTieneSuplementacionEnMes(dni, anio, mes, "1");

    public bool CitaTieneParTaYLab1(long idCita) =>
        CitaTieneSuplementacion(idCita, "TA") && CitaTieneSuplementacion(idCita, "1");

    public bool CitaTieneControlCred(long idCita)
    {
        if (!PorCita.TryGetValue(idCita, out var items)) return false;
        return items.Any(i =>
            CoquitoSuplementacionCatalog.EsCodigoControlCredAncla(i.Dx) &&
            CalidadCodigos.EsDefinitivo(i.Tdx));
    }

    public bool CitaTieneConsejeriaAlimentacion(long idCita) =>
        CitaTiene(idCita, CoquitoSuplementacionCatalog.CodigoConsejeriaAlimentacion);

    public bool CitaTieneAnclaSupl(long idCita) =>
        CitaTieneControlCred(idCita) || CitaTieneConsejeriaAlimentacion(idCita);

    public bool CitaTieneConsejeria(long idCita, string? codigo = null)
    {
        if (!PorCita.TryGetValue(idCita, out var items)) return false;
        return items.Any(i =>
            CoquitoVisitaCredCatalog.EsCodigoConsejeria(i.Dx) &&
            (codigo == null || CalidadCodigos.DxEq(i.Dx, codigo)));
    }

    public bool PacienteTieneConsejeriaEnMes(string? dni, int anio, int mes, string? codigo = null)
    {
        if (string.IsNullOrWhiteSpace(dni)) return false;
        var key = dni.Trim();
        return Filas.Any(f =>
            string.Equals(f.Dni?.Trim(), key, StringComparison.OrdinalIgnoreCase) &&
            f.FechaAtencion.Year == anio &&
            f.FechaAtencion.Month == mes &&
            CoquitoVisitaCredCatalog.EsCodigoConsejeria(f.Dx) &&
            (codigo == null || CalidadCodigos.DxEq(f.Dx, codigo)));
    }

    public bool CitaTieneVitaminaA(long idCita, string? lab = null)
    {
        if (!PorCita.TryGetValue(idCita, out var items)) return false;
        return items.Any(i =>
            CoquitoVitaminaCatalog.EsCodigoVitaminaA(i.Dx) &&
            CoquitoVitaminaCatalog.TieneLabRegistrado(i.Lab) &&
            (lab == null || CoquitoVitaminaCatalog.LabCoincide(i.Lab, lab)));
    }

    public bool EsDuplicadoDniDxLab(CalidadFila f)
    {
        if (string.IsNullOrWhiteSpace(f.Dni)) return false;
        var key = $"{f.Dni}|{CalidadCodigos.Norm(f.Dx)}|{f.Lab ?? ""}";
        return DuplicadosDniDxLab.TryGetValue(key, out var n) && n > 1;
    }

    public bool EsPacientePrematuro(string? dni)
    {
        if (string.IsNullOrWhiteSpace(dni)) return false;
        var key = dni.Trim();
        return Filas.Any(f =>
            string.Equals(f.Dni?.Trim(), key, StringComparison.OrdinalIgnoreCase) &&
            CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx));
    }

    public IEnumerable<string> DnisPrematuros() =>
        Filas
            .Where(f => !string.IsNullOrWhiteSpace(f.Dni) &&
                        CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx))
            .Select(f => f.Dni!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<CalidadFila> FilasPacienteMesEdad(string? dni, int mesEdad)
    {
        if (string.IsNullOrWhiteSpace(dni)) yield break;
        var key = dni.Trim();
        foreach (var f in Filas)
        {
            if (!string.Equals(f.Dni?.Trim(), key, StringComparison.OrdinalIgnoreCase))
                continue;
            if (f.TipoEdad == "M" && f.EdadReg == mesEdad)
                yield return f;
        }
    }

    public bool PacienteMesEdadTieneItem(string? dni, int mesEdad, CredPaqueteItem item)
    {
        foreach (var f in FilasPacienteMesEdad(dni, mesEdad))
        {
            if (!CalidadCodigos.DxEq(f.Dx, item.Codigo))
                continue;

            if (item.LabTipo == CredLabTipo.SinLab)
                return true;

            if (CoquitoPrematuroSuplementacionCatalog.LabCoincideItem(f.Lab, item))
                return true;
        }

        return false;
    }

    public bool PacienteMesEdadTieneAlternativa(string? dni, int mesEdad, CredPaqueteAlternativa alt)
    {
        foreach (var codigo in alt.Codigos)
        {
            if (FilasPacienteMesEdad(dni, mesEdad).Any(f => CalidadCodigos.DxEq(f.Dx, codigo)))
                return true;
        }

        return false;
    }

    public bool PacienteMesEdadTieneCondicion(string? dni, int mesEdad) =>
        FilasPacienteMesEdad(dni, mesEdad)
            .Any(f => CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx));

    public bool PacienteMesEdadTieneCondicionDuplicada(string? dni, int mesEdad)
    {
        var filas = FilasPacienteMesEdad(dni, mesEdad)
            .Where(f => CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx))
            .ToList();

        var tienePrematuro = filas.Any(f => CalidadCodigos.DxEq(f.Dx, CoquitoPrematuroSuplementacionCatalog.CodigoPrematuro));
        var tieneBajoPeso = filas.Any(f =>
            CalidadCodigos.DxEq(f.Dx, CoquitoPrematuroSuplementacionCatalog.CodigoBajoPeso) ||
            CalidadCodigos.DxEq(f.Dx, CoquitoPrematuroSuplementacionCatalog.CodigoBajoPesoAlt));

        return tienePrematuro && tieneBajoPeso;
    }

    public bool PacienteMesEdadTipoCondicionValido(string? dni, int mesEdad) =>
        FilasPacienteMesEdad(dni, mesEdad)
            .Where(f => CoquitoPrematuroSuplementacionCatalog.EsCodigoCondicion(f.Dx))
            .Any(f => CoquitoPrematuroSuplementacionCatalog.TipoCondicionEsperado(mesEdad, f.Tdx));

    public bool EsPacienteAnemiaTratamiento(string? dni)
    {
        if (string.IsNullOrWhiteSpace(dni)) return false;
        var key = dni.Trim();
        return Filas.Any(f =>
            string.Equals(f.Dni?.Trim(), key, StringComparison.OrdinalIgnoreCase) &&
            (CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx) &&
             (CoquitoAnemiaTratamientoCatalog.LabAnemiaValido(f.Lab, CoquitoAnemiaTratamientoCatalog.LabsSeveridad) ||
              CoquitoAnemiaTratamientoCatalog.LabAnemiaValido(f.Lab, CoquitoAnemiaTratamientoCatalog.LabsSeveridadResolucion)) ||
             TieneSecuenciaTratamientoAnemia(f)));
    }

    public IEnumerable<string> DnisAnemiaTratamiento() =>
        Filas
            .Where(f => !string.IsNullOrWhiteSpace(f.Dni) && EsPacienteAnemiaTratamiento(f.Dni))
            .Select(f => f.Dni!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);

    public bool PacienteMesEdadTieneItemAnemia(string? dni, int mesEdad, CredPaqueteItem item)
    {
        foreach (var f in FilasPacienteMesEdad(dni, mesEdad))
        {
            if (!CalidadCodigos.DxEq(f.Dx, item.Codigo))
                continue;

            if (item.LabTipo == CredLabTipo.SinLab)
                return true;

            if (CoquitoAnemiaTratamientoCatalog.LabCoincideItem(f.Lab, item))
                return true;
        }

        return false;
    }

    public bool PacienteMesEdadTieneAlternativaAnemia(string? dni, int mesEdad, CredPaqueteAlternativa alt)
    {
        foreach (var codigo in alt.Codigos)
        {
            if (FilasPacienteMesEdad(dni, mesEdad).Any(f => CalidadCodigos.DxEq(f.Dx, codigo)))
                return true;
        }

        return false;
    }

    public bool PacienteMesEdadTieneAnemiaDx(string? dni, int mesEdad) =>
        FilasPacienteMesEdad(dni, mesEdad)
            .Any(f => CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx));

    public bool PacienteMesEdadTieneAnemiaDuplicada(string? dni, int mesEdad)
    {
        var filas = FilasPacienteMesEdad(dni, mesEdad)
            .Where(f => CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx))
            .ToList();

        var tiene509 = filas.Any(f => CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.CodigoAnemiaMedico));
        var tiene649 = filas.Any(f => CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.CodigoAnemiaSinMedico));
        return tiene509 && tiene649;
    }

    public bool PacienteMesEdadTipoAnemiaValido(string? dni, int mesEdad, AnemiaTratVisitaDef v) =>
        FilasPacienteMesEdad(dni, mesEdad)
            .Where(f => CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(f.Dx))
            .Any(f => CoquitoAnemiaTratamientoCatalog.TipoAnemiaEsperado(v, f.Tdx) &&
                      CoquitoAnemiaTratamientoCatalog.LabValidoEnVisita(f, v));

    private bool TieneSecuenciaTratamientoAnemia(CalidadFila f) =>
        f.TipoEdad == "M" &&
        f.EdadReg is >= 6 and <= 18 &&
        CalidadCodigos.DxEq(f.Dx, CoquitoAnemiaTratamientoCatalog.TratamientoHierro) &&
        !string.IsNullOrWhiteSpace(f.Lab) &&
        FilasPacienteMesEdad(f.Dni, f.EdadReg)
            .Any(x => CoquitoAnemiaTratamientoCatalog.EsCodigoAnemia(x.Dx));
}

public static class CalidadCodigos
{
    public static string Norm(string? s) => string.IsNullOrWhiteSpace(s) ? "" : s.Trim().ToUpperInvariant();

    public static bool DxEq(string? a, string? b) =>
        string.Equals(Norm(a), Norm(b), StringComparison.OrdinalIgnoreCase);

    public static bool DxIn(string? dx, params string[] valores) =>
        valores.Any(v => DxEq(dx, v));

    public static bool EsDefinitivo(string? tdx) =>
        string.IsNullOrWhiteSpace(tdx) || Norm(tdx) is "D" or "R";

    public static bool EsRepetitivo(string? tdx) => Norm(tdx) == "R";

    public static bool EsSoloDefinitivo(string? tdx) => Norm(tdx) == "D";
}

public static class CoquitoReferencia
{
    public static string? SuplementacionEsperada(int mesEdad) => mesEdad switch
    {
        4 => "LAB 1 (SF1 o PO1) — COQUITO 4 meses (con control 99381 LAB 4)",
        5 => "Visita 5M: 99199.17 LAB 2 + 99401.03 — sin control 99381 (COQUITO)",
        6 => "LAB TA + LAB 1 (dos 99199.17) — cierra ciclo <6M y reinicia suplementación (COQUITO)",
        7 => "LAB 2 (SF2/PO2) — COQUITO 7 meses",
        8 => "LAB 3 (SF3/PO3) — COQUITO 8 meses",
        9 => "LAB 4 (SF4/PO4) — COQUITO 9 meses",
        10 => "LAB 5 (SF5/PO5) — COQUITO 10 meses",
        11 => "LAB 6 (SF6/PO6) — COQUITO 11 meses",
        16 => "1 año 4 meses: 99199.17 LAB 2 + 99403.01 (COQUITO)",
        17 => "1 año 5 meses: 99199.17 LAB 3 + 99403.01 (COQUITO)",
        18 => "1 año 6 meses: 99199.17 LAB 4 + 99403.01 + control 99382 (COQUITO)",
        19 => "1 año 7 meses: 99199.17 LAB 5 + 99403.01 (COQUITO)",
        20 => "1 año 8 meses: 99199.17 LAB 6 + 99403.01 (COQUITO)",
        21 => "1 año 9 meses: 99199.17 LAB TA + 99403.01 + control 99382 (COQUITO)",
        _ => mesEdad >= 12
            ? CoquitoSuplementacionCatalog.LabEsperadoPorMeses(mesEdad) is { } lab
                ? $"99199.17 LAB {lab} + 99403.01 — mismo Id_Cita (COQUITO)"
                : null
            : null
    };

    public static string ControlCredEsperado(string dx, string? lab) => dx.ToUpperInvariant() switch
    {
        "99381.01" => $"Control RN — LAB {lab ?? "1-3"} según día de vida (COQUITO)",
        "99381" => $"Control <1 año — LAB {lab ?? "1-7"} según mes (COQUITO)",
        "99382" => CoquitoControlLabCatalog.TextoEsperado(12) ?? "Control 1-4 años — LAB 1-4 según edad (COQUITO)",
        "99383" => "Control 5-11 años — LAB 1 (COQUITO)",
        "99211" => "Técnico enf. — LAB 1-4 en 1 año (12,15,18,21M); semestral 2-4a (COQUITO)",
        "Z001" => "Enfermera — sin valor LAB (COQUITO ENF.)",
        _ => null
    };
}
