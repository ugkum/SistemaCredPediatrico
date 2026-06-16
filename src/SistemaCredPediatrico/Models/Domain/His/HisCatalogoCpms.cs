using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisCatalogoCpms
{
    [Key]
    [StringLength(20)]
    public string CodigoItem { get; set; } = string.Empty;

    [StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [StringLength(10)]
    public string? TipoItem { get; set; }

    [StringLength(50)]
    public string? TipoDescripcion { get; set; }
}
