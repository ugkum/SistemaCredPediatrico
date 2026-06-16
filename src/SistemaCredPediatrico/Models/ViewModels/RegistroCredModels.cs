namespace SistemaCredPediatrico.Models.ViewModels;

public class RegistroCredContextoVm
{
    public string Rol { get; set; } = "";
    public string? AlcanceTexto { get; set; }
    public int AnioDefault { get; set; }
    public int MesDefault { get; set; }
    public bool MostrarFiltrosFecha { get; set; }
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
}

public class RegistroCredTabVm
{
    public string Clave { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public int Cantidad { get; set; }
}

public class RegistroCredPaginaVm
{
    public List<RegistroDiarioFilaVm> Items { get; set; } = new();
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int TotalPaginas { get; set; }
    public int TotalImportados { get; set; }
    public int MaxControles { get; set; }
    public Dictionary<string, int> ConteosGrupo { get; set; } = new();
    public int TotalConObservacionesCoquito { get; set; }
}
