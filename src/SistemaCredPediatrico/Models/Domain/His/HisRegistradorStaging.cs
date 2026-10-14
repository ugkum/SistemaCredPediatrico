using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisRegistradorStaging
{
    public int IdImportacion { get; set; }

    public long IdRegistradorHis { get; set; }
    public int IdTipoDocumento { get; set; }

    [StringLength(20)]
    public string NumeroDocumento { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [StringLength(100)]
    public string ApellidoMaterno { get; set; } = string.Empty;

    [StringLength(150)]
    public string Nombres { get; set; } = string.Empty;

    public int? IdWorkspace { get; set; }
}
