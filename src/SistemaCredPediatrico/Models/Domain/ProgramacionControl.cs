namespace SistemaCredPediatrico.Models.Domain;

public class ProgramacionControl
{
    public int NumeroControl { get; set; }
    public string GrupoEdad { get; set; } = string.Empty;
    public int EdadDiasEsperada { get; set; }
    public string EdadTexto { get; set; } = string.Empty;
    public DateTime FechaProgramada { get; set; }
    public bool EsRealizado { get; set; }
    public bool EsVencido => !EsRealizado && FechaProgramada < DateTime.Today;
    public bool EsProximo => !EsRealizado &&
                             FechaProgramada >= DateTime.Today &&
                             FechaProgramada <= DateTime.Today.AddDays(30);

    // ← NUEVO
    public string TipoProgramacion { get; set; } = "CRED"; // CRED o SUPLEMENTO
    public int? NumeroSuplemento { get; set; }

    public string Badge => EsRealizado ? "success" :
                           EsVencido ? "danger" :
                           EsProximo ? "warning" : "secondary";
    public string EstadoTexto => EsRealizado ? "✓ Realizado" :
                                 EsVencido ? "⚠ Vencido" :
                                 EsProximo ? "Próximo" : "Pendiente";

    public bool TocaHemoglobina { get; set; }
    public bool TocaSuplementacion { get; set; }
    public bool TocaVitaminaA { get; set; }
    public bool TocaTamizajeEDI { get; set; }
    public string? TipoSuplemento { get; set; }
    public string? VacunasCorresponden { get; set; }
    public int? IdControlRealizado { get; set; }
    public ControlIntegrado? ControlRealizado { get; set; }
}