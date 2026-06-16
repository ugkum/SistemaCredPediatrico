namespace SistemaCredPediatrico.Models.ViewModels;

public class CredDashboardApiVm
{
    public string Rol { get; set; } = "";
    public string Titulo { get; set; } = "Panel CRED";
    public string Subtitulo { get; set; } = "";
    public List<DashboardMetricaVm> Metricas { get; set; } = new();
    public List<DashboardTablaFilaVm> Tabla { get; set; } = new();
    public List<DashboardGraficoPuntoVm> TendenciaMensual { get; set; } = new();
    public List<DashboardGraficoPuntoVm> TendenciaSemanal { get; set; } = new();
    public List<DashboardGraficoPuntoVm> DistribucionEdad { get; set; } = new();
    public List<DashboardGraficoPuntoVm> DistribucionSexo { get; set; } = new();
    public List<DashboardGraficoPuntoVm> PorRed { get; set; } = new();
    public List<DashboardAlertaVm> Vencidos { get; set; } = new();
    public List<DashboardAlertaVm> Proximos { get; set; } = new();
    public List<DashboardAlertaVm> Anemia { get; set; } = new();
    public List<DashboardControlRecienteVm> ControlesRecientes { get; set; } = new();
    public DashboardFiltrosVm? Filtros { get; set; }
    public List<DashboardAccionVm> Acciones { get; set; } = new();
}

public class DashboardMetricaVm
{
    public string Label { get; set; } = "";
    public int Valor { get; set; }
    public string Tono { get; set; } = "slate";
}

public class DashboardTablaFilaVm
{
    public string Nombre { get; set; } = "";
    public int Pacientes { get; set; }
    public int ControlesMes { get; set; }
    public int Alertas { get; set; }
    public bool EsGrupo { get; set; }
    public int Nivel { get; set; }
}

public class DashboardGraficoPuntoVm
{
    public string Label { get; set; } = "";
    public int Valor { get; set; }
    public int? Valor2 { get; set; }
}

public class DashboardAlertaVm
{
    public int IdPaciente { get; set; }
    public string Nombre { get; set; } = "";
    public string Dni { get; set; } = "";
    public string Detalle { get; set; } = "";
    public string Badge { get; set; } = "warn";
    public string? Fecha { get; set; }
    public int? Dias { get; set; }
}

public class DashboardFiltrosVm
{
    public int? MicroredId { get; set; }
    public int? IpressId { get; set; }
    public List<DashboardOpcionVm> Microredes { get; set; } = new();
    public List<DashboardOpcionVm> Ipress { get; set; } = new();
}

public class DashboardOpcionVm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class DashboardAccionVm
{
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
    public string Tono { get; set; } = "primary";
}

public class DashboardControlRecienteVm
{
    public int IdPaciente { get; set; }
    public string Nombre { get; set; } = "";
    public string Dni { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Grupo { get; set; } = "";
    public int NumeroControl { get; set; }
}
