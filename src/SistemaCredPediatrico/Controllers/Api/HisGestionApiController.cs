using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Controllers.Api;

[Authorize(Roles = "Informatica")]
[ApiController]
[Route("api/his/gestion")]
public class HisGestionApiController : ControllerBase
{
    private readonly IHisGestionService _gestionService;

    public HisGestionApiController(IHisGestionService gestionService) => _gestionService = gestionService;

    [HttpGet("panel")]
    public async Task<IActionResult> Panel()
    {
        var vm = await _gestionService.ObtenerPanelAsync();
        return Ok(new
        {
            vm.StagingPacientes,
            vm.StagingPersonal,
            vm.StagingRegistradores,
            vm.StagingNominal,
            vm.PacientesImportados,
            vm.ControlesImportados,
            vm.MaestrosEstablecimientos,
            vm.MaestrosCargados,
            nominalPorMes = vm.NominalPorMes.Select(n => new
            {
                n.Anio,
                n.Mes,
                n.PeriodoTexto,
                n.FilasStaging,
                n.ControlesProduccion,
                n.PacientesDistintos,
                n.Procesado
            })
        });
    }

    [HttpPost("limpiar/maestros-staging")]
    public async Task<IActionResult> LimpiarTodosMaestrosStaging()
    {
        var (p, pe, r) = await _gestionService.LimpiarTodosMaestrosStagingAsync();
        return Ok(new { mensaje = $"Maestros staging borrados: Paciente {p}, Personal {pe}, Registrador {r}.", p, pe, r });
    }

    [HttpPost("limpiar/pacientes-staging")]
    public async Task<IActionResult> LimpiarPacientesStaging()
    {
        var n = await _gestionService.LimpiarStagingPacientesAsync();
        return Ok(new { mensaje = $"MAESTRO_PACIENTE staging: {n} registros eliminados.", eliminados = n });
    }

    [HttpPost("limpiar/personal-staging")]
    public async Task<IActionResult> LimpiarPersonalStaging()
    {
        var n = await _gestionService.LimpiarStagingPersonalAsync();
        return Ok(new { mensaje = $"MAESTRO_PERSONAL staging: {n} registros eliminados.", eliminados = n });
    }

    [HttpPost("limpiar/registradores-staging")]
    public async Task<IActionResult> LimpiarRegistradoresStaging()
    {
        var n = await _gestionService.LimpiarStagingRegistradoresAsync();
        return Ok(new { mensaje = $"MAESTRO_REGISTRADOR staging: {n} registros eliminados.", eliminados = n });
    }

    [HttpPost("limpiar/pacientes-importados")]
    public async Task<IActionResult> LimpiarPacientesImportados()
    {
        var n = await _gestionService.LimpiarPacientesImportadosAsync();
        return Ok(new { mensaje = $"Pacientes importados eliminados: {n}.", eliminados = n });
    }

    [HttpPost("limpiar/nominal-mes")]
    public async Task<IActionResult> LimpiarNominalMes([FromBody] LimpiarNominalRequest req)
    {
        var n = await _gestionService.LimpiarNominalMesAsync(req.Anio, req.Mes);
        return Ok(new { mensaje = $"Periodo {req.Mes:D2}/{req.Anio} limpiado: {n} registros.", eliminados = n });
    }

    public record LimpiarNominalRequest(int Anio, int Mes);
}
