namespace SistemaCredPediatrico.Models.ViewModels;

public class ProduccionPersonalViewModel
{
    public string Tipo { get; set; } = "personal";
    public int TotalAtenciones { get; set; }
    public int TotalActores { get; set; }
    public int TotalPacientes { get; set; }
    public int TotalMesAnterior { get; set; }
    public string PeriodoTexto { get; set; } = string.Empty;
    public string Granularidad { get; set; } = "dia";
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }
    public string VistaRol { get; set; } = "ipress";
    public string Rol { get; set; } = string.Empty;

    public List<ProduccionSerieVm> SerieTemporal { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorSexo { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorTurno { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorTurnoSimple { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorDiaSemana { get; set; } = new();
    public ProduccionMatrizVm? MatrizActorDia { get; set; }
    public ProduccionMatrizVm? MatrizActorIpress { get; set; }
    public List<ProduccionAgrupacionVm> PorIpress { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorMicrored { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorTipoDocumento { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorActor { get; set; } = new();
    public List<ProduccionAgrupacionVm> PorEtnia { get; set; } = new();
    public List<ProduccionDetalleVm> TopActores { get; set; } = new();
    public ProduccionFiltrosVm Filtros { get; set; } = new();

    // Compatibilidad vista Razor antigua
    public int TotalProfesionales => TotalActores;
    public List<ProduccionAgrupacionVm> PorProfesional => PorActor;
    public List<ProduccionDetalleVm> TopProfesionales => TopActores;
}

public class ProduccionFiltrosVm
{
    public List<ProduccionOpcionVm> Microredes { get; set; } = new();
    public List<ProduccionOpcionVm> Ipress { get; set; } = new();
}

public class ProduccionOpcionVm
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class ProduccionSerieVm
{
    public string Etiqueta { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public int Total { get; set; }
}

public class ProduccionAgrupacionVm
{
    public string Clave { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public int Total { get; set; }
    public decimal Porcentaje { get; set; }
}

public class ProduccionDetalleVm
{
    public string Actor { get; set; } = string.Empty;
    public string Ipress { get; set; } = string.Empty;
    public int Atenciones { get; set; }
    public int Pacientes { get; set; }
    public string Profesional { get => Actor; set => Actor = value; }
}

public class ProduccionMatrizVm
{
    public List<string> Columnas { get; set; } = new();
    public List<ProduccionMatrizFilaVm> Filas { get; set; } = new();
}

public class ProduccionMatrizFilaVm
{
    public string Actor { get; set; } = string.Empty;
    public int Total { get; set; }
    public List<int> Valores { get; set; } = new();
}
