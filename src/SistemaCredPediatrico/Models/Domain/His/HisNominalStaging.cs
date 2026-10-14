using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaCredPediatrico.Models.Domain.His;

public class HisNominalStaging
{
    [Key]
    public long Id { get; set; }

    public int IdImportacion { get; set; }
    public long IdCita { get; set; }
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int Dia { get; set; }
    public DateTime FechaAtencion { get; set; }

    [StringLength(20)]
    public string IdUps { get; set; } = string.Empty;

    public int IdEstablecimiento { get; set; }
    public long IdPacienteHis { get; set; }
    public long IdPersonalHis { get; set; }
    public long IdRegistradorHis { get; set; }

    public int EdadReg { get; set; }

    [StringLength(1)]
    public string TipoEdad { get; set; } = "M";

    public int AnioActualPaciente { get; set; }
    public int MesActualPaciente { get; set; }
    public int DiaActualPaciente { get; set; }

    [StringLength(20)]
    public string CodigoItem { get; set; } = string.Empty;

    [StringLength(10)]
    public string? ValorLab { get; set; }

    [StringLength(5)]
    public string? TipoDiagnostico { get; set; }

    public int IdCorrelativo { get; set; }

    [StringLength(20)]
    public string? CodigoLote { get; set; }

    public int? NumeroPagina { get; set; }
    public int? NumeroRegistro { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Peso { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Talla { get; set; }

    [Column(TypeName = "decimal(4,1)")]
    public decimal? Hemoglobina { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? PerimetroCefalico { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? PerimetroAbdominal { get; set; }

    public int? IdDosis { get; set; }

    [StringLength(20)]
    public string? Renipress { get; set; }

    public DateTime? FechaResultadoHb { get; set; }
    public DateTime? FechaRegistro { get; set; }

    [StringLength(50)]
    public string? CondicionGestante { get; set; }

    public bool Procesado { get; set; }

    /// <summary>Null = carga enterprise (red/IPRESS). Con valor = workspace Profesional.</summary>
    public int? IdWorkspace { get; set; }
}
