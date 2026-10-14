using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "ConsultaUgel,Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,SuperAdmin,Profesional,Enterprise")]
[ApiController]
[Route("api/cred/consulta-atenciones")]
public class ConsultaAtencionesApiController : ControllerBase
{
    private readonly IConsultaAtencionesService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public ConsultaAtencionesApiController(
        IConsultaAtencionesService service,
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

    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar(
        string? dni = null,
        string? apellido = null,
        int? filtroMicro = null,
        int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var vm = await _service.BuscarAsync(alcance, dni, apellido, filtroMicro, filtroIpress);
            return Ok(vm);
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

    private async Task EnriquecerContextoAsync(ConsultaAtencionesContextoVm vm, string rol, int? filtroMicro)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return;

        if ((rol is "JefeRed" or "ConsultaUgel") && user.IdRed.HasValue)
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
