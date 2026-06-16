using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/cred/dashboard")]
[Authorize]
public class CredDashboardApiController : ControllerBase
{
    private readonly IEstadisticaService _estadistica;
    private readonly UserManager<ApplicationUser> _userManager;

    public CredDashboardApiController(
        IEstadisticaService estadistica,
        UserManager<ApplicationUser> userManager)
    {
        _estadistica = estadistica;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(int? filtroMicro = null, int? filtroIpress = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        if (rol == "Informatica")
            return Ok(new { redirect = "/HisGestion" });

        try
        {
            var data = await _estadistica.ObtenerDashboardApiAsync(user, rol, filtroMicro, filtroIpress);
            return Ok(data);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al cargar panel: {ex.Message}" });
        }
    }
}
