using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
[ApiController]
[Route("api/cred/control-seguimiento")]
public class ControlCredSeguimientoApiController : ControllerBase
{
    private readonly IControlCredSeguimientoService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacion;

    public ControlCredSeguimientoApiController(
        IControlCredSeguimientoService service,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacion)
    {
        _service = service;
        _userManager = userManager;
        _organizacion = organizacion;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto(int? filtroMicro = null, int? filtroIpress = null)
    {
        var (alcance, rol) = await ObtenerAlcanceAsync();
        var vm = _service.ObtenerContexto(alcance, rol);
        await EnriquecerContextoAsync(vm, rol, filtroMicro);
        return Ok(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        string? q = null, string? fnacDesde = null, string? fnacHasta = null,
        int pagina = 1, int tamano = 30,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _service.ListarAsync(
                alcance, q, ParseFecha(fnacDesde), ParseFecha(fnacHasta),
                pagina, tamano, filtroMicro, filtroIpress));
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Exportar(
        string? q = null, string? fnacDesde = null, string? fnacHasta = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var ctx = _service.ObtenerContexto(alcance, null);
            var bytes = await _service.GenerarExcelAsync(
                alcance, q, ParseFecha(fnacDesde), ParseFecha(fnacHasta),
                filtroMicro, filtroIpress, ctx.AlcanceTexto);
            var nombre = $"Control_CRED_{DateTime.Today:yyyy-MM-dd}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private static DateTime? ParseFecha(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.Date
            : null;

    private async Task<(HisAlcance Alcance, string Rol)> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("No autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        return (HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault() ?? ""), roles.FirstOrDefault() ?? "");
    }

    private async Task EnriquecerContextoAsync(ControlCredSeguimientoContextoVm vm, string rol, int? filtroMicro)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return;

        if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var microredes = await _organizacion.ListarMicroredesAsync(user.IdRed.Value);
            vm.Microredes = microredes.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            if (filtroMicro.HasValue)
            {
                var ipress = await _organizacion.ListarIpressAsync(filtroMicro.Value);
                vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var ipress = await _organizacion.ListarIpressAsync(user.IdMicrored.Value);
            vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }
    }
}
