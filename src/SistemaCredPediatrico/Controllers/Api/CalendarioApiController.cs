using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/cred/calendario")]
[Authorize]
public class CalendarioApiController : ControllerBase
{
    private readonly IControlIntegradoService _controlService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;
    private readonly IMemoryCache _cache;
    private readonly CredSyncOptions _syncOptions;

    public CalendarioApiController(
        IControlIntegradoService controlService,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService,
        IMemoryCache cache,
        IOptions<CredSyncOptions> syncOptions)
    {
        _controlService = controlService;
        _userManager = userManager;
        _organizacionService = organizacionService;
        _cache = cache;
        _syncOptions = syncOptions.Value;
    }

    [HttpGet("contexto")]
    public async Task<IActionResult> Contexto(int? filtroMicro = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        var hoy = DateTime.Today;
        var microredes = new List<object>();
        var ipress = new List<object>();
        string? alcanceTexto = null;

        if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var lista = await _organizacionService.ListarMicroredesAsync(user.IdRed.Value);
            microredes = lista.Select(m => (object)new { id = m.IdMicrored, nombre = m.Nombre }).ToList();
            var red = await _organizacionService.ObtenerRedAsync(user.IdRed.Value);
            alcanceTexto = red?.Nombre ?? "Mi red";

            if (filtroMicro.HasValue)
            {
                var ip = await _organizacionService.ListarIpressAsync(filtroMicro.Value);
                ipress = ip.Select(i => (object)new { id = i.IdIpress, nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var lista = await _organizacionService.ListarIpressAsync(user.IdMicrored.Value);
            ipress = lista.Select(i => (object)new { id = i.IdIpress, nombre = i.Nombre }).ToList();
            var micro = await _organizacionService.ObtenerMicroredAsync(user.IdMicrored.Value);
            alcanceTexto = micro?.Nombre ?? "Mi microred";
        }
        else if (rol == "Enfermero" || rol == "Tecnico")
        {
            alcanceTexto = user.Ipress?.Nombre ?? "Mi IPRESS";
        }

        return Ok(new
        {
            rol,
            alcanceTexto,
            anioDefault = hoy.Year,
            mesDefault = hoy.Month,
            microredes,
            ipress
        });
    }

    [HttpGet("eventos")]
    public async Task<IActionResult> Eventos(
        int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        if (mes is < 1 or > 12 || anio is < 2000 or > 2100)
            return BadRequest(new { error = "Periodo inválido." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        var alcance = CalendarioAlcance.DesdeUsuario(user, rol, filtroMicro, filtroIpress);

        if (rol is not "SuperAdmin" && !alcance.IdIpress.HasValue && !alcance.IdMicrored.HasValue && !alcance.IdRed.HasValue)
            return Ok(new { anio, mes, eventos = Array.Empty<object>(), total = 0, truncado = false });

        var inicio = new DateTime(anio, mes, 1);
        var fin = inicio.AddMonths(1);

        var cacheKey =
            $"cal:v2:{alcance.IdIpress}:{alcance.IdMicrored}:{alcance.IdRed}:{inicio:yyyyMM}";
        if (_cache.TryGetValue(cacheKey, out CalendarioEventosCache? cached) && cached != null)
            return Ok(cached.Payload);

        try
        {
            var eventosVm = await _controlService.ListarEventosCalendarioAsync(
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed, inicio, fin);

            const int maxVisible = 3000;
            var truncado = eventosVm.Count >= maxVisible;

            var eventos = eventosVm.Select(e => new
            {
                id = e.Id,
                title = e.Title,
                start = e.Start.ToString("yyyy-MM-dd"),
                color = e.Color,
                idPaciente = e.IdPaciente,
                nombreCompleto = e.NombreCompleto,
                dni = e.Dni,
                grupo = e.Grupo,
                numeroControl = e.NumeroControl,
                estado = e.Estado,
                extras = e.Extras,
                realizado = e.Realizado
            }).ToList();

            var payload = new
            {
                anio,
                mes,
                eventos,
                total = eventos.Count,
                truncado
            };

            var cacheOpts = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_syncOptions.CacheCalendarioMinutos),
                Size = 1
            };
            _cache.Set(cacheKey, new CalendarioEventosCache(payload), cacheOpts);

            return Ok(payload);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al cargar calendario: {ex.Message}" });
        }
    }

    private sealed class CalendarioEventosCache(object payload)
    {
        public object Payload { get; } = payload;
    }
}
