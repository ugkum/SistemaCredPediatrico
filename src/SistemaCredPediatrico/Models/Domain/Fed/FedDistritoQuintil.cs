using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.Fed;

public class FedDistritoQuintil
{
    public int Id { get; set; }

    [StringLength(6)]
    public string UbigeoDistrito { get; set; } = string.Empty;

    public int Quintil { get; set; }

    [StringLength(120)]
    public string? NombreDistrito { get; set; }

    public DateTime? FechaCarga { get; set; }

    [StringLength(120)]
    public string? UsuarioCarga { get; set; }
}
