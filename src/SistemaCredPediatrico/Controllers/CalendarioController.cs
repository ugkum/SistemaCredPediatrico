using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class CalendarioController : Controller
{
    private readonly IControlIntegradoService _controlService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;
    private readonly CredSyncOptions _syncOptions;

    public CalendarioController(
        IControlIntegradoService controlService,
        UserManager<ApplicationUser> userManager,
        IMemoryCache cache,
        IOptions<CredSyncOptions> syncOptions)
    {
        _controlService = controlService;
        _userManager = userManager;
        _cache = cache;
        _syncOptions = syncOptions.Value;
    }

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Eventos(
        DateTime? start, DateTime? end,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(userActual);
        var rol = roles.FirstOrDefault();
        var alcance = CalendarioAlcance.DesdeUsuario(userActual, rol, filtroMicro, filtroIpress);

        var hoy = DateTime.Today;
        var inicio = start?.Date ?? new DateTime(hoy.Year, hoy.Month, 1);
        var fin = end?.Date ?? inicio.AddMonths(1);

        // Compatibilidad: limitar a un mes calendario para no saturar memoria
        if (fin - inicio > TimeSpan.FromDays(31))
            fin = inicio.AddMonths(1);

        var cacheKey = $"cal:v2:{alcance.IdIpress}:{alcance.IdMicrored}:{alcance.IdRed}:{inicio:yyyyMM}";
        if (_cache.TryGetValue(cacheKey, out List<object>? cached))
            return Json(cached);

        var eventosVm = await _controlService.ListarEventosCalendarioAsync(
            alcance.IdIpress, alcance.IdMicrored, alcance.IdRed, inicio, fin);

        var eventos = eventosVm.Select(e => (object)new
        {
            id = e.Id,
            title = e.Title,
            start = e.Start.ToString("yyyy-MM-dd"),
            color = e.Color,
            extendedProps = new
            {
                idPaciente = e.IdPaciente,
                nombreCompleto = e.NombreCompleto,
                dni = e.Dni,
                grupo = e.Grupo,
                numeroControl = e.NumeroControl,
                estado = e.Estado,
                extras = e.Extras,
                realizado = e.Realizado
            }
        }).ToList();

        _cache.Set(cacheKey, eventos, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_syncOptions.CacheCalendarioMinutos),
            Size = 1
        });
        return Json(eventos);
    }
}
