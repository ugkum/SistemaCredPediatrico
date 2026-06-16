using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

/// <summary>Catálogo genérico HIS (etnia, tipo doc, país, profesión, etc.)</summary>
public class HisCatalogoItem
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Categoria { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Descripcion2 { get; set; }

    [StringLength(20)]
    public string? Estado { get; set; }
}
