using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
public class CalidadDatosController : Controller
{
    public IActionResult Index() => View();
}
