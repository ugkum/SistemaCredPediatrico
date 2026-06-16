namespace SistemaCredPediatrico.Models.ViewModels;

public class RegistroDiarioFilaVm
{
    public int IdControl { get; set; }
    public int IdPaciente { get; set; }
    public DateTime FechaAtencion { get; set; }
    public string? Dni { get; set; }
    public string? HistoriaClinica { get; set; }
    public string NombreCompleto { get; set; } = "";
    public DateTime FechaNacimiento { get; set; }
    public string Sexo { get; set; } = "M";
    public string EdadTexto { get; set; } = "";
    public string GrupoEdad { get; set; } = "";
    public string TabGrupo { get; set; } = "";
    public int NumeroControl { get; set; }
    public decimal? Peso { get; set; }
    public decimal? Talla { get; set; }
    public decimal? PerimetroCefalico { get; set; }
    public decimal? PerimetroAbdominal { get; set; }
    public string DxNut { get; set; } = "";
    public string DxDes { get; set; } = "";
    public decimal? Hemoglobina { get; set; }
    public string? VitaminaA { get; set; }
    public string? Polimaltosado { get; set; }
    public string? SulfatoFerroso { get; set; }
    public string? ConsejeriaNut { get; set; }
    public string? IpressNombre { get; set; }
    public string? Observaciones { get; set; }
    public bool ImportadoHis { get; set; }
    public string? CodigoLote { get; set; }
    public int? PaginaNominal { get; set; }
    public int? RegistroNominal { get; set; }
    public string? Trazabilidad { get; set; }
    public long? HisIdCita { get; set; }
    public bool TieneObservacionCoquito { get; set; }
    public int CantidadObservacionesCoquito { get; set; }
    public List<RegistroCoquitoObservacionVm> ObservacionesCoquito { get; set; } = new();
}

public class RegistroCoquitoObservacionVm
{
    public string CodigoError { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string CategoriaLabel { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public string? EsperadoCoquito { get; set; }
    public string? Dx { get; set; }
    public string? Lab { get; set; }
}
