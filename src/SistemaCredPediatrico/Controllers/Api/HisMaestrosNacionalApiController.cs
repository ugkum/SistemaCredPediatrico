using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "SuperAdmin")]
[ApiController]
[Route("api/his/maestros-nacional")]
public class HisMaestrosNacionalApiController : ControllerBase
{
    private readonly IHisMaestrosService _maestrosService;
    private readonly IHisOrganizacionMaestroService _orgMaestroService;
    private readonly HisMaestrosBackgroundRunner _backgroundRunner;
    private readonly UserManager<Models.Domain.ApplicationUser> _userManager;

    public HisMaestrosNacionalApiController(
        IHisMaestrosService maestrosService,
        IHisOrganizacionMaestroService orgMaestroService,
        HisMaestrosBackgroundRunner backgroundRunner,
        UserManager<Models.Domain.ApplicationUser> userManager)
    {
        _maestrosService = maestrosService;
        _orgMaestroService = orgMaestroService;
        _backgroundRunner = backgroundRunner;
        _userManager = userManager;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto()
    {
        var ultima = await _maestrosService.ObtenerUltimaCargaAsync();
        var activa = await _maestrosService.ObtenerCargaActivaAsync();
        var carpeta = HisMaestrosService.CarpetaDefault;
        var archivos = Directory.Exists(carpeta)
            ? Directory.GetFiles(carpeta, "*.csv").Select(Path.GetFileName).OrderBy(f => f).ToList()
            : new List<string?>();

        return Ok(new
        {
            cargados = await _maestrosService.EstanCargadosAsync(),
            carpeta,
            archivos,
            ultimaCarga = ultima == null ? null : new
            {
                ultima.Id,
                ultima.Estado,
                ultima.Establecimientos,
                ultima.Ups,
                ultima.Cpms,
                ultima.Catalogos,
                ultima.FechaCarga
            },
            cargaActivaId = activa?.Estado == "En proceso" ? activa.Id : (int?)null
        });
    }

    [HttpGet("progreso/{id:int}")]
    public async Task<IActionResult> Progreso(int id)
    {
        var c = await _maestrosService.ObtenerCargaAsync(id);
        if (c == null) return NotFound();
        return Ok(new
        {
            c.Id,
            c.Estado,
            c.FaseActual,
            c.ProgresoPorcentaje,
            c.Establecimientos,
            c.Ups,
            c.Cpms,
            c.Catalogos,
            c.MensajeError,
            completado = c.Estado is "Completado" or "Error"
        });
    }

    [HttpPost("cargar-todos")]
    public async Task<IActionResult> CargarTodos()
    {
        if (await _maestrosService.ObtenerCargaActivaAsync() != null)
            return Conflict(new { error = "Ya hay una carga de maestros en proceso." });

        var user = await _userManager.GetUserAsync(User);
        var registro = await _maestrosService.IniciarCargaAsync(user?.Email);
        _backgroundRunner.Ejecutar(registro.Id);
        return Ok(new { registro.Id, mensaje = "Carga de maestros UGKUM INNOVA iniciada." });
    }

    [HttpPost("sincronizar-organizacion")]
    public async Task<IActionResult> SincronizarOrganizacion()
    {
        var (redes, micros, ipress) = await _orgMaestroService.SincronizarEstructuraDesdeMaestroAsync();
        return Ok(new
        {
            mensaje = $"Estructura sincronizada: {redes} redes, {micros} microredes, {ipress} IPRESS.",
            redes,
            micros,
            ipress
        });
    }
}
