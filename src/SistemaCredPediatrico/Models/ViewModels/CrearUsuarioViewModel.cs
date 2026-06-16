using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.ViewModels;

public class CrearUsuarioViewModel
{
    [Required(ErrorMessage = "El DNI es obligatorio")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "DNI debe tener 8 dígitos")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "Solo números")]
    public string Dni { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(100)]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "Correo inválido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio")]
    public string Rol { get; set; } = string.Empty;

    // Asignación según rol
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }

    // Selección desde maestro HIS (SuperAdmin)
    public string? DisaHis { get; set; }
    public string? RedHis { get; set; }
    public string? MicroRedHis { get; set; }
    public int? IdEstablecimientoHis { get; set; }

    // Para los selects en la vista
    public List<string> RolesDisponibles { get; set; } = new();
}