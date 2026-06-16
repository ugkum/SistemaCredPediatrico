using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico")]
public class ArchivoPlanoController : Controller
{
    public IActionResult Index() => View();
}
