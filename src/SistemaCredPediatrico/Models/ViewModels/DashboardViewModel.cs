namespace SistemaCredPediatrico.Models.ViewModels;

// ── SuperAdmin ────────────────────────────────────────
public class DashboardSuperAdminViewModel
{
    public int TotalRedes { get; set; }
    public int TotalMicroredes { get; set; }
    public int TotalIpress { get; set; }
    public int TotalPacientes { get; set; }
    public int TotalControlesEsteMes { get; set; }
    public int TotalUsuarios { get; set; }

    // Por red
    public List<EstadisticaRed> EstadisticasPorRed { get; set; } = new();
    // Tendencia mensual
    public List<TendenciaMes> TendenciaMensual { get; set; } = new();
}

public class EstadisticaRed
{
    public int IdRed { get; set; }
    public string NombreRed { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int PacientesConAnemia { get; set; }
    public int ControlesVencidos { get; set; }
}

// ── Jefe de Red ───────────────────────────────────────
public class DashboardJefeRedViewModel
{
    public string NombreRed { get; set; } = string.Empty;
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int PacientesConAnemia { get; set; }
    public int ControlesVencidos { get; set; }

    // Por microred
    public List<EstadisticaMicrored> PorMicrored { get; set; } = new();
    // Filtro seleccionado
    public int? FiltroMicroredId { get; set; }
    public int? FiltroIpressId { get; set; }
    public List<AlertaItem> Alertas { get; set; } = new();
}

public class EstadisticaMicrored
{
    public int IdMicrored { get; set; }
    public string NombreMicrored { get; set; } = string.Empty;
    public int TotalIpress { get; set; }
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int ControlesVencidos { get; set; }
    public int PacientesConAnemia { get; set; }
    public List<EstadisticaIpress> PorIpress { get; set; } = new();
}

public class EstadisticaIpress
{
    public int IdIpress { get; set; }
    public string NombreIpress { get; set; } = string.Empty;
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int ControlesVencidos { get; set; }
    public int PacientesConAnemia { get; set; }
    public string PersonalAsignado { get; set; } = string.Empty;
}

// ── Jefe de Microred ──────────────────────────────────
public class DashboardJefeMicroredViewModel
{
    public string NombreMicrored { get; set; } = string.Empty;
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int PacientesConAnemia { get; set; }
    public int ControlesVencidos { get; set; }

    public List<EstadisticaIpress> PorIpress { get; set; } = new();
    public List<EstadisticaPersonal> PorPersonal { get; set; } = new();
    public List<AlertaItem> Alertas { get; set; } = new();
    public int? FiltroIpressId { get; set; }
}

public class EstadisticaPersonal
{
    public string NombrePersonal { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string NombreIpress { get; set; } = string.Empty;
    public int ControlesEsteMes { get; set; }
    public int PacientesACargo { get; set; }
}

// ── Enfermero / Técnico ───────────────────────────────
public class DashboardEnfermeroViewModel
{
    public string NombreIpress { get; set; } = string.Empty;
    public int TotalPacientes { get; set; }
    public int ControlesEsteMes { get; set; }
    public int PacientesConAnemia { get; set; }
    public int ControlesVencidos { get; set; }
    public int ControlesHoy { get; set; }
    public int ControlesProximos7Dias { get; set; }

    // Distribuciones para gráficos
    public Dictionary<string, int> PorSexo { get; set; } = new();
    public Dictionary<string, int> PorGrupoEdad { get; set; } = new();
    public Dictionary<string, int> PorEstadoAnemia { get; set; } = new();
    public Dictionary<string, int> TendenciaSemanal { get; set; } = new();

    // Alertas detalladas
    public List<AlertaItem> ControlesVencidosLista { get; set; } = new();
    public List<AlertaItem> ControlesProximosLista { get; set; } = new();
    public List<AlertaItem> AnemiaActivaLista { get; set; } = new();
    public List<AlertaItem> SuplementoPendienteLista { get; set; } = new();
    public List<TendenciaMes> TendenciaMensual { get; set; } = new();
    public List<ControlRecienteItem> ControlesRecientes { get; set; } = new();
}

public class ControlRecienteItem
{
    public int IdPaciente { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public DateTime FechaControl { get; set; }
    public string GrupoEdad { get; set; } = string.Empty;
    public int NumeroControl { get; set; }
}

// ── Compartidos ───────────────────────────────────────
public class TendenciaMes
{
    public string Mes { get; set; } = string.Empty;
    public int Controles { get; set; }
    public int PacientesNuevos { get; set; }
}

public class AlertaItem
{
    public int IdPaciente { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public string Badge { get; set; } = "secondary";
    public DateTime? Fecha { get; set; }
    public int? DiasVencido { get; set; }
    public int? DiasRestantes { get; set; }
}