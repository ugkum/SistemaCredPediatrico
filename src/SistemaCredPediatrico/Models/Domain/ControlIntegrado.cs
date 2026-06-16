using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain;

public class ControlIntegrado
{
    [Key]
    public int IdControl { get; set; }
    public int IdPaciente { get; set; }

    public long? HisIdCita { get; set; }

    [StringLength(20)]
    public string? HisCodigoItem { get; set; }

    public bool ImportadoHis { get; set; }

    // ── Datos del control ─────────────────────────────────
    public DateTime FechaControl { get; set; } = DateTime.Today;
    public int NumeroControl { get; set; }
    public string GrupoEdad { get; set; } = string.Empty;
    public int EdadDias { get; set; }
    public int EdadMeses { get; set; }
    public bool Realizado { get; set; } = false;

    // ── Antropometría (OBLIGATORIO en cada control) ───────
    [Column(TypeName = "decimal(5,2)")]
    public decimal? Peso { get; set; }         // kg
    [Column(TypeName = "decimal(5,2)")]
    public decimal? Talla { get; set; }        // cm
    [Column(TypeName = "decimal(5,2)")]
    public decimal? PerimetroCefalico { get; set; } // cm (0-3 años)
    [Column(TypeName = "decimal(5,2)")]
    public decimal? PerimetroAbdominal { get; set; } // cm (5+ años)

    // ── Indicadores calculados ────────────────────────────
    [Column(TypeName = "decimal(5,2)")]
    public decimal? IMC { get; set; }
    public string? DiagnosticoNutricional { get; set; }  // Normal, Desnutrición, etc.
    public string? DiagnosticoTalla { get; set; }         // Normal, Talla baja, etc.
    public string? TendenciaCrecimiento { get; set; }     // Adecuado, Inadecuado

    // ── Hemoglobina (según normativa por edad) ────────────
    public bool RequiereHemoglobina { get; set; } = false;
    [Column(TypeName = "decimal(4,1)")]
    public decimal? Hemoglobina { get; set; }
    public int? AltitudMsnm { get; set; }
    [Column(TypeName = "decimal(4,1)")]
    public decimal? HemoglobinaAjustada { get; set; }
    public string? DiagnosticoAnemia { get; set; }
    public string? SeveridadAnemia { get; set; }

    // ── Suplementación (calculada automáticamente) ────────
    public bool RequiereSuplementacion { get; set; } = false;
    public string? TipoSuplemento { get; set; }     // POLIMALTOSADO, SULFATO_FERROSO
    public string? TipoProtocolo { get; set; }      // PREVENTIVO, TRATAMIENTO, PREMATURO
    [Column(TypeName = "decimal(5,2)")]
    public decimal? DosisSuplemento { get; set; }   // mg calculados
    public int? NumeroSuplemento { get; set; }
    public bool SuplementoEntregado { get; set; } = false;

    // ── Vitamina A ────────────────────────────────────────
    public bool RequiereVitaminaA { get; set; } = false;
    public bool VitaminaAEntregada { get; set; } = false;
    public string? DosisVitaminaA { get; set; }     // COQUITO: VA1 o VA2 (99199.27)

    // ── Vacunación ────────────────────────────────────────
    public string? VacunasCorresponden { get; set; } // listado según edad
    public bool VacunasVerificadas { get; set; } = false;

    // ── Desarrollo ────────────────────────────────────────
    public string? ResultadoVigilanciaDesarrollo { get; set; } // Normal, Hallazgo
    public string? ResultadoTamizajeEDI { get; set; }         // Verde, Amarillo, Rojo
    public bool RequiereATD { get; set; } = false;

    // ── Próximo control programado ────────────────────────
    public DateTime? FechaProximoControl { get; set; }
    public string? MotivoProximoControl { get; set; }

    // ── Auditoría ─────────────────────────────────────────
    public string? Observaciones { get; set; }
    public string? Recomendaciones { get; set; }
    public string? UsuarioRegistro { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    // Navegación
    public Paciente? Paciente { get; set; }

    // ── Propiedades calculadas (no en BD) ─────────────────
    [NotMapped]
    public bool EstaVencido => FechaProximoControl.HasValue &&
                               FechaProximoControl.Value < DateTime.Today &&
                               !Realizado;
    [NotMapped]
    public bool EstaProximo => FechaProximoControl.HasValue &&
                               FechaProximoControl.Value >= DateTime.Today &&
                               FechaProximoControl.Value <= DateTime.Today.AddDays(7) &&
                               !Realizado;
    [NotMapped]
    public string BadgeEstado => EstaVencido ? "danger" :
                                 EstaProximo ? "warning" :
                                 Realizado   ? "success" : "secondary";
}