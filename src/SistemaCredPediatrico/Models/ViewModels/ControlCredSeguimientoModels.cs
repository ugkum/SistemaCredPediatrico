namespace SistemaCredPediatrico.Models.ViewModels;

public class ControlCredSeguimientoContextoVm
{
    public string Rol { get; set; } = "";
    public string? AlcanceTexto { get; set; }
    public string FnacDesdeDefault { get; set; } = "";
    public string FnacHastaDefault { get; set; } = "";
    public bool MostrarDetalleEstablecimiento { get; set; }
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
    public List<ControlCredColumnaVm> Columnas { get; set; } = new();
}

public class ControlCredColumnaVm
{
    public string Clave { get; set; } = "";
    public string Etiqueta { get; set; } = "";
    public string Grupo { get; set; } = "";
}

public class ControlCredSeguimientoPaginaVm
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int TotalControles { get; set; }
    public string FnacDesde { get; set; } = "";
    public string FnacHasta { get; set; } = "";
    public bool ModoBusqueda { get; set; }
    public List<ControlCredColumnaVm> Columnas { get; set; } = new();
    public List<ControlCredFilaVm> Items { get; set; } = new();
}

public class ControlCredFilaVm
{
    public long IdPacienteHis { get; set; }
    public string? Dni { get; set; }
    public string? HistoriaClinica { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string? FechaNacimiento { get; set; }
    public string? Sexo { get; set; }
    public string EdadTexto { get; set; } = "";
    public int EdadAnios { get; set; }
    public int EdadMeses { get; set; }
    public int EdadDias { get; set; }
    public string? MicroredActual { get; set; }
    public string? IpressActual { get; set; }
    public int ControlesRealizados { get; set; }
    public int ControlesEsperados { get; set; }
    public Dictionary<string, ControlCredCeldaVm> Celdas { get; set; } = new();
}

public class ControlCredCeldaVm
{
    /// <summary>realizado | vencido | pendiente | futuro</summary>
    public string Estado { get; set; } = "futuro";
    public bool Realizado { get; set; }
    public string? Valor { get; set; }
    public string? Fecha { get; set; }
    /// <summary>Fecha límite de la ventana CRED cuando no se realizó.</summary>
    public string? FechaEsperada { get; set; }
    public string? VentanaTexto { get; set; }
    public string? Ipress { get; set; }
    public string? Microred { get; set; }
    public string? CodigoCred { get; set; }
    /// <summary>Cantidad de registros HIS en la misma celda (control duplicado).</summary>
    public int CantidadDuplicados { get; set; }
    /// <summary>Punto rojo: fecha fuera de ventana o intervalo anómalo vs control anterior.</summary>
    public bool AlertaFecha { get; set; }
    public string? AlertaFechaTexto { get; set; }
    public string? Lote { get; set; }
    public int? Pagina { get; set; }
    public int? Registro { get; set; }
    /// <summary>Número de hoja HIS (página nominal).</summary>
    public int? Hoja { get; set; }
    public string? Trazabilidad { get; set; }
    public List<string>? DuplicadosDetalle { get; set; }
}
