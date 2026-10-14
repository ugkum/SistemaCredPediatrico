using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class SaasConfiguracionController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "saas-configuracion";
        return View();
    }
}
