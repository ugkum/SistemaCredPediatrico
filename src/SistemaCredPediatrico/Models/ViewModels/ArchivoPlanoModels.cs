namespace SistemaCredPediatrico.Models.ViewModels;

public class ArchivoPlanoContextoVm
{
    public string Rol { get; set; } = "";
    public string? AlcanceTexto { get; set; }
    public int MaestroPacientesStaging { get; set; }
    public int PacientesSistema { get; set; }
    public string? AvisoMaestro { get; set; }
    public List<SeguimientoOrgItemVm> Microredes { get; set; } = new();
    public List<SeguimientoOrgItemVm> Ipress { get; set; } = new();
}

public class ArchivoPlanoConteoVm
{
    public int Total { get; set; }
    public int MaxPermitido { get; set; }
    public bool PuedeExportar { get; set; }
}
