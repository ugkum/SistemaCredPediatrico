using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.IndicadoresBucal;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/indicadores-bucal")]
[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico,Informatica,SuperAdmin")]
public class IndicadoresBucalApiController : ControllerBase
{
    private readonly IIndicadoresBucalService _service;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndicadoresBucalApiController(
        IIndicadoresBucalService service,
        UserManager<ApplicationUser> userManager)
    {
        _service = service;
        _userManager = userManager;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(
        int? anio = null,
        int? mes = null,
        int? filtroMicro = null,
        int? filtroIpress = null,
        string? agrupar = null)
    {
        try
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);
            var rol = roles.FirstOrDefault() ?? "";

            var y = anio ?? DateTime.Today.Year;
            if (mes is < 1 or > 12) mes = null;

            var alcance = HisAlcanceFactory.DesdeUsuario(user, rol);
            var vm = await _service.ObtenerDashboardAsync(alcance, rol, y, mes, filtroMicro, filtroIpress, agrupar);
            return Ok(Serializar(vm));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message, detalle = ex.InnerException?.Message });
        }
    }

    private static object Serializar(IndicadoresBucalDashboardVm vm) => new
    {
        titulo = vm.Titulo,
        subtitulo = vm.Subtitulo,
        rol = vm.Rol,
        anio = vm.Anio,
        mes = vm.Mes,
        agrupar = vm.Agrupar,
        tieneMetasConfiguradas = vm.TieneMetasConfiguradas,
        graficos = vm.Graficos.Select(g => new
        {
            id = g.Id,
            titulo = g.Titulo,
            modo = g.Modo,
            categorias = g.Categorias.Select(c => new
            {
                clave = c.Clave,
                etiqueta = c.Etiqueta,
                primera = c.Primera,
                segunda = c.Segunda,
                pct = c.Pct,
                metaPlanificada = c.MetaPlanificada,
                pctMeta = c.PctMeta
            })
        }),
        filtros = new
        {
            mostrarMicrored = vm.Filtros.MostrarMicrored,
            mostrarIpress = vm.Filtros.MostrarIpress,
            agrupacionesPermitidas = vm.Filtros.AgrupacionesPermitidas,
            microredes = vm.Filtros.Microredes.Select(m => new { id = m.Id, nombre = m.Nombre }),
            ipress = vm.Filtros.Ipress.Select(i => new { id = i.Id, nombre = i.Nombre })
        }
    };
}
