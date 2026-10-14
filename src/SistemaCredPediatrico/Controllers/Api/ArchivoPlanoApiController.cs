using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "ConsultaUgel,Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
[ApiController]
[Route("api/cred/archivo-plano")]
public class ArchivoPlanoApiController : ControllerBase
{
    private readonly IArchivoPlanoExportService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public ArchivoPlanoApiController(
        IArchivoPlanoExportService service,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService)
    {
        _service = service;
        _userManager = userManager;
        _organizacionService = organizacionService;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto(int? filtroMicro = null, int? filtroIpress = null)
    {
        var (alcance, rol) = await ObtenerAlcanceAsync();
        var vm = await _service.ObtenerContextoAsync(alcance, filtroMicro, filtroIpress);
        await EnriquecerContextoAsync(vm, rol, filtroMicro);
        return Ok(vm);
    }

    [HttpGet("contar")]
    public async Task<IActionResult> Contar(
        DateTime fechaInicio, DateTime fechaFin, string? q = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            return Ok(await _service.ContarAsync(alcance, fechaInicio, fechaFin, filtroMicro, filtroIpress, q));
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Exportar(
        DateTime fechaInicio, DateTime fechaFin, string formato = "txt", string? q = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var esExcel = string.Equals(formato, "excel", StringComparison.OrdinalIgnoreCase);
            var bytes = esExcel
                ? await _service.ExportarExcelAsync(alcance, fechaInicio, fechaFin, filtroMicro, filtroIpress, q)
                : await _service.ExportarTxtAsync(alcance, fechaInicio, fechaFin, filtroMicro, filtroIpress, q);

            var sufijo = $"{fechaInicio:yyyyMMdd}_{fechaFin:yyyyMMdd}";
            if (esExcel)
                return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Archivo_plano_{sufijo}.xlsx");

            return File(bytes, "text/tab-separated-values; charset=utf-8", $"Archivo_plano_{sufijo}.txt");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private async Task<(HisAlcance Alcance, string Rol)> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("No autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        return (HisAlcanceFactory.DesdeUsuario(user, rol), rol);
    }

    private async Task EnriquecerContextoAsync(ArchivoPlanoContextoVm vm, string rol, int? filtroMicro)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return;

        if (rol is "JefeRed" or "ConsultaUgel" && user.IdRed.HasValue)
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
