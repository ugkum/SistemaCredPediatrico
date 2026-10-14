using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "ConsultaUgel,Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,SuperAdmin,Profesional,Enterprise")]
public class ConsultaAtencionesController : Controller
{
    public IActionResult Index() => View();
}
