using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico")]
public class AnemiaController : Controller
{
    public IActionResult Index()
    {
        ViewBag.AdminConsolePage = "anemia";
        ViewData["Title"] = "Anemia";
        ViewData["Subtitle"] = "Tamizaje Hb y tratamiento · COQUITO";
        return View();
    }
}
