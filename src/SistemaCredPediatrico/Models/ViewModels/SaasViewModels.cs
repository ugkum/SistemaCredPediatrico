namespace SistemaCredPediatrico.Models.ViewModels;

public class RedLicenciaVm
{
    public int IdRed { get; set; }
    public string NombreRed { get; set; } = "";
    public string Region { get; set; } = "";
    public string Plan { get; set; } = "";
    public string Estado { get; set; } = "";
    public bool EsGratis { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public decimal MontoMensual { get; set; }
    public string Moneda { get; set; } = "PEN";
    public string? Notas { get; set; }
    public int? DiasRestantes { get; set; }
    public int Usuarios { get; set; }
    public int Microredes { get; set; }
    public int Ipress { get; set; }
    public int Pacientes { get; set; }
}

public class RedLicenciaGuardarRequest
{
    public string Plan { get; set; } = "Basico";
    public string Estado { get; set; } = "Activo";
    public bool EsGratis { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public decimal MontoMensual { get; set; }
    public string Moneda { get; set; } = "PEN";
    public string? Notas { get; set; }
}

public class LicenciaAccesoVm
{
    public bool PuedeAcceder { get; set; } = true;
    public bool EsSuperAdmin { get; set; }
    public bool EsResponsablePago { get; set; }
    /// <summary>JefeRed con licencia vencida/suspendida — debe ir a pantalla de pago.</summary>
    public bool RequiereRenovacion { get; set; }
    public int? IdRed { get; set; }
    public string? NombreRed { get; set; }
    public string? Plan { get; set; }
    public string? Estado { get; set; }
    public bool EsGratis { get; set; }
    public decimal? MontoMensual { get; set; }
    public int? DiasRestantes { get; set; }
    public string? NivelBanner { get; set; }
    public string? MensajeBanner { get; set; }
    public string? MensajeBloqueo { get; set; }
}

public class PagoOpcionesVm
{
    public bool PuedePagar { get; set; }
    public int? IdRed { get; set; }
    public int? IdWorkspace { get; set; }
    public decimal MontoMensual { get; set; }
    public string Moneda { get; set; } = "PEN";
    public string? Plan { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool ManualHabilitado { get; set; }
    public bool CulqiHabilitado { get; set; }
    public string? CulqiPublicKey { get; set; }
    public string? NumeroYape { get; set; }
    public string? NumeroPlin { get; set; }
    public string? TitularCuenta { get; set; }
    public string? InstruccionesManual { get; set; }
    public string? InstruccionesCliente { get; set; }
    public string? RazonSocial { get; set; }
    public string? Mensaje { get; set; }
}

public class RegistrarPagoManualRequest
{
    public string Metodo { get; set; } = "ManualYape";
    public string ReferenciaOperacion { get; set; } = "";
    public int Meses { get; set; } = 1;
    public decimal? Monto { get; set; }
    public string? Notas { get; set; }
}

public class RedPagoVm
{
    public int Id { get; set; }
    public int? IdRed { get; set; }
    public int? IdWorkspace { get; set; }
    public string NombreRed { get; set; } = "";
    public decimal Monto { get; set; }
    public string Moneda { get; set; } = "PEN";
    public int Meses { get; set; }
    public string Metodo { get; set; } = "";
    public string Estado { get; set; } = "";
    public string? ReferenciaOperacion { get; set; }
    public string? IdPasarela { get; set; }
    public string? Notas { get; set; }
    public DateTime FechaRegistro { get; set; }
    public DateTime? FechaProcesado { get; set; }
}

public class SaasConfiguracionPagoVm
{
    public string? Ruc { get; set; }
    public string? RazonSocial { get; set; }
    public string? TitularCuenta { get; set; }
    public string Banco { get; set; } = "BCP";
    public string? NumeroCuenta { get; set; }
    public string? Cci { get; set; }
    public string? EmailComprobante { get; set; }
    public bool ManualHabilitado { get; set; }
    public string? NumeroYape { get; set; }
    public string? NumeroPlin { get; set; }
    public bool AutoAprobarManual { get; set; }
    public bool CulqiHabilitado { get; set; }
    public string? CulqiPublicKey { get; set; }
    public string? CulqiSecretKeyEnmascarada { get; set; }
    public bool TieneCulqiSecretKey { get; set; }
    public string? InstruccionesCliente { get; set; }
    public DateTime? FechaActualizacion { get; set; }
    public bool CulqiListo { get; set; }
    public bool ManualListo { get; set; }
    /// <summary>Aviso cuando la BD SaaS aún no está lista (migraciones pendientes).</summary>
    public string? Aviso { get; set; }
    public bool SoloLecturaFallback { get; set; }
}

public class SaasConfiguracionPagoGuardarRequest
{
    public string? Ruc { get; set; }
    public string? RazonSocial { get; set; }
    public string? TitularCuenta { get; set; }
    public string? Banco { get; set; }
    public string? NumeroCuenta { get; set; }
    public string? Cci { get; set; }
    public string? EmailComprobante { get; set; }
    public bool ManualHabilitado { get; set; } = true;
    public string? NumeroYape { get; set; }
    public string? NumeroPlin { get; set; }
    public bool AutoAprobarManual { get; set; }
    public bool CulqiHabilitado { get; set; }
    public string? CulqiPublicKey { get; set; }
    public string? CulqiSecretKey { get; set; }
    public string? InstruccionesCliente { get; set; }
}
