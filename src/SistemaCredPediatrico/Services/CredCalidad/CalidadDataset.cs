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

    public string EdadTexto => TipoEdad switch
    {
        "A" => $"{EdadReg} año(s)",
        "D" => $"{EdadReg} día(s)",
        _ => $"{EdadReg} mes(es)"
    };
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
        _ => null
    };

    public static string ControlCredEsperado(string dx, string? lab) => dx.ToUpperInvariant() switch
    {
        "99381.01" => $"Control RN — LAB {lab ?? "1-3"} según día de vida (COQUITO)",
        "99381" => $"Control <1 año — LAB {lab ?? "1-7"} según mes (COQUITO)",
        "99382" => $"Control 1-4 años — LAB {lab ?? "1-4"} según edad (COQUITO)",
        "99383" => "Control 5-11 años — LAB 1 (COQUITO)",
        "99211" => "Técnico enf. — LAB 1, 2 o 3 según control (COQUITO TEC.)",
        "Z001" => "Enfermera — sin valor LAB (COQUITO ENF.)",
        _ => null
    };
}
