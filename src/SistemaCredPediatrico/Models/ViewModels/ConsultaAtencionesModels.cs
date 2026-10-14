namespace SistemaCredPediatrico.Models.ViewModels;

public class ConsultaAtencionesContextoVm
{
    public string Rol { get; set; } = "";
    public string AlcanceTexto { get; set; } = "";
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
}

public class ConsultaAtencionesResultadoVm
{
    public int Total { get; set; }
    public int MaxResultados { get; set; }
    public bool Truncado { get; set; }
    public List<ConsultaAtencionFilaVm> Items { get; set; } = new();
}

public class ConsultaAtencionFilaVm
{
    public int NumeroOrden { get; set; }
    public DateTime FechaAtencion { get; set; }
    public string FechaAtencionTexto { get; set; } = "";
    public string Dni { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Poblacion { get; set; } = "";
    public string Modulo { get; set; } = "";
    public string CodigoItem { get; set; } = "";
    public string DescripcionItem { get; set; } = "";
    public string? ValorLab { get; set; }
    public string Ipress { get; set; } = "";
    public string MicroRed { get; set; } = "";
    public decimal? Talla { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Hemoglobina { get; set; }
    public string EdadAtencion { get; set; } = "";
    public string? FechaResultadoHb { get; set; }
}
