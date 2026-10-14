using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain.Saas;

/// <summary>Registro de pago de licencia SaaS por red.</summary>
public class RedPago
{
    [Key]
    public int Id { get; set; }

    public int? IdRed { get; set; }

    /// <summary>Plan Profesional — pago ligado al workspace.</summary>
    public int? IdWorkspace { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Monto { get; set; }

    [StringLength(3)]
    public string Moneda { get; set; } = "PEN";

    public int Meses { get; set; } = 1;

    /// <summary>ManualYape, ManualPlin, Culqi, MercadoPago</summary>
    [Required, StringLength(30)]
    public string Metodo { get; set; } = "ManualYape";

    /// <summary>Pendiente, Completado, Rechazado</summary>
    [Required, StringLength(20)]
    public string Estado { get; set; } = "Pendiente";

    [StringLength(80)]
    public string? ReferenciaOperacion { get; set; }

    [StringLength(80)]
    public string? IdPasarela { get; set; }

    [StringLength(450)]
    public string? IdUsuarioRegistro { get; set; }

    [StringLength(500)]
    public string? Notas { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    public DateTime? FechaProcesado { get; set; }

    public virtual Red? Red { get; set; }
}
