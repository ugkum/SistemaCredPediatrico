using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico")]
public class FedConveniosController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "Convenios FED";
        ViewBag.AdminConsolePage = "convenios-fed";
        ViewBag.CompactPage = true;
        return View();
    }
}
