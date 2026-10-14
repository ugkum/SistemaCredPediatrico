using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "SuperAdmin")]
[ApiController]
[Route("api/his/maestros-nacional")]
[RequestSizeLimit(300_000_000)]
public class HisMaestrosNacionalApiController : ControllerBase
{
    private readonly IHisMaestrosService _maestrosService;
    private readonly HisMaestrosBackgroundRunner _backgroundRunner;
    private readonly HisOrganizacionSyncRunner _orgSyncRunner;
    private readonly UserManager<Models.Domain.ApplicationUser> _userManager;

    public HisMaestrosNacionalApiController(
        IHisMaestrosService maestrosService,
        HisMaestrosBackgroundRunner backgroundRunner,
        HisOrganizacionSyncRunner orgSyncRunner,
        UserManager<Models.Domain.ApplicationUser> userManager)
    {
        _maestrosService = maestrosService;
        _backgroundRunner = backgroundRunner;
        _orgSyncRunner = orgSyncRunner;
        _userManager = userManager;
    }
    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto()
    {
        var ultima = await _maestrosService.ObtenerUltimaCargaAsync();
        var activa = await _maestrosService.ObtenerCargaActivaAsync();
        var carpeta = _maestrosService.CarpetaCsv;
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

    [HttpPost("subir-y-cargar")]
    public async Task<IActionResult> SubirYCargar([FromForm] List<IFormFile> archivos)
    {
        if (await _maestrosService.ObtenerCargaActivaAsync() != null)
            return Conflict(new { error = "Ya hay una carga de maestros en proceso." });

        if (archivos == null || archivos.Count == 0)
            return BadRequest(new { error = "Seleccione la carpeta con los CSV de maestros HIS (MAESTRO_HIS_*.csv)." });

        var carpeta = _maestrosService.CarpetaCsv;
        Directory.CreateDirectory(carpeta);

        foreach (var existente in Directory.GetFiles(carpeta, "*.csv"))
            System.IO.File.Delete(existente);

        var guardados = 0;
        foreach (var archivo in archivos)
        {
            if (archivo.Length == 0) continue;
            var nombre = Path.GetFileName(archivo.FileName);
            if (string.IsNullOrEmpty(nombre) || !nombre.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                continue;

            var destino = Path.Combine(carpeta, nombre);
            await using var stream = System.IO.File.Create(destino);
            await archivo.CopyToAsync(stream);
            guardados++;
        }

        if (guardados == 0)
            return BadRequest(new { error = "No se recibieron archivos CSV válidos." });

        var faltantes = ArchivosMaestrosRequeridos
            .Where(n => !System.IO.File.Exists(Path.Combine(carpeta, n)))
            .ToList();
        if (faltantes.Count > 0)
        {
            return BadRequest(new
            {
                error = "Faltan CSV obligatorios en la carpeta seleccionada.",
                detalle = string.Join(", ", faltantes)
            });
        }

        var user = await _userManager.GetUserAsync(User);
        var registro = await _maestrosService.IniciarCargaAsync(user?.Email);
        _backgroundRunner.Ejecutar(registro.Id, carpeta);

        return Ok(new
        {
            registro.Id,
            mensaje = $"Subidos {guardados} CSV. Carga de maestros iniciada."
        });
    }

    private static readonly string[] ArchivosMaestrosRequeridos =
    {
        "MAESTRO_HIS_UPS.csv",
        "MAESTRO_HIS_CIE_CPMS.csv",
        "MAESTRO_HIS_ESTABLECIMIENTO.csv"
    };

    [HttpPost("cancelar-carga")]
    public async Task<IActionResult> CancelarCarga()
    {
        if (!await _maestrosService.CancelarCargaActivaAsync())
            return NotFound(new { error = "No hay una carga de maestros en proceso." });

        return Ok(new { mensaje = "Carga cancelada. Ya puede iniciar una nueva." });
    }

    [HttpPost("cargar-todos")]    public async Task<IActionResult> CargarTodos()
    {
        if (await _maestrosService.ObtenerCargaActivaAsync() != null)
            return Conflict(new { error = "Ya hay una carga de maestros en proceso." });

        var user = await _userManager.GetUserAsync(User);
        var registro = await _maestrosService.IniciarCargaAsync(user?.Email);
        _backgroundRunner.Ejecutar(registro.Id, _maestrosService.CarpetaCsv);
        return Ok(new { registro.Id, mensaje = "Carga de maestros UGKUM INNOVA iniciada." });    }

    [HttpPost("sincronizar-organizacion")]
    public IActionResult SincronizarOrganizacion()
    {
        if (!_orgSyncRunner.Ejecutar())
            return Conflict(new { error = "Ya hay una sincronización de organización en proceso." });

        return Accepted(new { mensaje = "Sincronización iniciada. Puede tardar 1-2 minutos con ~20.000 IPRESS." });
    }

    [HttpGet("sync-organizacion/estado")]
    public IActionResult SyncOrganizacionEstado()
    {
        var e = _orgSyncRunner.ObtenerEstado();
        return Ok(new
        {
            e.EnProceso,
            e.Completado,
            e.Error,
            e.Mensaje,
            redes = e.Redes,
            micros = e.Microredes,
            ipress = e.Ipress
        });
    }
}
