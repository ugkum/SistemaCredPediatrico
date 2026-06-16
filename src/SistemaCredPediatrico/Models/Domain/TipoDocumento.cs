using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

public class TipoDocumento
{
    [Key]
    public int IdTipoDocumento { get; set; }

    [Required]
    [StringLength(20)]
    public string AbrevTipoDoc { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string DescripcionTipoDocumento { get; set; } = string.Empty;

    public ICollection<Paciente> Pacientes { get; set; } = new List<Paciente>();

    public const int IdSinDocumento = 5;
}
