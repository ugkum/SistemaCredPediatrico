using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain;

/// <summary>
/// Una atención = Id_Cita con Id_Correlativo = 1 (cabecera nominal HIS).
/// </summary>
public class AtencionProduccion
{
    [Key]
    public int Id { get; set; }

    public long HisIdCita { get; set; }
    public DateTime FechaAtencion { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int Dia { get; set; }
    public int SemanaAnio { get; set; }

    public long IdPersonalHis { get; set; }
    public long IdRegistradorHis { get; set; }
    public long IdPacienteHis { get; set; }
    public int? IdPaciente { get; set; }
    public int IdEstablecimientoHis { get; set; }

    public int? IdIpress { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdRed { get; set; }

    [StringLength(1)]
    public string Sexo { get; set; } = "M";

    public int IdTipoDocumento { get; set; }
    public int? IdEtnia { get; set; }

    [StringLength(250)]
    public string? NombrePersonal { get; set; }

    [StringLength(250)]
    public string? NombreRegistrador { get; set; }

    /// <summary>Hora en que se digitó en HIS (turnos registrador).</summary>
    public DateTime? FechaRegistro { get; set; }

    [StringLength(250)]
    public string? NombreIpress { get; set; }

    [StringLength(250)]
    public string? NombreMicrored { get; set; }

    public DateTime FechaSincronizacion { get; set; } = DateTime.Now;
}
