using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain.Saas;

/// <summary>Espacio de trabajo aislado — cuenta Profesional (SaaS individual).</summary>
public class Workspace
{
    [Key]
    public int IdWorkspace { get; set; }

    [Required, StringLength(120)]
    public string Nombre { get; set; } = "Mi espacio CRED";

    [Required, StringLength(450)]
    public string IdUsuarioOwner { get; set; } = string.Empty;

    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }

    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public virtual ApplicationUser? UsuarioOwner { get; set; }
    public virtual Red? Red { get; set; }
    public virtual Microred? Microred { get; set; }
    public virtual Ipress? Ipress { get; set; }
    public virtual ProfesionalSuscripcion? Suscripcion { get; set; }
}
