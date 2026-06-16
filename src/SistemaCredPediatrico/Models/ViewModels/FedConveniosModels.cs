namespace SistemaCredPediatrico.Models.ViewModels;

public class FedPadronResumenVm
{
    public int IdImportacion { get; set; }
    public DateTime FechaCarga { get; set; }
    public string? ArchivoNombre { get; set; }
    public int TotalFilas { get; set; }
    public int FilasDenominador { get; set; }
    public bool Activo { get; set; }
}

public class FedSi02ResumenVm
{
    public string Ficha { get; set; } = "";
    public string Titulo { get; set; } = "";
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string PeriodoTexto { get; set; } = "";
    public int Denominador { get; set; }
    public int Numerador { get; set; }
    public decimal Porcentaje { get; set; }
    public string? MetaTexto { get; set; }
}

public class FedSi02FilaVm
{
    public string? Microred { get; set; }
    public string? Establecimiento { get; set; }
    public string TipoDoc { get; set; } = "";
    public string? NumDoc { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string? FechaNacimiento { get; set; }
    public int EdadDias { get; set; }
    public bool Cumple { get; set; }
    public string? DetalleCumplimiento { get; set; }
    public List<FedSi02CriterioVm> Criterios { get; set; } = new();
}

public class FedSi02CriterioVm
{
    public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public bool Cumple { get; set; }
    public string? Fecha { get; set; }
    /// <summary>Ventana aproximada cuando no cumple (para recuperación).</summary>
    public string? FechaEsperada { get; set; }
    public string? Valor { get; set; }
}

public class FedSi02PaginaVm
{
    public FedSi02ResumenVm Resumen { get; set; } = new();
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public List<FedSi02FilaVm> Items { get; set; } = new();
    public FedPadronResumenVm? Padron { get; set; }
}

public class FedConveniosContextoVm
{
    public List<FedPadronResumenVm> Padrones { get; set; } = new();
    public int? PadronActivoId { get; set; }
    public int AnioDefault { get; set; }
    public int MesDefault { get; set; }
    public List<FedFichaVm> FichasSi02 { get; set; } = new();
    public FedFichaVm? FichaMc03 { get; set; }
    public FedFichaVm? FichaMc02 { get; set; }
    public FedFichaVm? FichaMc01 { get; set; }
    public List<FedFichaVm> FichasMc01 { get; set; } = new();
    public List<FedFichaVm> FichasSi01 { get; set; } = new();
    public List<FedFichaVm> FichasSi03 { get; set; } = new();
    public List<FedFichaVm> FichasVi01 { get; set; } = new();
    public string Rol { get; set; } = "";
    public bool MostrarFiltrosOrg { get; set; }
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
}

public class FedFichaVm
{
    public string Codigo { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string? Meta { get; set; }
}

public class FedPadronHisCompareFilaVm
{
    public string? Microred { get; set; }
    public string? Establecimiento { get; set; }
    public string? PadronTipoDoc { get; set; }
    public string? PadronNumDoc { get; set; }
    public string PadronNombre { get; set; } = "";
    public string? PadronFechaNac { get; set; }
    public string? HisNumDoc { get; set; }
    public int? HisTipoDoc { get; set; }
    public string? HisNombre { get; set; }
    public long? HisIdPaciente { get; set; }
    public bool CoincidenciaNominal { get; set; }
    public bool DocumentoCoincide { get; set; }
    public string Estado { get; set; } = "";
    public string Recomendacion { get; set; } = "";
}

public class FedPadronHisComparePaginaVm
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int Coincidencias { get; set; }
    public int ActualizarDni { get; set; }
    public int SinCoincidencia { get; set; }
    public List<FedPadronHisCompareFilaVm> Items { get; set; } = new();
}
