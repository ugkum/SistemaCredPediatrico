using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Models.ViewModels;

public class HisGestionViewModel
{
    public int StagingPacientes { get; set; }
    public int StagingPersonal { get; set; }
    public int StagingRegistradores { get; set; }
    public int StagingNominal { get; set; }
    public int PacientesImportados { get; set; }
    public int ControlesImportados { get; set; }
    public int MaestrosEstablecimientos { get; set; }
    public bool MaestrosCargados { get; set; }
    public List<HisNominalMesResumen> NominalPorMes { get; set; } = new();
    public List<HisImportacion> UltimasImportaciones { get; set; } = new();
}

public class HisNominalMesResumen
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string PeriodoTexto { get; set; } = string.Empty;
    public int FilasStaging { get; set; }
    public int ControlesProduccion { get; set; }
    public int PacientesDistintos { get; set; }
    public bool Procesado { get; set; }
}
