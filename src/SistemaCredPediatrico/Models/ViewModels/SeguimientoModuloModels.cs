namespace SistemaCredPediatrico.Models.ViewModels;

public class SeguimientoModuloContextoVm
{
    public string Modulo { get; set; } = "";
    public string ModuloLabel { get; set; } = "";
    public int AnioDefault { get; set; }
    public int MesDefault { get; set; }
    public string? AlcanceTexto { get; set; }
    public string Rol { get; set; } = "";
    public bool MostrarFiltrosFecha { get; set; }
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
    public List<SeguimientoTabVm> Tabs { get; set; } = new();
    public List<SeguimientoColumnaVm> Columnas { get; set; } = new();
}

public class SeguimientoOrgItemVm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class SeguimientoTabVm
{
    public string Clave { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public int Cantidad { get; set; }
}

public class SeguimientoColumnaVm
{
    public string Clave { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public string? Grupo { get; set; }
    public string? CodigoDx { get; set; }
}

public class SeguimientoModuloPaginaVm
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int TotalNominal { get; set; }
    public int TotalDesdeHis { get; set; }
    public List<SeguimientoFilaVm> Items { get; set; } = new();
    public List<SeguimientoTabVm> ConteosTabs { get; set; } = new();
    public List<SeguimientoColumnaVm> Columnas { get; set; } = new();
    public List<SeguimientoResumenVm> ResumenColumnas { get; set; } = new();
}

public class SeguimientoResumenVm
{
    public string Clave { get; set; } = "";
    public int Total { get; set; }
}

public class SeguimientoFilaVm
{
    public long IdPacienteHis { get; set; }
    public int? IdPaciente { get; set; }
    public string? Dni { get; set; }
    public string? HistoriaClinica { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string? FechaNacimiento { get; set; }
    public string EdadTexto { get; set; } = "";
    public int EdadAnios { get; set; }
    public int EdadMeses { get; set; }
    public int EdadDias { get; set; }
    public string TabGrupo { get; set; } = "";
    public string? Ipress { get; set; }
    public string? UltimaAtencion { get; set; }
    public string? Trazabilidad { get; set; }
    public Dictionary<string, SeguimientoCeldaVm> Celdas { get; set; } = new();
}

public class SeguimientoCeldaVm
{
    public bool Realizado { get; set; }
    public string? Valor { get; set; }
    public string? Fecha { get; set; }
}
