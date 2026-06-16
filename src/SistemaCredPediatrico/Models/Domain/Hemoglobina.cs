using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain;

public class Hemoglobina
{
    [Key]
    public int IdHemoglobina { get; set; }
    public int IdPaciente { get; set; }
    public DateTime FechaEvaluacion { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal HbOriginal { get; set; }

    public int Altitud { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal HbAjustada { get; set; }

    public string? Diagnostico { get; set; }

    // ── Campos que faltaban ──────────────────────────
    public string? Severidad { get; set; }       // Leve, Moderada, Severa, Normal
    public string? ColorBadge { get; set; }       // success, warning, danger
    public string? Tratamiento { get; set; }      // recomendación automática
    public string? UsuarioRegistro { get; set; }  // quién registró

    // Navegación
    public Paciente? Paciente { get; set; }
}