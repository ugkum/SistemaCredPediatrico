using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

/// <summary>Indicadores CRED por paciente (dashboards sin recalcular programación).</summary>
public class CredResumenPaciente
{
    [Key]
    public int IdPaciente { get; set; }

    public int ControlesPendientes { get; set; }
    public int ControlesVencidos { get; set; }
    public DateTime? ProximoControlFecha { get; set; }

    [StringLength(80)]
    public string? ProximoControlDetalle { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;

    public virtual Paciente? Paciente { get; set; }
}
