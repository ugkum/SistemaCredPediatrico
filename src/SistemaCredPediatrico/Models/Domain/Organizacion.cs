using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

// ── Red de salud ──────────────────────────────────────
public class Red
{
    [Key]
    public int IdRed { get; set; }

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Pais { get; set; } = "Perú";

    [Required, StringLength(100)]
    public string Region { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Provincia { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Distrito { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Diresa { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    // Navegación
    public virtual ICollection<Microred> Microredes { get; set; }
        = new List<Microred>();
}

// ── Microred ──────────────────────────────────────────
public class Microred
{
    [Key]
    public int IdMicrored { get; set; }

    [Required]
    public int IdRed { get; set; }

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    // Navegación
    public virtual Red? Red { get; set; }
    public virtual ICollection<Ipress> IpressList { get; set; }
        = new List<Ipress>();
}

// ── IPRESS / Centro de salud ──────────────────────────
public class Ipress
{
    [Key]
    public int IdIpress { get; set; }

    [Required]
    public int IdMicrored { get; set; }

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(20)]
    public string? CodigoRenipress { get; set; }

    public int? HisIdEstablecimiento { get; set; }

    [StringLength(200)]
    public string? Direccion { get; set; }

    public bool Activo { get; set; } = true;
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    // Navegación
    public virtual Microred? Microred { get; set; }
    public virtual ICollection<Paciente> Pacientes { get; set; }
        = new List<Paciente>();
}