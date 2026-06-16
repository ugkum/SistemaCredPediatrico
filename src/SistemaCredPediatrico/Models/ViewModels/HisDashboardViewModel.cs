using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Models.ViewModels;

public class HisDashboardViewModel
{
    public int PacientesImportados { get; set; }
    public int ControlesRealizados { get; set; }
    public int ControlesPendientes { get; set; }
    public int ControlesVencidos { get; set; }
    public int HemoglobinasRegistradas { get; set; }
    public int EstablecimientosMapeados { get; set; }
    public int EstablecimientosSinMapear { get; set; }
    public int CatalogoCpmsCargado { get; set; }
    public int CatalogoUpsCargado { get; set; }
    public HisImportacion? UltimaImportacion { get; set; }
    public List<HisImportacion> Historial { get; set; } = new();
    public List<HisPacienteResumen> PacientesRecientes { get; set; } = new();
    public List<HisCodigoResumen> CodigosFrecuentes { get; set; } = new();
}

public class HisPacienteResumen
{
    public int IdPaciente { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Ipress { get; set; } = string.Empty;
    public int ControlesRealizados { get; set; }
    public int ControlesPendientes { get; set; }
    public int EdadMeses { get; set; }
}

public class HisCodigoResumen
{
    public string CodigoItem { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}

public class HisMapeoItemViewModel
{
    public int IdEstablecimientoHis { get; set; }
    public string? CodigoRenipress { get; set; }
    public string? Nombre { get; set; }
    public string? Disa { get; set; }
    public string? Red { get; set; }
    public string? MicroRed { get; set; }
    public string? Departamento { get; set; }
    public string? Provincia { get; set; }
    public int? IdIpress { get; set; }
    public string? NombreIpress { get; set; }
    public bool MapeadoAutomatico { get; set; }
    public bool IpressEnAlcance { get; set; } = true;
    public int AtencionesNominal { get; set; }
}
