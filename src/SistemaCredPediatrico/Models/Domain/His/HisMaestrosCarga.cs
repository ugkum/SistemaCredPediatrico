using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisMaestrosCarga
{
    [Key]
    public int Id { get; set; }

    public DateTime FechaCarga { get; set; } = DateTime.Now;

    [StringLength(100)]
    public string? Usuario { get; set; }

    [StringLength(50)]
    public string Estado { get; set; } = "Completado";

    [StringLength(200)]
    public string? FaseActual { get; set; }

    public int ProgresoPorcentaje { get; set; }

    public int Establecimientos { get; set; }
    public int Ups { get; set; }
    public int Cpms { get; set; }
    public int Catalogos { get; set; }

    public string? Detalle { get; set; }
    public string? MensajeError { get; set; }
}
