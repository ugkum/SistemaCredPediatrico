using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Controllers;

[Authorize(Roles = "Informatica")]
public class HisGestionController : Controller
{
    private readonly IHisGestionService _gestionService;

    public HisGestionController(IHisGestionService gestionService) => _gestionService = gestionService;

    public IActionResult Index() => RedirectToAction("Index", "Importacion", new { tab = "limpieza" });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarPacientesStaging()
    {
        var n = await _gestionService.LimpiarStagingPacientesAsync();
        TempData["Exito"] = $"MAESTRO_PACIENTE: {n} registros eliminados por completo de la base de datos (staging). Listo para reimportar.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarPersonalStaging()
    {
        var n = await _gestionService.LimpiarStagingPersonalAsync();
        TempData["Exito"] = $"MAESTRO_PERSONAL: {n} registros eliminados por completo de la base de datos (staging). Listo para reimportar.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarRegistradoresStaging()
    {
        var n = await _gestionService.LimpiarStagingRegistradoresAsync();
        TempData["Exito"] = $"MAESTRO_REGISTRADOR: {n} registros eliminados por completo de la base de datos (staging). Listo para reimportar.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarTodosMaestrosStaging()
    {
        var (p, pe, r) = await _gestionService.LimpiarTodosMaestrosStagingAsync();
        TempData["Exito"] = $"Los 3 maestros borrados por completo: Paciente {p}, Personal {pe}, Registrador {r}. Puede importar datos actualizados.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarPacientesImportados()
    {
        var n = await _gestionService.LimpiarPacientesImportadosAsync();
        TempData["Exito"] = $"Pacientes importados eliminados: {n} (incluye staging pacientes).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LimpiarNominalMes(int anio, int mes)
    {
        var n = await _gestionService.LimpiarNominalMesAsync(anio, mes);
        TempData["Exito"] = $"Periodo {mes:D2}/{anio} limpiado: {n} registros (nominal + controles importados del mes).";
        return RedirectToAction(nameof(Index));
    }
}
