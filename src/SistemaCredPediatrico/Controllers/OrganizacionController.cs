using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "SuperAdmin,JefeRed")]
public class OrganizacionController : Controller
{
    private readonly IOrganizacionService _orgService;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrganizacionController(
        IOrganizacionService orgService,
        UserManager<ApplicationUser> userManager)
    {
        _orgService  = orgService;
        _userManager = userManager;
    }

    // GET: /Organizacion — árbol completo
    public IActionResult Index() => View();

    // GET: /Organizacion/CrearRed
    [Authorize(Roles = "SuperAdmin")]
    [HttpGet]
    public IActionResult CrearRed() => View(new Red());

    // POST: /Organizacion/CrearRed
    [Authorize(Roles = "SuperAdmin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearRed(Red red)
    {
        if (!ModelState.IsValid) return View(red);
        await _orgService.CrearRedAsync(red);
        TempData["Exito"] = $"Red '{red.Nombre}' creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> EditarRed(int id)
    {
        var red = await _orgService.ObtenerRedAsync(id);
        if (red == null) return NotFound();
        return View(red);
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarRed(Red red)
    {
        if (!ModelState.IsValid) return View(red);

        var ok = await _orgService.ActualizarRedAsync(red);
        TempData[ok ? "Exito" : "Error"] = ok
            ? $"Red '{red.Nombre}' actualizada."
            : "No se pudo actualizar la red.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarRed(int id)
    {
        var ok = await _orgService.EliminarRedAsync(id);
        TempData[ok ? "Exito" : "Error"] = ok
            ? "Red eliminada del listado."
            : "No se pudo eliminar la red.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Organizacion/CrearMicrored?idRed=1
    [HttpGet]
    public async Task<IActionResult> CrearMicrored(int idRed)
    {
        var red = await _orgService.ObtenerRedAsync(idRed);
        if (red == null) return NotFound();
        ViewBag.Red = red;
        return View(new Microred { IdRed = idRed });
    }

    // POST: /Organizacion/CrearMicrored
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearMicrored(Microred microred)
    {
        ModelState.Remove("Red");
        if (!ModelState.IsValid)
        {
            ViewBag.Red = await _orgService.ObtenerRedAsync(microred.IdRed);
            return View(microred);
        }
        await _orgService.CrearMicroredAsync(microred);
        TempData["Exito"] = $"Microred '{microred.Nombre}' creada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditarMicrored(int id)
    {
        var micro = await _orgService.ObtenerMicroredAsync(id);
        if (micro == null) return NotFound();
        ViewBag.Red = await _orgService.ObtenerRedAsync(micro.IdRed);
        return View(micro);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarMicrored(Microred microred)
    {
        ModelState.Remove("Red");
        if (!ModelState.IsValid)
        {
            ViewBag.Red = await _orgService.ObtenerRedAsync(microred.IdRed);
            return View(microred);
        }

        var ok = await _orgService.ActualizarMicroredAsync(microred);
        TempData[ok ? "Exito" : "Error"] = ok
            ? $"Microred '{microred.Nombre}' actualizada."
            : "No se pudo actualizar la microred.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarMicrored(int id)
    {
        var ok = await _orgService.EliminarMicroredAsync(id);
        TempData[ok ? "Exito" : "Error"] = ok
            ? "Microred eliminada del listado."
            : "No se pudo eliminar la microred.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Organizacion/CrearIpress?idMicrored=1
    [HttpGet]
    public async Task<IActionResult> CrearIpress(int idMicrored)
    {
        var micro = await _orgService.ObtenerMicroredAsync(idMicrored);
        if (micro == null) return NotFound();
        ViewBag.Microred = micro;
        return View(new Ipress { IdMicrored = idMicrored });
    }

    // POST: /Organizacion/CrearIpress
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearIpress(Ipress ipress)
    {
        ModelState.Remove("Microred");
        if (!ModelState.IsValid)
        {
            ViewBag.Microred = await _orgService.ObtenerMicroredAsync(ipress.IdMicrored);
            return View(ipress);
        }

        var ok = await _orgService.CrearIpressAsync(ipress);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar la IPRESS. Por favor inténtalo nuevamente.");
            ViewBag.Microred = await _orgService.ObtenerMicroredAsync(ipress.IdMicrored);
            return View(ipress);
        }

        TempData["Exito"] = $"IPRESS '{ipress.Nombre}' creada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditarIpress(int id)
    {
        var ipress = await _orgService.ObtenerIpressAsync(id);
        if (ipress == null) return NotFound();
        ViewBag.Microred = await _orgService.ObtenerMicroredAsync(ipress.IdMicrored);
        return View(ipress);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarIpress(Ipress ipress)
    {
        ModelState.Remove("Microred");
        if (!ModelState.IsValid)
        {
            ViewBag.Microred = await _orgService.ObtenerMicroredAsync(ipress.IdMicrored);
            return View(ipress);
        }

        var ok = await _orgService.ActualizarIpressAsync(ipress);
        TempData[ok ? "Exito" : "Error"] = ok
            ? $"IPRESS '{ipress.Nombre}' actualizada."
            : "No se pudo actualizar la IPRESS.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarIpress(int id)
    {
        var ok = await _orgService.EliminarIpressAsync(id);
        TempData[ok ? "Exito" : "Error"] = ok
            ? "IPRESS eliminada del listado."
            : "No se pudo eliminar la IPRESS.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Organizacion/ObtenerIpressPorMicrored?idMicrored=1 (API para AJAX)
    [HttpGet]
    public async Task<IActionResult> ObtenerIpressPorMicrored(int idMicrored)
    {
        var ipressList = await _orgService.ListarIpressAsync(idMicrored);
        return Json(ipressList.Select(i => new { i.IdIpress, i.Nombre }));
    }
}
