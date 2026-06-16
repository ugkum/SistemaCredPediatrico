using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

public class Paciente
{
    [Key]
    [Required]
    public int IdPaciente { get; set; }

    [Required(ErrorMessage = "El tipo de documento es obligatorio")]
    public int IdTipoDocumento { get; set; } = 1;

    [Required(ErrorMessage = "El número de documento es obligatorio")]
    [StringLength(20, ErrorMessage = "Máximo 20 caracteres")]
    public string? Dni { get; set; }

    public virtual TipoDocumento? TipoDocumento { get; set; }

    [Required(ErrorMessage = "La historia clínica es obligatoria")]
    [StringLength(20, ErrorMessage = "Máximo 20 caracteres")]
    public string? HistoriClinica { get; set; }

    public long? HisIdPaciente { get; set; }
    public bool ImportadoHis { get; set; }

    /// <summary>Mismo DNI que otro paciente con distinto Id_Paciente HIS.</summary>
    public bool EsDuplicadoDni { get; set; }

    /// <summary>Primer registro con ese DNI (referencia para seguimiento).</summary>
    public int? IdPacienteReferenciaDuplicado { get; set; }
    public virtual Paciente? PacienteReferenciaDuplicado { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres")]
    public string? Nombres { get; set; }

    [Required(ErrorMessage = "Los apellidos son obligatorios")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres")]
    public string? Apellidos { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria")]
    public DateTime FechaNacimiento { get; set; }

    [Required(ErrorMessage = "El sexo es obligatorio")]
    [StringLength(1)]
    public string? Sexo { get; set; }

    public int? IdEtnia { get; set; }
    public bool Prematuro { get; set; }
    [Range(23, 37, ErrorMessage = "Las semanas de gestación deben estar entre 23 y 37")]
    public int? SemanaGestacion { get; set; }
    public DateTime FechaRegistro { get; set; }
    // Agregar en Paciente.cs
    public int? IdIpress { get; set; }
    public virtual Ipress? Ipress { get; set; }
    public ICollection<ControlIntegrado> ControlIntegradoList { get; set; }
        = new List<ControlIntegrado>();
}