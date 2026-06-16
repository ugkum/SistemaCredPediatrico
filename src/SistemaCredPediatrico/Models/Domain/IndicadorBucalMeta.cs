using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

/// <summary>Meta anual por categoría de indicador odontológico (pestaña Metas del Excel).</summary>
public class IndicadorBucalMeta
{
    [Key]
    public int Id { get; set; }

    public int Anio { get; set; }

    /// <summary>Red; null = meta global de la instalación.</summary>
    public int? IdRed { get; set; }

    [Required, StringLength(10)]
    public string IdIndicador { get; set; } = "";

    [Required, StringLength(10)]
    public string IdMeta { get; set; } = "";

    [Required, StringLength(40)]
    public string ClaveGrafico { get; set; } = "";

    [Required, StringLength(40)]
    public string ClaveCategoria { get; set; } = "";

    [Required, StringLength(120)]
    public string Descripcion { get; set; } = "";

    public int ValorMeta { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;

    [StringLength(150)]
    public string? UsuarioActualizacion { get; set; }
}
