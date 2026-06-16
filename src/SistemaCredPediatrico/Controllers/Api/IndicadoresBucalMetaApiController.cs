using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.IndicadoresBucal;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/indicadores-bucal/metas")]
[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico,Informatica,SuperAdmin")]
public class IndicadoresBucalMetaApiController : ControllerBase
{
    private readonly IIndicadoresBucalMetaService _service;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndicadoresBucalMetaApiController(
        IIndicadoresBucalMetaService service,
        UserManager<ApplicationUser> userManager)
    {
        _service = service;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(int? anio = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        var alcance = HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault() ?? "");
        var y = anio ?? DateTime.Today.Year;
        var items = await _service.ListarAsync(y, alcance.IdRed);
        return Ok(new { anio = y, items = items.Select(SerializarItem) });
    }

    [HttpPost]
    [Authorize(Roles = "JefeRed,Informatica,SuperAdmin")]
    public async Task<IActionResult> Guardar([FromBody] IndicadoresBucalMetaGuardarVm vm)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        var alcance = HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault() ?? "");
        await _service.GuardarAsync(vm, alcance.IdRed, user.Email);
        var items = await _service.ListarAsync(vm.Anio, alcance.IdRed);
        return Ok(new { ok = true, items = items.Select(SerializarItem) });
    }

    [HttpPost("importar")]
    [Authorize(Roles = "JefeRed,Informatica,SuperAdmin")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Importar(IFormFile? archivo, int? anio = null)
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { error = "Seleccione el archivo Excel (pestaña Metas)." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var roles = await _userManager.GetRolesAsync(user);
        var alcance = HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault() ?? "");
        var y = anio ?? DateTime.Today.Year;

        await using var stream = archivo.OpenReadStream();
        var result = await _service.ImportarExcelAsync(stream, y, alcance.IdRed, user.Email);
        var items = await _service.ListarAsync(y, alcance.IdRed);
        return Ok(new
        {
            anio = result.Anio,
            insertadas = result.Insertadas,
            actualizadas = result.Actualizadas,
            omitidas = result.Omitidas,
            advertencias = result.Advertencias,
            items = items.Select(SerializarItem)
        });
    }

    [HttpGet("plantilla")]
    [Authorize(Roles = "JefeRed,Informatica,SuperAdmin")]
    public async Task<IActionResult> Plantilla(int? anio = null)
    {
        var y = anio ?? DateTime.Today.Year;
        var bytes = await _service.GenerarPlantillaExcelAsync(y);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"META_SALUD_BUCAL_{y}.xlsx");
    }

    private static object SerializarItem(IndicadoresBucalMetaVm m) => new
    {
        id = m.Id,
        anio = m.Anio,
        idIndicador = m.IdIndicador,
        idMeta = m.IdMeta,
        claveGrafico = m.ClaveGrafico,
        claveCategoria = m.ClaveCategoria,
        descripcion = m.Descripcion,
        valorMeta = m.ValorMeta,
        indicadorTitulo = m.IndicadorTitulo
    };
}
