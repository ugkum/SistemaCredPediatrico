using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "ConsultaUgel,Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico,Profesional,Enterprise")]
public class ArchivoPlanoController : Controller
{
    public IActionResult Index() => View();
}
