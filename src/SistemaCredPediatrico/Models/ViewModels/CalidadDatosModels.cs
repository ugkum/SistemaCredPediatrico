namespace SistemaCredPediatrico.Models.ViewModels;

public class CalidadDatosContextoVm
{
    public int AnioDefault { get; set; }
    public int MesDefault { get; set; }
    public string Rol { get; set; } = "";
    public string? AlcanceTexto { get; set; }
    public List<CalidadMesDisponibleVm> MesesDisponibles { get; set; } = new();
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
}

public class CalidadMesDisponibleVm
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string PeriodoTexto { get; set; } = "";
    public int FilasNominal { get; set; }
}

public class CalidadResumenVm
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string PeriodoTexto { get; set; } = "";
    public int TotalFilasNominal { get; set; }
    public int TotalObservaciones { get; set; }
    public int TotalCitas { get; set; }
    public List<CalidadResumenCategoriaVm> PorCategoria { get; set; } = new();
    public List<CalidadResumenErrorVm> TopErrores { get; set; } = new();
}

public class CalidadResumenCategoriaVm
{
    public string Categoria { get; set; } = "";
    public string CategoriaLabel { get; set; } = "";
    public int Cantidad { get; set; }
}

public class CalidadResumenErrorVm
{
    public string Codigo { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public string Categoria { get; set; } = "";
    public int Cantidad { get; set; }
    public string? EsperadoCoquito { get; set; }
}

public class CalidadObservacionVm
{
    public string Id { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string CodigoError { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public string? EsperadoCoquito { get; set; }
    public string? Microred { get; set; }
    public string? Establecimiento { get; set; }
    public string? TipoDoc { get; set; }
    public string? Dni { get; set; }
    public string? Paciente { get; set; }
    public string? FechaAtencion { get; set; }
    public long IdCita { get; set; }
    public string? Dx { get; set; }
    public string? Lab { get; set; }
    public string? EdadTexto { get; set; }
    public string? Personal { get; set; }
    public string? CodigoLote { get; set; }
    public string? Trazabilidad { get; set; }
    public int Pagina { get; set; }
    public int Registro { get; set; }
}

public class CalidadObservacionesPaginaVm
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public List<CalidadObservacionVm> Items { get; set; } = new();
}

public class CalidadAnalisisVm
{
    public CalidadResumenVm Resumen { get; set; } = new();
    public CalidadObservacionesPaginaVm Observaciones { get; set; } = new();
}
