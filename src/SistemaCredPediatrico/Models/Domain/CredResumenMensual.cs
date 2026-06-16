using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

/// <summary>Agregados mensuales CRED por alcance organizacional.</summary>
public class CredResumenMensual
{
    [Key]
    public int IdResumen { get; set; }

    public int Anio { get; set; }
    public int Mes { get; set; }

    public int? IdIpress { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdRed { get; set; }

    public int ControlesRealizados { get; set; }
    public int EventosProgramados { get; set; }
    public int ControlesVencidosActivos { get; set; }
    public int ControlesProximos7Dias { get; set; }
    public int PacientesActivos { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;
}
