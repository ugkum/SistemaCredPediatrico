namespace SistemaCredPediatrico.Models.Reportes;

/// <summary>Datos para PDF de control — sin EF, compartido app + plugin QuestPDF.</summary>
public class ControlIntegradoPdfDto
{
    public int NumeroControl { get; init; }
    public string GrupoEdad { get; init; } = "";
    public DateTime FechaControl { get; init; }
    public int EdadMeses { get; init; }
    public int EdadDias { get; init; }
    public decimal? Peso { get; init; }
    public decimal? Talla { get; init; }
    public decimal? PerimetroCefalico { get; init; }
    public decimal? PerimetroAbdominal { get; init; }
    public decimal? IMC { get; init; }
    public string? DiagnosticoNutricional { get; init; }
    public string? DiagnosticoTalla { get; init; }
    public string? TendenciaCrecimiento { get; init; }
    public decimal? Hemoglobina { get; init; }
    public decimal? HemoglobinaAjustada { get; init; }
    public string? DiagnosticoAnemia { get; init; }
    public string? SeveridadAnemia { get; init; }
    public bool SuplementoEntregado { get; init; }
    public string? TipoSuplemento { get; init; }
    public decimal? DosisSuplemento { get; init; }
    public int? NumeroSuplemento { get; init; }
    public string? Observaciones { get; init; }
    public bool VitaminaAEntregada { get; init; }
    public string? DosisVitaminaA { get; init; }
    public string? VacunasCorresponden { get; init; }
    public bool VacunasVerificadas { get; init; }
    public string? ResultadoVigilanciaDesarrollo { get; init; }
    public string? ResultadoTamizajeEDI { get; init; }
    public bool RequiereATD { get; init; }
    public DateTime? FechaProximoControl { get; init; }
    public string? MotivoProximoControl { get; init; }
    public string? UsuarioRegistro { get; init; }
    public string? Recomendaciones { get; init; }
    public string? EtiquetaSuplemento { get; init; }
    public string? EtiquetaVitaminaA { get; init; }

    public string Nombres { get; init; } = "";
    public string Apellidos { get; init; } = "";
    public string? TipoDocumento { get; init; }
    public string? Dni { get; init; }
    public string? HistoriaClinica { get; init; }
    public DateTime FechaNacimiento { get; init; }
    public string Sexo { get; init; } = "M";
    public string? Ipress { get; init; }
    public string? Microred { get; init; }
    public string? Red { get; init; }
}
