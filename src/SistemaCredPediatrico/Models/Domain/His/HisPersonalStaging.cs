using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisPersonalStaging
{
    public int IdImportacion { get; set; }

    public long IdPersonalHis { get; set; }
    public int IdTipoDocumento { get; set; }

    [StringLength(20)]
    public string NumeroDocumento { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoMaterno { get; set; } = string.Empty;

    [StringLength(150)]
    public string Nombres { get; set; } = string.Empty;

    public int IdEstablecimiento { get; set; }
    public int IdProfesion { get; set; }

    public int? IdWorkspace { get; set; }
}
