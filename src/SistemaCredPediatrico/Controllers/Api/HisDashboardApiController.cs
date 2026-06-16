using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/his/dashboard")]
[Authorize(Roles = "Informatica,JefeRed,JefeMicrored")]
public class HisDashboardApiController : ControllerBase
{
    private readonly IHisDashboardService _dashboardService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HisDashboardApiController(
        IHisDashboardService dashboardService,
        UserManager<ApplicationUser> userManager)
    {
        _dashboardService = dashboardService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Obtener()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        int? idIpress = user.IdIpress, idMicrored = user.IdMicrored, idRed = user.IdRed;
        if (rol == "JefeMicrored") idIpress = null;
        if (rol == "JefeRed") { idIpress = null; idMicrored = null; }

        try
        {
            var vm = await _dashboardService.ObtenerDashboardAsync(idIpress, idMicrored, idRed);
            return Ok(new
            {
                titulo = "Indicadores HIS",
                subtitulo = "Post-importación · seguimiento CRED",
                vm.PacientesImportados,
                vm.ControlesRealizados,
                vm.ControlesPendientes,
                vm.ControlesVencidos,
                vm.HemoglobinasRegistradas,
                vm.EstablecimientosMapeados,
                vm.EstablecimientosSinMapear,
                vm.CatalogoCpmsCargado,
                vm.CatalogoUpsCargado,
                pacientesRecientes = vm.PacientesRecientes.Select(p => new
                {
                    p.IdPaciente,
                    p.NombreCompleto,
                    p.Dni,
                    p.Ipress,
                    p.ControlesRealizados,
                    p.ControlesPendientes,
                    p.EdadMeses
                }),
                codigosFrecuentes = vm.CodigosFrecuentes.Select(c => new
                {
                    c.CodigoItem,
                    c.Descripcion,
                    c.Cantidad
                }),
                ultimaImportacion = vm.UltimaImportacion == null ? null : new
                {
                    vm.UltimaImportacion.IdImportacion,
                    vm.UltimaImportacion.Estado,
                    fechaInicio = vm.UltimaImportacion.FechaInicio.ToString("o"),
                    vm.UltimaImportacion.PacientesProcesados,
                    vm.UltimaImportacion.ControlesProcesados
                },
                acciones = new[]
                {
                    new { label = "Configurar mapeo", url = "/HisConfig/Mapeo", tono = "ghost" }
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al cargar indicadores: {ex.Message}" });
        }
    }
}
