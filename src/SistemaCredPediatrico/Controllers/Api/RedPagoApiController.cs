using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Culqi;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/saas/pagos")]
public class RedPagoApiController : ControllerBase
{
    private readonly IRedPagoService _pagos;
    private readonly UserManager<ApplicationUser> _userManager;

    public RedPagoApiController(IRedPagoService pagos, UserManager<ApplicationUser> userManager)
    {
        _pagos = pagos;
        _userManager = userManager;
    }

    [Authorize]
    [HttpGet("opciones")]
    public async Task<IActionResult> Opciones()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        return Ok(await _pagos.ObtenerOpcionesAsync(user, roles.FirstOrDefault()));
    }

    [Authorize(Roles = "JefeRed,Enterprise,Profesional")]
    [HttpGet("mis-pagos")]
    public async Task<IActionResult> MisPagos()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        if (user.IdWorkspace.HasValue)
            return Ok(await _pagos.ListarPorWorkspaceAsync(user.IdWorkspace.Value));
        if (user.IdRed == null) return BadRequest(new { error = "Sin red asignada." });
        return Ok(await _pagos.ListarPorRedAsync(user.IdRed.Value));
    }

    [Authorize(Roles = "JefeRed,Enterprise,Profesional")]
    [HttpPost("registrar-manual")]
    public async Task<IActionResult> RegistrarManual([FromBody] RegistrarPagoManualRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        try
        {
            var vm = await _pagos.RegistrarManualAsync(user, req);
            var msg = vm.Estado == "Completado"
                ? $"Pago confirmado. Licencia extendida {vm.Meses} mes(es)."
                : "Pago registrado. UGKUM INNOVA lo revisará y activará la licencia pronto.";
            return Ok(new { ok = true, mensaje = msg, pago = vm });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "JefeRed,Enterprise,Profesional")]
    [HttpPost("culqi/iniciar")]
    public async Task<IActionResult> CulqiIniciar([FromBody] CulqiIniciarRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        try
        {
            return Ok(await _pagos.IniciarCulqiAsync(user, req.Meses, req.UsarOrden));
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "JefeRed,Enterprise,Profesional")]
    [HttpPost("culqi/cargo")]
    public async Task<IActionResult> CulqiCargo([FromBody] CulqiCargoRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        try
        {
            var pago = await _pagos.ConfirmarCargoCulqiAsync(user, req);
            return Ok(new { ok = true, mensaje = $"Pago exitoso. Licencia extendida {pago.Meses} mes(es).", pago });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "JefeRed,Enterprise,Profesional")]
    [HttpPost("culqi/orden")]
    public async Task<IActionResult> CulqiOrden([FromBody] CulqiOrdenConfirmarRequest req)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        try
        {
            var pago = await _pagos.ConfirmarOrdenCulqiAsync(user, req);
            return Ok(new { ok = true, mensaje = $"Pago confirmado. Licencia extendida {pago.Meses} mes(es).", pago });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet("pendientes")]
    public async Task<IActionResult> Pendientes() =>
        Ok(await _pagos.ListarPendientesAsync());

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet("red/{idRed:int}")]
    public async Task<IActionResult> PorRed(int idRed) =>
        Ok(await _pagos.ListarPorRedAsync(idRed));

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("{idPago:int}/aprobar")]
    public async Task<IActionResult> Aprobar(int idPago, [FromBody] NotaPagoRequest? req)
    {
        try
        {
            var vm = await _pagos.AprobarAsync(idPago, req?.Notas);
            return Ok(new { ok = true, mensaje = $"Aprobado. Licencia extendida {vm.Meses} mes(es).", pago = vm });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("{idPago:int}/rechazar")]
    public async Task<IActionResult> Rechazar(int idPago, [FromBody] NotaPagoRequest? req)
    {
        try
        {
            var vm = await _pagos.RechazarAsync(idPago, req?.Notas);
            return Ok(new { ok = true, mensaje = "Pago rechazado.", pago = vm });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class NotaPagoRequest
    {
        public string? Notas { get; set; }
    }

    public class CulqiIniciarRequest
    {
        public int Meses { get; set; } = 1;
        public bool UsarOrden { get; set; }
    }
}
