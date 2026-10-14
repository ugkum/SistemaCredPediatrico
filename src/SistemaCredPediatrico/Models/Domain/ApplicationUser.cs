using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(8)]
    public string Dni { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Apellido { get; set; } = string.Empty;

    // Nivel de acceso
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }

    /// <summary>Workspace propio (rol Profesional). Aísla nominal y seguimiento.</summary>
    public int? IdWorkspace { get; set; }

    public bool Activo { get; set; } = true;
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    // Navegación
    public virtual Red? Red { get; set; }
    public virtual Microred? Microred { get; set; }
    public virtual Ipress? Ipress { get; set; }
    public virtual Saas.Workspace? Workspace { get; set; }

    // Calculado
    public string NombreCompleto => $"{Nombre} {Apellido}";
}