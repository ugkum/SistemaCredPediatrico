namespace SistemaCredPediatrico.Models.Domain;

public class ControlCredPendiente
{
    public int NumeroControl { get; set; }
    public DateTime FechaProgramada { get; set; }
    public int EdadDias { get; set; }
    public string GrupoEdad { get; set; } = string.Empty;
    public string EdadTexto { get; set; } = string.Empty;
    public bool EsActual { get; set; }      // el control donde está ahora
    public bool EsRealizado { get; set; }
    public string EstadoBadge { get; set; } = string.Empty;
}