using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisPacienteStaging
{
    public int IdImportacion { get; set; }

    public long IdPacienteHis { get; set; }
    public int IdTipoDocumento { get; set; }

    [StringLength(20)]
    public string NumeroDocumento { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoMaterno { get; set; } = string.Empty;

    [StringLength(150)]
    public string Nombres { get; set; } = string.Empty;

    public DateTime FechaNacimiento { get; set; }

    [StringLength(1)]
    public string Genero { get; set; } = "M";

    [StringLength(20)]
    public string? HistoriaClinica { get; set; }

    public int IdEstablecimiento { get; set; }
    public int? IdEtnia { get; set; }
    public bool Procesado { get; set; }

    public int? IdWorkspace { get; set; }
}
