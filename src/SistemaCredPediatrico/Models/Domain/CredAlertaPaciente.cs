using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

/// <summary>Evento CRED programado materializado (calendario y alertas).</summary>
public class CredAlertaPaciente
{
    [Key]
    public long IdAlerta { get; set; }

    public int IdPaciente { get; set; }
    public int? IdIpress { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdRed { get; set; }

    public DateTime FechaProgramada { get; set; }

    [StringLength(40)]
    public string GrupoEdad { get; set; } = string.Empty;

    public int NumeroControl { get; set; }

    [StringLength(20)]
    public string TipoProgramacion { get; set; } = "CRED";

    public bool Realizado { get; set; }
    public int? IdControl { get; set; }

    public bool TocaHemoglobina { get; set; }
    public bool TocaSuplementacion { get; set; }
    public bool TocaVitaminaA { get; set; }
    public bool TocaTamizajeEDI { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;

    public virtual Paciente? Paciente { get; set; }
}
