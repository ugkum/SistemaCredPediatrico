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
[Route("api/cred/seguimiento")]
public class CredSeguimientoApiController : ControllerBase
{
    private readonly ICredSeguimientoModuloService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public CredSeguimientoApiController(
        ICredSeguimientoModuloService service,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService)
    {
        _service = service;
        _userManager = userManager;
        _organizacionService = organizacionService;
    }

    [HttpGet("{modulo}/contexto")]
    public async Task<IActionResult> Contexto(
        string modulo, string? tab = null, int? filtroMicro = null, int? filtroIpress = null)
    {
        var (alcance, rol) = await ObtenerAlcanceAsync();
        var vm = await _service.ObtenerContextoAsync(alcance, modulo, tab, filtroMicro, filtroIpress);
        await EnriquecerContextoAsync(vm, rol, filtroMicro);
        return Ok(vm);
    }

    [HttpGet("{modulo}")]
    public async Task<IActionResult> Listar(
        string modulo, int anio, int mes, string? tab = null, string? q = null,
        int pagina = 1, int tamano = 30, int? filtroMicro = null, int? filtroIpress = null,
        int? dia = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _service.ListarAsync(
                alcance, modulo, anio, mes, dia, tab, q, pagina, tamano, filtroMicro, filtroIpress));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("{modulo}/export")]
    public async Task<IActionResult> Exportar(
        string modulo, int anio, int mes, string? tab = null, string? q = null,
        int? filtroMicro = null, int? filtroIpress = null, int? dia = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _service.GenerarExcelAsync(
                alcance, modulo, anio, mes, dia, tab, q, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            var nombre = $"{modulo}_{mesTxt}_{anio}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private async Task<(HisAlcance Alcance, string Rol)> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("No autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        return (HisAlcanceFactory.DesdeUsuario(user, rol), rol);
    }

    private async Task EnriquecerContextoAsync(SeguimientoModuloContextoVm vm, string rol, int? filtroMicro)
    {
        vm.Rol = rol;
        vm.MostrarFiltrosFecha = rol is "Informatica" or "JefeRed" or "JefeMicrored" or "Enfermero" or "Tecnico";

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return;

        if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var microredes = await _organizacionService.ListarMicroredesAsync(user.IdRed.Value);
            vm.Microredes = microredes.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            if (filtroMicro.HasValue)
            {
                var ipress = await _organizacionService.ListarIpressAsync(filtroMicro.Value);
                vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var ipress = await _organizacionService.ListarIpressAsync(user.IdMicrored.Value);
            vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }
    }
}
