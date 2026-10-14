using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.ViewComponents;

public class LicenciaBannerViewComponent : ViewComponent
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRedLicenciaService _licencias;

    public LicenciaBannerViewComponent(
        UserManager<ApplicationUser> userManager,
        IRedLicenciaService licencias)
    {
        _userManager = userManager;
        _licencias = licencias;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Content("");

        var user = await _userManager.GetUserAsync(HttpContext.User);
        if (user == null)
            return Content("");

        var roles = await _userManager.GetRolesAsync(user);
        var acceso = await _licencias.EvaluarAccesoAsync(user, roles.FirstOrDefault());

        if (string.IsNullOrEmpty(acceso.MensajeBanner))
            return Content("");

        return View("Default", acceso);
    }
}
