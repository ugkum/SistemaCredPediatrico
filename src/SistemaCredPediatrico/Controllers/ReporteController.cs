using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers;

[Authorize]
public class ReporteController : Controller
{
    private readonly IReporteService _reporteService;
    private readonly IOrganizacionService _organizacionService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReporteController(
        IReporteService reporteService,
        IOrganizacionService organizacionService,
        UserManager<ApplicationUser> userManager)
    {
        _reporteService = reporteService;
        _organizacionService = organizacionService;
        _userManager = userManager;
    }

    public IActionResult Index() => RedirectToAction("Index", "Produccion");

    public async Task<IActionResult> ExportarExcel(int? filtroMicro = null, int? filtroIpress = null)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var (idIpress, idMicrored, idRed) = await ResolverFiltrosAsync(userActual, filtroMicro, filtroIpress);
        var bytes = await _reporteService.GenerarExcelHistorialAsync(idIpress, idMicrored, idRed);
        var nombre = $"Historial_CRED_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
    }

    public async Task<IActionResult> ExportarPdf(int idControl)
    {
        var userActual = await _userManager.GetUserAsync(User);
        if (userActual == null) return Unauthorized();

        var control = await _reporteService.ObtenerControlCompletoAsync(idControl);
        if (control?.Paciente == null || !PacienteEstaEnAlcance(control.Paciente, userActual))
            return NotFound();

        var bytes = await _reporteService.GenerarPdfControlAsync(idControl);
        var paciente = control.Paciente;
        var nombre = $"Control_{control.NumeroControl}_{paciente.Apellidos}_{control.FechaControl:yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", nombre);
    }

    private async Task<(int? idIpress, int? idMicrored, int? idRed)> ResolverFiltrosAsync(
        ApplicationUser user, int? filtroMicro, int? filtroIpress)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault();

        int? idIpress = user.IdIpress;
        int? idMicrored = user.IdMicrored;
        int? idRed = user.IdRed;

        if (rol == "JefeRed")
        {
            idMicrored = filtroMicro ?? user.IdMicrored;
            idIpress = filtroIpress;
        }
        else if (rol == "JefeMicrored")
        {
            idIpress = filtroIpress ?? user.IdIpress;
        }

        return (idIpress, idMicrored, idRed);
    }

    private static bool PacienteEstaEnAlcance(Paciente paciente, ApplicationUser user)
    {
        if (user.IdIpress.HasValue) return paciente.IdIpress == user.IdIpress;
        if (user.IdMicrored.HasValue) return paciente.Ipress?.IdMicrored == user.IdMicrored;
        if (user.IdRed.HasValue) return paciente.Ipress?.Microred?.IdRed == user.IdRed;
        return true;
    }
}
