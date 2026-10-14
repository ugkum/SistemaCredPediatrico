namespace SistemaCredPediatrico.Models.ViewModels;

public class HisMapeoItemViewModel
{
    public int IdEstablecimientoHis { get; set; }
    public string? CodigoRenipress { get; set; }
    public string Nombre { get; set; } = "";
    public string? Disa { get; set; }
    public string? Red { get; set; }
    public string? MicroRed { get; set; }
    public string? Departamento { get; set; }
    public string? Provincia { get; set; }
    public int? IdIpress { get; set; }
    public string? NombreIpress { get; set; }
    public bool MapeadoAutomatico { get; set; }
    public int AtencionesNominal { get; set; }
    public bool IpressEnAlcance { get; set; }
}
