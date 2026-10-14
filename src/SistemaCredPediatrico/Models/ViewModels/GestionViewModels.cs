namespace SistemaCredPediatrico.Models.ViewModels;

public class PaginaUsuariosVm
{
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int Total { get; set; }
    public int Activos { get; set; }
    public int Inactivos { get; set; }
    public List<UsuarioFilaVm> Items { get; set; } = new();
}

public class UsuarioFilaVm
{
    public string Id { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string Asignacion { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class PaginaRedesVm
{
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int Total { get; set; }
    public List<RedFilaVm> Items { get; set; } = new();
}

public class RedFilaVm
{
    public int IdRed { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Provincia { get; set; } = string.Empty;
    public string Distrito { get; set; } = string.Empty;
    public string Diresa { get; set; } = string.Empty;
    public int Microredes { get; set; }
}

public class PaginaMicroredesVm
{
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int Total { get; set; }
    public List<MicroredFilaVm> Items { get; set; } = new();
}

public class MicroredFilaVm
{
    public int IdMicrored { get; set; }
    public int IdRed { get; set; }
    public string NombreRed { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Ipress { get; set; }
}

public class PaginaIpressVm
{
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public int Total { get; set; }
    public List<IpressFilaVm> Items { get; set; } = new();
}

public class IpressFilaVm
{
    public int IdIpress { get; set; }
    public int IdMicrored { get; set; }
    public string NombreMicrored { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoRenipress { get; set; }
    public string? Direccion { get; set; }
}

public class EditarUsuarioVm
{
    public string Id { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }
    public string Asignacion { get; set; } = string.Empty;
}

public class CrearUsuarioApiRequest
{
    public string Dni { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }
    public string? DisaHis { get; set; }
    public string? RedHis { get; set; }
    public string? MicroRedHis { get; set; }
    public int? IdEstablecimientoHis { get; set; }
}

public class EditarUsuarioApiRequest
{
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? IdMicrored { get; set; }
    public int? IdIpress { get; set; }
    /// <summary>Solo SuperAdmin: cambiar rol (ej. corregir «Sin rol»).</summary>
    public string? Rol { get; set; }
    public bool? Activo { get; set; }
    public int? IdRed { get; set; }
    public string? DisaHis { get; set; }
    public string? RedHis { get; set; }
    public string? MicroRedHis { get; set; }
    public int? IdEstablecimientoHis { get; set; }
}
