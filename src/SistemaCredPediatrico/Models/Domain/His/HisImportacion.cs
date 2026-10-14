using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisImportacion
{
    [Key]
    public int IdImportacion { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.Now;
    public DateTime? FechaFin { get; set; }

    [StringLength(50)]
    public string Estado { get; set; } = "Pendiente"; // Pendiente, Cargando, Procesando, Completado, Error

    [StringLength(150)]
    public string? UsuarioImportacion { get; set; }

    public int PacientesCargados { get; set; }
    public int PersonalCargado { get; set; }
    public int RegistradoresCargados { get; set; }
    public int NominalCargado { get; set; }

    public int PacientesProcesados { get; set; }
    public int ControlesProcesados { get; set; }
    public int HemoglobinasProcesadas { get; set; }
    public int VacunasProcesadas { get; set; }
    public int SuplementosProcesados { get; set; }
    public int RegistrosOmitidos { get; set; }

    public string? MensajeError { get; set; }
    public string? DetalleLog { get; set; }

    public int ProgresoPorcentaje { get; set; }
    [StringLength(100)]
    public string? FaseActual { get; set; }

    /// <summary>MaestroPaciente, MaestroPersonal, MaestroRegistrador, Nominal, Completa</summary>
    [StringLength(30)]
    public string? TipoCarga { get; set; }

    public long FilasTotales { get; set; }
    public long FilasProcesadas { get; set; }

    /// <summary>Si tiene valor, la carga pertenece a un workspace Profesional (no compartida con la red).</summary>
    public int? IdWorkspace { get; set; }
}

