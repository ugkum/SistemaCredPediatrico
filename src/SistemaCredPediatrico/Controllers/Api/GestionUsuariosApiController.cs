using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/gestion/usuarios")]
[Authorize(Roles = "SuperAdmin,JefeRed,JefeMicrored")]
public class GestionUsuariosApiController : ControllerBase
{
    private readonly IUsuarioService _usuarioService;
    private readonly IOrganizacionService _orgService;
    private readonly IHisOrganizacionMaestroService _orgMaestroService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public GestionUsuariosApiController(
        IUsuarioService usuarioService,
        IOrganizacionService orgService,
        IHisOrganizacionMaestroService orgMaestroService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _usuarioService = usuarioService;
        _orgService = orgService;
        _orgMaestroService = orgMaestroService;
        _userManager = userManager;
        _env = env;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        return Ok(new
        {
            rol,
            puedeCrear = rol is "SuperAdmin" or "JefeRed" or "JefeMicrored",
            urlCrear = "/Usuario/Crear"
        });
    }

    [HttpGet("crear/contexto")]
    public async Task<IActionResult> CrearContexto()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        var rolesDisponibles = rol switch
        {
            "SuperAdmin" => new[] { "Informatica", "Enterprise", "JefeRed", "ConsultaUgel" },
            "JefeRed" => new[] { "JefeMicrored", "ConsultaUgel" },
            "JefeMicrored" => new[] { "Enfermero", "Tecnico" },
            _ => Array.Empty<string>()
        };

        var usarMaestroHis = rol == "SuperAdmin";
        var disasHis = usarMaestroHis ? await _orgMaestroService.ListarDisasAsync() : new List<string>();

        object? microredes = null;
        object? ipress = null;
        if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var micros = await _orgService.ListarMicroredesAsync(user.IdRed.Value);
            microredes = micros.Select(m => new { id = m.IdMicrored, nombre = m.Nombre });
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var lista = await _orgService.ListarIpressAsync(user.IdMicrored.Value);
            ipress = lista.Select(i => new { id = i.IdIpress, nombre = i.Nombre });
        }

        return Ok(new
        {
            rolCreador = rol,
            rolesDisponibles,
            usarMaestroHis,
            disasHis,
            microredes,
            ipress
        });
    }

    [HttpGet("his/disas")]
    public async Task<IActionResult> HisDisas() =>
        Ok(await _orgMaestroService.ListarDisasAsync());

    [HttpGet("his/redes")]
    public async Task<IActionResult> HisRedes(string? disa) =>
        Ok(await _orgMaestroService.ListarRedesHisAsync(disa));

    [HttpGet("his/microredes")]
    public async Task<IActionResult> HisMicroredes(string? disa, string? red) =>
        Ok(await _orgMaestroService.ListarMicroredesHisAsync(disa, red));

    [HttpGet("his/establecimientos")]
    public async Task<IActionResult> HisEstablecimientos(string? disa, string? red, string? microRed)
    {
        var lista = await _orgMaestroService.ListarEstablecimientosHisAsync(disa, red, microRed);
        return Ok(lista.Select(e => new
        {
            idEstablecimientoHis = e.IdEstablecimientoHis,
            nombre = e.Nombre,
            renipress = e.Renipress
        }));
    }

    [HttpGet("his/resolver")]
    public async Task<IActionResult> HisResolver(
        string? disa, string? red, string? microRed, int? idEstablecimientoHis)
    {
        var (idRed, idMicro, idIpress) = await _orgMaestroService.AsegurarYResolverAsync(
            disa, red, microRed, idEstablecimientoHis);
        return Ok(new { idRed, idMicrored = idMicro, idIpress });
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        int pagina = 1, int tamano = 15, string? q = null, string? rol = null, bool? activo = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rolActual = roles.FirstOrDefault() ?? "";

        try
        {
            var data = await _usuarioService.ListarUsuariosPaginadoAsync(
                rolActual, user.Id, pagina, tamano, q, rol, activo);
            return Ok(data);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(string id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        var vm = await _usuarioService.ObtenerParaEdicionAsync(id, rol, user.Id);
        if (vm == null) return NotFound(new { error = "Usuario no encontrado o sin permiso." });

        object? microredes = null;
        object? ipress = null;
        object? redes = null;
        string[]? rolesDisponibles = null;
        bool? usarMaestroHis = null;
        IReadOnlyList<string>? disasHis = null;

        if (rol == "SuperAdmin")
        {
            rolesDisponibles =
            [
                "Informatica", "JefeRed", "JefeMicrored", "Enfermero", "Tecnico", "ConsultaUgel"
            ];
            usarMaestroHis = true;
            disasHis = await _orgMaestroService.ListarDisasAsync();
            var listaRedes = await _orgService.ListarRedesAsync();
            redes = listaRedes.Select(r => new { id = r.IdRed, nombre = r.Nombre, region = r.Region });
            if (vm.IdRed.HasValue)
            {
                var micros = await _orgService.ListarMicroredesAsync(vm.IdRed.Value);
                microredes = micros.Select(m => new { id = m.IdMicrored, nombre = m.Nombre });
            }
            if (vm.IdMicrored.HasValue)
            {
                var lista = await _orgService.ListarIpressAsync(vm.IdMicrored.Value);
                ipress = lista.Select(i => new { id = i.IdIpress, nombre = i.Nombre });
            }
        }
        else if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var micros = await _orgService.ListarMicroredesAsync(user.IdRed.Value);
            microredes = micros.Select(m => new { id = m.IdMicrored, nombre = m.Nombre });
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var lista = await _orgService.ListarIpressAsync(user.IdMicrored.Value);
            ipress = lista.Select(i => new { id = i.IdIpress, nombre = i.Nombre });
        }

        return Ok(new
        {
            usuario = vm,
            rolEditor = rol,
            rolesDisponibles,
            usarMaestroHis,
            disasHis,
            redes,
            microredes,
            ipress
        });
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioApiRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        var vm = new CrearUsuarioViewModel
        {
            Dni = req.Dni?.Trim() ?? "",
            Nombre = req.Nombre?.Trim() ?? "",
            Apellido = req.Apellido?.Trim() ?? "",
            Email = req.Email?.Trim() ?? "",
            Rol = req.Rol ?? "",
            IdRed = req.IdRed,
            IdMicrored = req.IdMicrored,
            IdIpress = req.IdIpress,
            DisaHis = req.DisaHis,
            RedHis = req.RedHis,
            MicroRedHis = req.MicroRedHis,
            IdEstablecimientoHis = req.IdEstablecimientoHis
        };

        if (string.IsNullOrWhiteSpace(vm.Dni) || vm.Dni.Length != 8 || !vm.Dni.All(char.IsDigit))
            return BadRequest(new { error = "DNI debe tener 8 dígitos numéricos." });
        if (string.IsNullOrWhiteSpace(vm.Nombre) || string.IsNullOrWhiteSpace(vm.Apellido))
            return BadRequest(new { error = "Nombre y apellido son obligatorios." });
        if (string.IsNullOrWhiteSpace(vm.Email))
            return BadRequest(new { error = "Correo obligatorio." });
        if (string.IsNullOrWhiteSpace(vm.Rol))
            return BadRequest(new { error = "Seleccione un rol." });

        if (rol == "SuperAdmin" && !string.IsNullOrWhiteSpace(vm.RedHis))
        {
            var (idRed, idMicro, idIpress) = await _orgMaestroService.AsegurarYResolverAsync(
                vm.DisaHis, vm.RedHis, vm.MicroRedHis, vm.IdEstablecimientoHis);

            if (vm.Rol is "Informatica" or "JefeRed")
            {
                if (!idRed.HasValue)
                    return BadRequest(new { error = "Seleccione zona y Red del catálogo HIS." });
                vm.IdRed = idRed;
            }
        }

        if (rol == "JefeRed" && !vm.IdMicrored.HasValue)
            return BadRequest(new { error = "Seleccione una microred." });
        if (rol == "JefeMicrored" && !vm.IdIpress.HasValue)
            return BadRequest(new { error = "Seleccione una IPRESS." });

        var resultado = await _usuarioService.CrearUsuarioAsync(vm, rol, user.Id);
        if (!resultado.Ok) return BadRequest(new { error = resultado.Error });

        return Ok(new
        {
            ok = true,
            mensaje = $"Usuario {vm.Nombre} {vm.Apellido} creado.",
            correoEnviado = resultado.CorreoEnviado,
            avisoCorreo = resultado.AvisoCorreo,
            passwordTemporal = _env.IsDevelopment() && !resultado.CorreoEnviado
                ? resultado.PasswordTemporal
                : null
        });
    }

    [HttpPost("{id}/restablecer-clave")]
    public async Task<IActionResult> RestablecerClave(string id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        var resultado = await _usuarioService.RestablecerClaveAsync(id, rol, user.Id);
        if (!resultado.Ok) return BadRequest(new { error = resultado.Error });

        return Ok(new
        {
            ok = true,
            mensaje = "Clave restablecida.",
            correoEnviado = resultado.CorreoEnviado,
            avisoCorreo = resultado.AvisoCorreo,
            passwordTemporal = _env.IsDevelopment() && !resultado.CorreoEnviado
                ? resultado.PasswordTemporal
                : null
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(string id, [FromBody] EditarUsuarioApiRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        if (rol == "SuperAdmin" && !string.IsNullOrWhiteSpace(req.RedHis))
        {
            var (idRed, idMicro, idIpress) = await _orgMaestroService.AsegurarYResolverAsync(
                req.DisaHis, req.RedHis, req.MicroRedHis, req.IdEstablecimientoHis);

            if (idRed.HasValue) req.IdRed = idRed;
            if (idMicro.HasValue) req.IdMicrored = idMicro;
            if (idIpress.HasValue) req.IdIpress = idIpress;
        }

        if (rol == "SuperAdmin" && !string.IsNullOrWhiteSpace(req.Rol))
        {
            if (req.Rol is "Informatica" or "JefeRed" or "ConsultaUgel" && !req.IdRed.HasValue
                && string.IsNullOrWhiteSpace(req.RedHis))
                return BadRequest(new { error = "Asigne red (catálogo o selector)." });
            if (req.Rol == "JefeMicrored" && !req.IdMicrored.HasValue && string.IsNullOrWhiteSpace(req.MicroRedHis))
                return BadRequest(new { error = "Asigne microred." });
            if (req.Rol is "Enfermero" or "Tecnico" && !req.IdIpress.HasValue && !req.IdEstablecimientoHis.HasValue)
                return BadRequest(new { error = "Asigne IPRESS." });
        }

        var (ok, error) = await _usuarioService.ActualizarUsuarioAsync(id, req, rol, user.Id);
        if (!ok) return BadRequest(new { error });
        return Ok(new { ok = true, mensaje = "Usuario actualizado." });
    }

    [HttpPost("{id}/activo")]
    public async Task<IActionResult> CambiarActivo(string id, [FromBody] CambiarActivoRequest body)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        if (!await _usuarioService.PuedeGestionarAsync(id, rol, user.Id))
            return BadRequest(new { error = "Sin permiso." });

        var ok = await _usuarioService.ActivarDesactivarAsync(id, body.Activo);
        if (!ok) return BadRequest(new { error = "No se pudo cambiar el estado." });
        return Ok(new { ok = true, mensaje = body.Activo ? "Usuario activado." : "Usuario desactivado." });
    }

    public class CambiarActivoRequest
    {
        public bool Activo { get; set; }
    }
}
