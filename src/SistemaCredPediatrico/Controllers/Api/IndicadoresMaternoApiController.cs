using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.IndicadoresMaterno;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/indicadores-materno")]
[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico,Informatica,SuperAdmin")]
public class IndicadoresMaternoApiController : ControllerBase
{
    private readonly IIndicadoresMaternoService _service;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndicadoresMaternoApiController(
        IIndicadoresMaternoService service,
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

    private static object Serializar(IndicadoresMaternoDashboardVm vm) => new
    {
        titulo = vm.Titulo,
        subtitulo = vm.Subtitulo,
        rol = vm.Rol,
        anio = vm.Anio,
        mes = vm.Mes,
        agrupar = vm.Agrupar,
        resumen = new
        {
            gestanteCaptada = vm.Resumen.GestanteCaptada,
            gestanteControlada = vm.Resumen.GestanteControlada,
            gestanteSuplementada = vm.Resumen.GestanteSuplementada,
            gestanteITrimestre = vm.Resumen.GestanteITrimestre,
            adolescente = vm.Resumen.Adolescente,
            partoInstitucional = vm.Resumen.PartoInstitucional,
            pctControladas = vm.Resumen.PctControladas,
            pctSuplementadas = vm.Resumen.PctSuplementadas,
            pctITrimestre = vm.Resumen.PctITrimestre,
            pctAdolescentes = vm.Resumen.PctAdolescentes,
            pctPartoInst = vm.Resumen.PctPartoInst
        },
        filas = vm.Filas.Select(f => new
        {
            clave = f.Clave,
            etiqueta = f.Etiqueta,
            mes = f.Mes,
            microRed = f.MicroRed,
            nombreEstablecimiento = f.NombreEstablecimiento,
            gestanteCaptada = f.GestanteCaptada,
            gestanteControlada = f.GestanteControlada,
            gestanteSuplementada = f.GestanteSuplementada,
            gestanteITrimestre = f.GestanteITrimestre,
            adolescente = f.Adolescente,
            partoInstitucional = f.PartoInstitucional,
            pctControladas = f.PctControladas,
            pctSuplementadas = f.PctSuplementadas,
            pctITrimestre = f.PctITrimestre,
            pctAdolescentes = f.PctAdolescentes,
            pctPartoInst = f.PctPartoInst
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
