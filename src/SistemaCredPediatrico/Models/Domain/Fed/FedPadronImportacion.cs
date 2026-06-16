using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.Fed;

public class FedPadronImportacion
{
    [Key]
    public int IdImportacion { get; set; }
    public DateTime FechaCarga { get; set; } = DateTime.Now;
    public string? Usuario { get; set; }
    public string? ArchivoNombre { get; set; }
    public int TotalFilas { get; set; }
    public int FilasDenominador { get; set; }
    public string? Departamento { get; set; }
    public string? Observaciones { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<FedPadronNino> Ninos { get; set; } = new List<FedPadronNino>();
}
