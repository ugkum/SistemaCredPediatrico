using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Identity;

using Microsoft.AspNetCore.Mvc;

using Microsoft.EntityFrameworkCore;

using SistemaCredPediatrico.Helpers;

using SistemaCredPediatrico.Models.Domain;

using SistemaCredPediatrico.Respositories.Abstract;



namespace SistemaCredPediatrico.Controllers;



[Authorize(Roles = "SuperAdmin")]

public class HisConfigController : Controller

{

    private readonly IHisConfigService _configService;

    private readonly IHisCatalogoService _catalogoService;

    private readonly IHisMaestrosService _maestrosService;

    private readonly DatabaseContext _context;

    private readonly UserManager<ApplicationUser> _userManager;



    public HisConfigController(

        IHisConfigService configService,

        IHisCatalogoService catalogoService,

        IHisMaestrosService maestrosService,

        DatabaseContext context,

        UserManager<ApplicationUser> userManager)

    {

        _configService = configService;

        _catalogoService = catalogoService;

        _maestrosService = maestrosService;

        _context = context;

        _userManager = userManager;

    }



    public async Task<IActionResult> Mapeo()

    {

        var alcance = await ObtenerAlcanceAsync();

        await CargarViewBagsAsync(alcance);

        return View(await _configService.ListarMapeoAsync(alcance));

    }



    [HttpPost]

    [ValidateAntiForgeryToken]

    public async Task<IActionResult> GuardarMapeo(int idEstablecimientoHis, int? idIpress)

    {

        try

        {

            await _configService.GuardarMapeoAsync(idEstablecimientoHis, idIpress, await ObtenerAlcanceAsync());

            TempData["Exito"] = "Mapeo guardado correctamente.";

        }

        catch (Exception ex)

        {

            TempData["Error"] = ex.Message;

        }

        return RedirectToAction(nameof(Mapeo));

    }



    [HttpPost]

    [ValidateAntiForgeryToken]

    public async Task<IActionResult> AutoMapear()

    {

        var alcance = await ObtenerAlcanceAsync();

        var n = await _configService.AutoMapearPorRenipressAsync(alcance);

        TempData["Exito"] = $"Auto-mapeo en su Red: {n} establecimientos vinculados por RENIPRESS.";

        return RedirectToAction(nameof(Mapeo));

    }



    [HttpPost]

    [ValidateAntiForgeryToken]

    public async Task<IActionResult> Sincronizar()

    {

        await _configService.SincronizarEstablecimientosAsync();

        TempData["Exito"] = "Establecimientos sincronizados desde trama nominal.";

        return RedirectToAction(nameof(Mapeo));

    }



    [Authorize(Roles = "SuperAdmin")]

    [HttpPost]

    [ValidateAntiForgeryToken]

    public async Task<IActionResult> CargarCatalogos()

    {

        var user = await _userManager.GetUserAsync(User);

        var resultado = await _maestrosService.CargarTodosAsync(usuario: user?.Email);

        if (resultado.Estado == "Error")

        {

            TempData["Error"] = resultado.MensajeError ?? "Error al cargar maestros HIS.";

            return RedirectToAction(nameof(Mapeo));

        }

        TempData["Exito"] = $"Maestros HIS (nacional): {resultado.Establecimientos} establecimientos, {resultado.Ups} UPS, {resultado.Cpms} CPMS, {resultado.Catalogos} catálogos.";

        return RedirectToAction(nameof(Mapeo));

    }



    private async Task<Models.ViewModels.HisAlcance> ObtenerAlcanceAsync()

    {

        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("Usuario no autenticado.");

        var roles = await _userManager.GetRolesAsync(user);

        return HisAlcanceFactory.DesdeUsuario(user, roles.FirstOrDefault());

    }



    private async Task CargarViewBagsAsync(Models.ViewModels.HisAlcance alcance)

    {

        ViewBag.IpressAlcance = await _configService.ListarIpressAlcanceAsync(alcance);

        ViewBag.PuedeCargarMaestros = alcance.PuedeCargarMaestros;

        ViewBag.MaestrosCargados = await _maestrosService.EstanCargadosAsync();



        if (alcance.IdRed.HasValue)

        {

            var red = await _context.Redes.FindAsync(alcance.IdRed);

            ViewBag.RedNombre = red?.Nombre;

            ViewBag.DiresaNombre = red?.Diresa;

        }



        var (mapeados, pendientes, total) = await _configService.ResumenMapeoAsync(alcance);

        ViewBag.Mapeados = mapeados;

        ViewBag.Pendientes = pendientes;

        ViewBag.TotalNominal = total;



        var (ups, cpms) = await _catalogoService.ObtenerConteosAsync();

        ViewBag.CatalogoUps = ups;

        ViewBag.CatalogoCpms = cpms;

    }

}


