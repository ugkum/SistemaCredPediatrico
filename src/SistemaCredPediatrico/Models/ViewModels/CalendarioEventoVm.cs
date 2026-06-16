namespace SistemaCredPediatrico.Models.ViewModels;

public class CalendarioEventoVm
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public string Color { get; set; } = "#4e73df";
    public int IdPaciente { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Dni { get; set; }
    public string Grupo { get; set; } = string.Empty;
    public int NumeroControl { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Extras { get; set; } = string.Empty;
    public bool Realizado { get; set; }
}
