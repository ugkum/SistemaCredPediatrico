using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/saas")]
public class RedLicenciaApiController : ControllerBase
{
    private readonly IRedLicenciaService _licencias;
    private readonly UserManager<ApplicationUser> _userManager;

    public RedLicenciaApiController(
        IRedLicenciaService licencias,
        UserManager<ApplicationUser> userManager)
    {
        _licencias = licencias;
        _userManager = userManager;
    }

    [Authorize]
    [HttpGet("licencia/mi-red")]
    public async Task<IActionResult> MiRed()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var acceso = await _licencias.EvaluarAccesoAsync(user, roles.FirstOrDefault());
        return Ok(acceso);
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet("licencias")]
    public async Task<IActionResult> Listar([FromQuery] string? q) =>
        Ok(await _licencias.ListarAsync(q));

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet("licencias/{idRed:int}")]
    public async Task<IActionResult> Obtener(int idRed)
    {
        var vm = await _licencias.ObtenerAsync(idRed);
        return vm == null ? NotFound() : Ok(vm);
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPut("licencias/{idRed:int}")]
    public async Task<IActionResult> Guardar(int idRed, [FromBody] RedLicenciaGuardarRequest req)
    {
        try
        {
            await _licencias.GuardarAsync(idRed, req);
            return Ok(new { ok = true, mensaje = "Licencia actualizada." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("licencias/{idRed:int}/extender")]
    public async Task<IActionResult> Extender(int idRed, [FromBody] ExtenderLicenciaRequest req)
    {
        try
        {
            var sub = await _licencias.ExtenderMesesAsync(idRed, req.Meses);
            return Ok(new { ok = true, mensaje = $"Vigencia hasta {sub.FechaFin:dd/MM/yyyy}.", fechaFin = sub.FechaFin });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost("licencias/{idRed:int}/suspender")]
    public async Task<IActionResult> Suspender(int idRed, [FromBody] SuspenderLicenciaRequest req)
    {
        var sub = await _licencias.CambiarSuspensionAsync(idRed, req.Suspendido);
        return Ok(new
        {
            ok = true,
            mensaje = req.Suspendido ? "Red suspendida." : "Red reactivada.",
            estado = sub.Estado
        });
    }

    public class ExtenderLicenciaRequest
    {
        public int Meses { get; set; } = 1;
    }

    public class SuspenderLicenciaRequest
    {
        public bool Suspendido { get; set; }
    }
}
