using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Fed;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/fed")]
[Authorize(Roles = "Informatica,JefeRed,JefeMicrored,Enfermero,Tecnico")]
public class FedConveniosApiController : ControllerBase
{
    private readonly IFedPadronImportService _padronService;
    private readonly IFedSi02Service _si02Service;
    private readonly IFedMc03Service _mc03Service;
    private readonly IFedMc02Service _mc02Service;
    private readonly IFedMc01Service _mc01Service;
    private readonly IFedSi01Service _si01Service;
    private readonly IFedSi03Service _si03Service;
    private readonly IFedVi01Service _vi01Service;
    private readonly IFedQuintilCatalogoService _quintilService;
    private readonly IFedPadronHisCompareService _compareService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IOrganizacionService _organizacionService;

    public FedConveniosApiController(
        IFedPadronImportService padronService,
        IFedSi02Service si02Service,
        IFedMc03Service mc03Service,
        IFedMc02Service mc02Service,
        IFedMc01Service mc01Service,
        IFedSi01Service si01Service,
        IFedSi03Service si03Service,
        IFedVi01Service vi01Service,
        IFedQuintilCatalogoService quintilService,
        IFedPadronHisCompareService compareService,
        UserManager<ApplicationUser> userManager,
        IOrganizacionService organizacionService)
    {
        _padronService = padronService;
        _si02Service = si02Service;
        _mc03Service = mc03Service;
        _mc02Service = mc02Service;
        _mc01Service = mc01Service;
        _si01Service = si01Service;
        _si03Service = si03Service;
        _vi01Service = vi01Service;
        _quintilService = quintilService;
        _compareService = compareService;
        _userManager = userManager;
        _organizacionService = organizacionService;
    }

    [HttpGet("contexto")]
    public async Task<FedConveniosContextoVm> Contexto(int? filtroMicro = null)
    {
        var vm = await _si02Service.ObtenerContextoAsync();
        var (_, rol) = await ObtenerAlcanceAsync();
        await EnriquecerContextoAsync(vm, rol, filtroMicro);
        return vm;
    }

    [HttpGet("padrones")]
    public Task<List<FedPadronResumenVm>> Padrones() => _padronService.ListarImportacionesAsync();

    [HttpPost("padron/importar")]
    [Authorize(Roles = "Informatica,JefeRed")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> ImportarPadron(IFormFile archivo)
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { error = "Seleccione el archivo Excel del padrón nominal." });

        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (ext is not ".xlsx" and not ".xlsm")
            return BadRequest(new { error = "Formato no válido. Use .xlsx o .xlsm" });

        await using var stream = archivo.OpenReadStream();
        var res = await _padronService.ImportarAsync(stream, archivo.FileName, User.Identity?.Name);
        return Ok(res);
    }

    [HttpPost("padron/{id:int}/activar")]
    [Authorize(Roles = "Informatica,JefeRed")]
    public async Task<IActionResult> ActivarPadron(int id)
    {
        await _padronService.ActivarImportacionAsync(id);
        return Ok(new { ok = true });
    }

    [HttpGet("si-02/{ficha}")]
    public async Task<FedSi02PaginaVm> EvaluarSi02(
        string ficha, int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _si02Service.EvaluarAsync(
            alcance, ficha, anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("si-02/{ficha}/export")]
    public async Task<IActionResult> ExportarSi02(
        string ficha, int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _si02Service.GenerarExcelAsync(
                alcance, ficha, anio, mes, idPadron, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            var nombre = $"FED_{ficha.Replace(".", "-")}_{mesTxt}_{anio}.xlsx";
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("mc-02")]
    public async Task<FedSi02PaginaVm> EvaluarMc02(
        int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _mc02Service.EvaluarAsync(
            alcance, anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("mc-02/export")]
    public async Task<IActionResult> ExportarMc02(
        int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _mc02Service.GenerarExcelAsync(
                alcance, anio, mes, idPadron, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_MC-02-01_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("mc-03")]
    public async Task<FedSi02PaginaVm> EvaluarMc03(
        int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _mc03Service.EvaluarAsync(
            alcance, anio, mes, idPadron, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("mc-03/export")]
    public async Task<IActionResult> ExportarMc03(
        int anio, int mes, int? idPadron = null,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _mc03Service.GenerarExcelAsync(
                alcance, anio, mes, idPadron, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_MC-03-01_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("mc-01")]
    public async Task<FedSi02PaginaVm> EvaluarMc01(
        int anio, int mes, string? variante = "depto",
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _mc01Service.EvaluarAsync(
            FedMc01VarianteHelper.Parse(variante), alcance, anio, mes,
            filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("mc-01/export")]
    public async Task<IActionResult> ExportarMc01(
        int anio, int mes, string? variante = "depto",
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var v = FedMc01VarianteHelper.Parse(variante);
            var bytes = await _mc01Service.GenerarExcelAsync(
                v, alcance, anio, mes, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            var slug = FedMc01VarianteHelper.Slug(v);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_MC-01-01_{slug}_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("si-01/{ficha}")]
    public async Task<FedSi02PaginaVm> EvaluarSi01(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _si01Service.EvaluarAsync(
            ficha, alcance, anio, mes, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("si-01/{ficha}/export")]
    public async Task<IActionResult> ExportarSi01(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _si01Service.GenerarExcelAsync(
                ficha, alcance, anio, mes, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_{ficha.Replace(".", "-")}_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("si-03/{ficha}")]
    public async Task<FedSi02PaginaVm> EvaluarSi03(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _si03Service.EvaluarAsync(
            ficha, alcance, anio, mes, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("si-03/{ficha}/export")]
    public async Task<IActionResult> ExportarSi03(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _si03Service.GenerarExcelAsync(
                ficha, alcance, anio, mes, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_{ficha.Replace(".", "-")}_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("vi-01/{ficha}")]
    public async Task<FedSi02PaginaVm> EvaluarVi01(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null,
        int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _vi01Service.EvaluarAsync(
            ficha, alcance, anio, mes, filtroMicro, filtroIpress, pagina, tamano);
    }

    [HttpGet("vi-01/{ficha}/export")]
    public async Task<IActionResult> ExportarVi01(
        string ficha, int anio, int mes,
        int? filtroMicro = null, int? filtroIpress = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _vi01Service.GenerarExcelAsync(
                ficha, alcance, anio, mes, filtroMicro, filtroIpress);
            var mesTxt = new DateTime(anio, mes, 1).ToString("MMMM", new System.Globalization.CultureInfo("es-PE"));
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_{ficha.Replace(".", "-")}_{mesTxt}_{anio}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("quintiles/resumen")]
    public Task<FedQuintilResumenVm> ResumenQuintiles() => _quintilService.ObtenerResumenAsync();

    [HttpPost("quintiles/importar")]
    [Authorize(Roles = "Informatica,JefeRed")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> ImportarQuintiles(IFormFile archivo)
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { error = "Seleccione el Excel de distritos por quintil." });

        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (ext is not ".xlsx" and not ".xlsm")
            return BadRequest(new { error = "Formato no válido. Use .xlsx o .xlsm" });

        await using var stream = archivo.OpenReadStream();
        var res = await _quintilService.ImportarExcelAsync(stream, User.Identity?.Name);
        return Ok(res);
    }

    [HttpGet("padron/compare")]
    public async Task<FedPadronHisComparePaginaVm> CompararPadronHis(
        int? idPadron = null, int? filtroMicro = null, int? filtroIpress = null,
        string? estado = null, int pagina = 1, int tamano = 50)
    {
        var (alcance, _) = await ObtenerAlcanceAsync();
        return await _compareService.CompararAsync(
            alcance, idPadron, filtroMicro, filtroIpress, estado, pagina, tamano);
    }

    [HttpGet("padron/compare/export")]
    public async Task<IActionResult> ExportarCompare(
        int? idPadron = null, int? filtroMicro = null, int? filtroIpress = null, string? estado = null)
    {
        try
        {
            var (alcance, _) = await ObtenerAlcanceAsync();
            var bytes = await _compareService.GenerarExcelAsync(
                alcance, idPadron, filtroMicro, filtroIpress, estado);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"FED_Conciliacion_Padron_HIS_{DateTime.Today:yyyyMMdd}.xlsx");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private async Task<(HisAlcance Alcance, string Rol)> ObtenerAlcanceAsync()
    {
        var user = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("No autenticado.");
        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        return (HisAlcanceFactory.DesdeUsuario(user, rol), rol);
    }

    private async Task EnriquecerContextoAsync(FedConveniosContextoVm vm, string rol, int? filtroMicro)
    {
        vm.Rol = rol;
        vm.MostrarFiltrosOrg = rol is "Informatica" or "JefeRed" or "JefeMicrored" or "Enfermero" or "Tecnico";

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return;

        if (rol == "JefeRed" && user.IdRed.HasValue)
        {
            var microredes = await _organizacionService.ListarMicroredesAsync(user.IdRed.Value);
            vm.Microredes = microredes.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            if (filtroMicro.HasValue)
            {
                var ipress = await _organizacionService.ListarIpressAsync(filtroMicro.Value);
                vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var ipress = await _organizacionService.ListarIpressAsync(user.IdMicrored.Value);
            vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }
        else if (rol == "Informatica" && user.IdRed.HasValue)
        {
            var microredes = await _organizacionService.ListarMicroredesAsync(user.IdRed.Value);
            vm.Microredes = microredes.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            if (filtroMicro.HasValue)
            {
                var ipress = await _organizacionService.ListarIpressAsync(filtroMicro.Value);
                vm.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
    }
}
