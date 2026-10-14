using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain.Saas;

/// <summary>Licencia SaaS UGKUM INNOVA por red de salud (cliente B2B).</summary>
public class RedSuscripcion
{
    [Key, ForeignKey(nameof(Red))]
    public int IdRed { get; set; }

    /// <summary>Gratis, Basico, Pro, Personalizado</summary>
    [Required, StringLength(30)]
    public string Plan { get; set; } = "Basico";

    /// <summary>Activo, Prueba, Vencido, Suspendido</summary>
    [Required, StringLength(20)]
    public string Estado { get; set; } = "Prueba";

    public bool EsGratis { get; set; }

    public DateTime? FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal MontoMensual { get; set; }

    [StringLength(3)]
    public string Moneda { get; set; } = "PEN";

    [StringLength(500)]
    public string? Notas { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;

    public virtual Red? Red { get; set; }
}
