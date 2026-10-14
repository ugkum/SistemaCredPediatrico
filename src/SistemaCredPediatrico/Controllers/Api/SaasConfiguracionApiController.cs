using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/saas/configuracion")]
[Authorize(Roles = "SuperAdmin")]
public class SaasConfiguracionApiController : ControllerBase
{
    private readonly ISaasConfiguracionService _config;

    public SaasConfiguracionApiController(ISaasConfiguracionService config) => _config = config;

    [HttpGet]
    public async Task<IActionResult> Obtener()
    {
        try
        {
            return Ok(await _config.ObtenerParaAdminAsync());
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { error = "No se pudo cargar la configuración de pagos.", detalle = ex.Message });
        }
    }

    [HttpPut]
    public async Task<IActionResult> Guardar([FromBody] SaasConfiguracionPagoGuardarRequest req)
    {
        try
        {
            var vm = await _config.GuardarAsync(req);
            return Ok(new { ok = true, mensaje = "Configuración de pagos guardada.", configuracion = vm });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
