namespace SistemaCredPediatrico.Models.ViewModels;

public class IndicadoresMaternoDashboardVm
{
    public string Titulo { get; set; } = "Indicadores de gestión — Materno";
    public string Subtitulo { get; set; } = "";
    public string Rol { get; set; } = "";
    public int Anio { get; set; }
    public int? Mes { get; set; }
    public string Agrupar { get; set; } = "mes";
    public IndicadoresMaternoResumenVm Resumen { get; set; } = new();
    public List<IndicadoresMaternoFilaVm> Filas { get; set; } = [];
    public IndicadoresMaternoFiltrosVm Filtros { get; set; } = new();
}

public class IndicadoresMaternoResumenVm
{
    public int GestanteCaptada { get; set; }
    public int GestanteControlada { get; set; }
    public int GestanteSuplementada { get; set; }
    public int GestanteITrimestre { get; set; }
    public int Adolescente { get; set; }
    public int PartoInstitucional { get; set; }

    public decimal PctControladas => Pct(GestanteControlada, GestanteCaptada);
    public decimal PctSuplementadas => Pct(GestanteSuplementada, GestanteCaptada);
    public decimal PctITrimestre => Pct(GestanteITrimestre, GestanteCaptada);
    public decimal PctAdolescentes => Pct(Adolescente, GestanteCaptada);
    public decimal PctPartoInst => Pct(PartoInstitucional, GestanteCaptada);

    private static decimal Pct(int n, int d) =>
        d > 0 ? Math.Round(100m * n / d, 1) : 0m;
}

public class IndicadoresMaternoFilaVm
{
    public string Clave { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public int Mes { get; set; }
    public string? MicroRed { get; set; }
    public string? NombreEstablecimiento { get; set; }
    public int GestanteCaptada { get; set; }
    public int GestanteControlada { get; set; }
    public int GestanteSuplementada { get; set; }
    public int GestanteITrimestre { get; set; }
    public int Adolescente { get; set; }
    public int PartoInstitucional { get; set; }

    public decimal PctControladas => HisMaternoPct(GestanteControlada, GestanteCaptada);
    public decimal PctSuplementadas => HisMaternoPct(GestanteSuplementada, GestanteCaptada);
    public decimal PctITrimestre => HisMaternoPct(GestanteITrimestre, GestanteCaptada);
    public decimal PctAdolescentes => HisMaternoPct(Adolescente, GestanteCaptada);
    public decimal PctPartoInst => HisMaternoPct(PartoInstitucional, GestanteCaptada);

    private static decimal HisMaternoPct(int n, int d) =>
        d > 0 ? Math.Round(100m * n / d, 1) : 0m;
}

public class IndicadoresMaternoFiltrosVm
{
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = [];
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = [];
    public bool MostrarMicrored { get; set; }
    public bool MostrarIpress { get; set; }
    public List<string> AgrupacionesPermitidas { get; set; } = ["mes", "ipress", "microred"];
}

internal struct MaternoPacienteMesKey : IEquatable<MaternoPacienteMesKey>
{
    public int Anio;
    public int Mes;
    public int IdEstablecimiento;
    public long IdPaciente;

    public bool Equals(MaternoPacienteMesKey other) =>
        Anio == other.Anio && Mes == other.Mes
        && IdEstablecimiento == other.IdEstablecimiento && IdPaciente == other.IdPaciente;

    public override int GetHashCode() => HashCode.Combine(Anio, Mes, IdEstablecimiento, IdPaciente);
}

internal struct MaternoPacienteFlags
{
    public bool Captada;
    public bool Controlada;
    public bool ITrimestre;
    public bool Adolescente;
    public bool Suplementada;
    public bool PartoInst;
    public string MicroRed;
    public string NombreEst;
}
