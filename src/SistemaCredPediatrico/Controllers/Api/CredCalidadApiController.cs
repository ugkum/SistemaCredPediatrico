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
[Route("api/cred/calidad")]
public class CredCalidadApiController : ControllerBase
{
    private readonly ICredCalidadDatosService _calidadService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public CredCalidadApiController(
        ICredCalidadDatosService calidadService,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService)
    {
        _calidadService = calidadService;
        _userManager = userManager;
        _organizacionService = organizacionService;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto(int? filtroMicro = null, int? filtroIpress = null)
    {
        var (alcance, rol) = await ObtenerAlcanceAsync();
        var vm = await _calidadService.ObtenerContextoAsync(alcance, filtroMicro, filtroIpress);
        await EnriquecerContextoAsync(vm, rol, filtroMicro);
        return Ok(vm);
    }

    [HttpGet("analizar")]
    public async Task<IActionResult> Analizar(
        int anio, int mes, string? categoria = null, string? q = null,
        int pagina = 1, int tamano = 40, int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _calidadService.AnalizarAsync(
                alcance, anio, mes, categoria, q, pagina, tamano, filtroMicro, filtroIpress));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al analizar calidad: {ex.Message}" });
        }
    }

    [HttpGet("resumen")]
    public async Task<IActionResult> Resumen(int anio, int mes, int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _calidadService.ObtenerResumenAsync(alcance, anio, mes, filtroMicro, filtroIpress));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al analizar calidad: {ex.Message}" });
        }
    }

    [HttpGet("observaciones")]
    public async Task<IActionResult> Observaciones(
        int anio, int mes, string? categoria = null, string? q = null,
        int pagina = 1, int tamano = 40, int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _calidadService.ListarObservacionesAsync(
                alcance, anio, mes, categoria, q, pagina, tamano, filtroMicro, filtroIpress));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al analizar calidad: {ex.Message}" });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Exportar(
        int anio, int mes, string? categoria = null, string? q = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _calidadService.GenerarExcelAsync(
                alcance, anio, mes, categoria, q, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            var nombre = $"Calidad_datos_{mesTxt}_{anio}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al exportar: {ex.Message}" });
        }
    }

    private async Task<(HisAlcance Alcance, string Rol)> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("No autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        return (HisAlcanceFactory.DesdeUsuario(user, rol), rol);
    }

    private async Task EnriquecerContextoAsync(CalidadDatosContextoVm vm, string rol, int? filtroMicro)
    {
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
