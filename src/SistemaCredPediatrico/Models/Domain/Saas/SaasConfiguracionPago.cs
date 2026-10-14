using System.ComponentModel.DataAnnotations;

namespace SistemaCredPediatrico.Models.Domain.Saas;

/// <summary>Configuración global de cobro SaaS UGKUM INNOVA (fila única Id=1).</summary>
public class SaasConfiguracionPago
{
    public const int SingletonId = 1;

    [Key]
    public int Id { get; set; }

    // ── Datos del emisor (para recibir pagos / facturación) ──
    [StringLength(11)]
    public string? Ruc { get; set; }

    [StringLength(200)]
    public string? RazonSocial { get; set; }

    [StringLength(120)]
    public string? TitularCuenta { get; set; }

    [StringLength(20)]
    public string Banco { get; set; } = "BCP";

    [StringLength(30)]
    public string? NumeroCuenta { get; set; }

    [StringLength(25)]
    public string? Cci { get; set; }

    [StringLength(120)]
    public string? EmailComprobante { get; set; }

    // ── Cobro manual Yape / Plin ──
    public bool ManualHabilitado { get; set; } = true;

    [StringLength(15)]
    public string? NumeroYape { get; set; }

    [StringLength(15)]
    public string? NumeroPlin { get; set; }

    public bool AutoAprobarManual { get; set; }

    // ── Pasarela Culqi (pago al instante) ──
    public bool CulqiHabilitado { get; set; }

    [StringLength(80)]
    public string? CulqiPublicKey { get; set; }

    [StringLength(80)]
    public string? CulqiSecretKey { get; set; }

    /// <summary>Texto libre visible al Jefe de Red en pantalla de pago.</summary>
    [StringLength(1000)]
    public string? InstruccionesCliente { get; set; }

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;
}
