using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "JefeRed,JefeMicrored,Enfermero,Tecnico")]
[ApiController]
[Route("api/cred/registro")]
public class CredRegistroApiController : ControllerBase
{
    private readonly ICredRegistroDiarioService _registroService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public CredRegistroApiController(
        ICredRegistroDiarioService registroService,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService)
    {
        _registroService = registroService;
        _userManager = userManager;
        _organizacionService = organizacionService;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto(int? filtroMicro = null)
    {
        var (alcance, rol, mostrarFecha) = await ResolverAlcanceAsync(filtroMicro, null);
        var vm = new RegistroCredContextoVm
        {
            Rol = rol,
            AlcanceTexto = await TextoAlcanceAsync(alcance, rol, filtroMicro, null),
            AnioDefault = DateTime.Today.Year,
            MesDefault = DateTime.Today.Month,
            MostrarFiltrosFecha = mostrarFecha
        };
        await EnriquecerOrganizacionAsync(vm, rol, filtroMicro);
        return Ok(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        int pagina = 1, string? grupoEdad = null, string? buscar = null,
        int? filtroMicro = null, int? filtroIpress = null,
        int? filtroAnio = null, int? filtroMes = null, int? filtroDia = null,
        int tamano = 25)
    {
        try
        {
            var (alcance, _, mostrarFecha) = await ResolverAlcanceAsync(filtroMicro, filtroIpress);
            if (mostrarFecha)
            {
                filtroAnio ??= DateTime.Today.Year;
                filtroMes ??= DateTime.Today.Month;
            }
            else
            {
                filtroAnio = null;
                filtroMes = null;
                filtroDia = null;
            }


            var pag = await _registroService.ListarFilasPaginadoAsync(
                grupoEdad, filtroAnio, filtroMes, filtroDia,
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed, buscar,
                pagina, tamano > 0 ? tamano : 25);

            var conteos = await _registroService.ContarFilasPorGrupoAsync(
                filtroAnio, filtroMes, filtroDia,
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed, buscar);

            var importados = await _registroService.ContarImportadosAsync(
                filtroAnio, filtroMes, filtroDia,
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed, buscar);

            return Ok(new RegistroCredPaginaVm
            {
                Items = pag.Items,
                Total = pag.TotalRegistros,
                Pagina = pag.PaginaActual,
                Tamano = pag.TamanoPagina,
                TotalPaginas = pag.TotalPaginas,
                TotalImportados = importados,
                TotalConObservacionesCoquito = pag.Items.Count(i => i.TieneObservacionCoquito),
                MaxControles = MaxControlesPorGrupo(grupoEdad),
                ConteosGrupo = conteos
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> Exportar(
        int? filtroMicro = null, int? filtroIpress = null,
        int? filtroAnio = null, int? filtroMes = null, int? filtroDia = null)
    {
        try
        {
            var (alcance, _, mostrarFecha) = await ResolverAlcanceAsync(filtroMicro, filtroIpress);
            if (mostrarFecha)
            {
                filtroAnio ??= DateTime.Today.Year;
                filtroMes ??= DateTime.Today.Month;
            }

            var bytes = await _registroService.GenerarExcelRegistroDiarioAsync(
                filtroAnio, filtroMes, filtroDia,
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed);

            var mesTxt = new DateTime(filtroAnio ?? DateTime.Today.Year, filtroMes ?? DateTime.Today.Month, 1)
                .ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            var nombre = $"FORMATOS_CRED_{mesTxt}_{filtroAnio}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private async Task<(AlcanceRegistro Alcance, string Rol, bool MostrarFiltrosFecha)> ResolverAlcanceAsync(
        int? filtroMicro, int? filtroIpress)
    {
        var user = await _userManager.Users
            .Include(u => u.Red)
            .Include(u => u.Microred)
            .Include(u => u.Ipress)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User))
            ?? throw new InvalidOperationException("No autenticado.");

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        int? idIpress = user.IdIpress;
        int? idMicrored = user.IdMicrored;
        int? idRed = user.IdRed;

        if (rol == "JefeRed")
        {
            idMicrored = filtroMicro ?? user.IdMicrored;
            idIpress = filtroIpress;
        }
        else if (rol == "JefeMicrored")
        {
            idIpress = filtroIpress ?? user.IdIpress;
        }

        var mostrarFecha = rol is "JefeRed" or "JefeMicrored" or "Enfermero" or "Tecnico";
        return (new AlcanceRegistro(idIpress, idMicrored, idRed), rol, mostrarFecha);
    }

    private async Task EnriquecerOrganizacionAsync(RegistroCredContextoVm vm, string rol, int? filtroMicro)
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

    private async Task<string?> TextoAlcanceAsync(AlcanceRegistro alcance, string rol, int? filtroMicro, int? filtroIpress)
    {
        if (filtroIpress.HasValue)
        {
            var ip = await _organizacionService.ObtenerIpressAsync(filtroIpress.Value);
            if (ip != null) return ip.Nombre;
        }
        if (filtroMicro.HasValue)
        {
            var micro = await _organizacionService.ObtenerMicroredAsync(filtroMicro.Value);
            if (micro != null) return micro.Nombre;
        }

        var user = await _userManager.Users
            .Include(u => u.Ipress)
            .Include(u => u.Microred)
            .Include(u => u.Red)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));

        return user?.Ipress?.Nombre ?? user?.Microred?.Nombre ?? user?.Red?.Nombre;
    }

    private static int MaxControlesPorGrupo(string? grupoEdad) => grupoEdad switch
    {
        "rn" => 3,
        "m1" => 7,
        "1" => 4,
        "2" or "3" or "4" => 2,
        "5" => 1,
        _ => 7
    };

    private sealed record AlcanceRegistro(int? IdIpress, int? IdMicrored, int? IdRed);
}
