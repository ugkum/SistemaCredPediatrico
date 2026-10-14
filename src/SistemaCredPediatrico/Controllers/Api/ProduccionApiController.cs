using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Controllers.Api;

[ApiController]
[Route("api/produccion")]
[Authorize]
[Produces("application/json")]
public class ProduccionApiController : ControllerBase
{
    private readonly IProduccionPersonalService _produccion;
    private readonly IOrganizacionService _organizacion;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProduccionApiController(
        IProduccionPersonalService produccion,
        IOrganizacionService organizacion,
        UserManager<ApplicationUser> userManager)
    {
        _produccion = produccion;
        _organizacion = organizacion;
        _userManager = userManager;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(
        string? tipo = "personal",
        int? filtroMicro = null,
        int? filtroIpress = null,
        int? filtroAnio = null,
        int? filtroMes = null,
        int? filtroDia = null,
        string? granularidad = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";

        if (!PuedeVerProduccion(rol))
            return Forbid();

        try
        {
            var alcance = ResolverAlcance(user, rol, filtroMicro, filtroIpress);
            var (inicio, fin, gran) = ResolverFecha(filtroAnio, filtroMes, filtroDia, granularidad, tipo);

            var vm = await _produccion.ObtenerDashboardAsync(
                inicio, fin, gran,
                alcance.IdIpress, alcance.IdMicrored, alcance.IdRed,
                alcance.VistaRol, tipo ?? "personal", rol);

            vm.Filtros = await CargarFiltrosAsync(user, rol, filtroMicro);

            return Ok(Serializar(vm));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al cargar producción: {ex.Message}" });
        }
    }

    [HttpPost("sincronizar")]
    public async Task<IActionResult> Sincronizar()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        var rol = roles.FirstOrDefault() ?? "";
        if (!PuedeVerProduccion(rol))
            return Forbid();

        try
        {
            var n = await _produccion.SincronizarDesdeNominalAsync();
            return Ok(new
            {
                ok = true,
                mensaje = n > 0 ? $"Se sincronizaron {n} atenciones nuevas." : "No hay atenciones nuevas por sincronizar.",
                nuevas = n
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Error al sincronizar: {ex.Message}" });
        }
    }

    private static bool PuedeVerProduccion(string rol) =>
        rol is "JefeRed" or "JefeMicrored" or "Informatica" or "SuperAdmin";

    private static object Serializar(ProduccionPersonalViewModel vm) => new
    {
        tipo = vm.Tipo,
        rol = vm.Rol,
        vistaRol = vm.VistaRol,
        periodoTexto = vm.PeriodoTexto,
        desde = vm.Desde.ToString("yyyy-MM-dd"),
        hasta = vm.Hasta.ToString("yyyy-MM-dd"),
        granularidad = vm.Granularidad,
        totalAtenciones = vm.TotalAtenciones,
        totalActores = vm.TotalActores,
        totalPacientes = vm.TotalPacientes,
        totalMesAnterior = vm.TotalMesAnterior,
        serieTemporal = vm.SerieTemporal.Select(s => new { label = s.Etiqueta, clave = s.Clave, total = s.Total }),
        porSexo = vm.PorSexo.Select(MapAgrup),
        porTurno = vm.PorTurno.Select(MapAgrup),
        porTurnoSimple = vm.PorTurnoSimple.Select(MapAgrup),
        porDiaSemana = vm.PorDiaSemana.Select(MapAgrup),
        matrizActorDia = MapMatriz(vm.MatrizActorDia),
        matrizActorIpress = MapMatriz(vm.MatrizActorIpress),
        porIpress = vm.PorIpress.Select(MapAgrup),
        porMicrored = vm.PorMicrored.Select(MapAgrup),
        porTipoDocumento = vm.PorTipoDocumento.Select(MapAgrup),
        porActor = vm.PorActor.Select(MapAgrup),
        porEtnia = vm.PorEtnia.Select(MapAgrup),
        topActores = vm.TopActores.Select(t => new
        {
            actor = t.Actor,
            ipress = t.Ipress,
            atenciones = t.Atenciones,
            pacientes = t.Pacientes
        }),
        filtros = new
        {
            microredes = vm.Filtros.Microredes.Select(m => new { id = m.Id, nombre = m.Nombre }),
            ipress = vm.Filtros.Ipress.Select(i => new { id = i.Id, nombre = i.Nombre })
        },
        turnosLeyenda = Helpers.ProduccionTurnoHelper.Turnos.Select(t => new
        {
            clave = t.Clave,
            etiqueta = t.Etiqueta,
            horario = t.Descripcion
        }),
        turnosSimpleLeyenda = Helpers.ProduccionTurnoHelper.TurnosSimple.Select(t => new
        {
            clave = t.Clave,
            etiqueta = t.Etiqueta,
            horario = t.Descripcion
        })
    };

    private static object? MapMatriz(ProduccionMatrizVm? m) =>
        m == null ? null : new
        {
            columnas = m.Columnas,
            filas = m.Filas.Select(f => new { actor = f.Actor, total = f.Total, valores = f.Valores })
        };

    private static object MapAgrup(ProduccionAgrupacionVm x) => new
    {
        clave = x.Clave,
        etiqueta = x.Etiqueta,
        total = x.Total,
        porcentaje = x.Porcentaje
    };

    private async Task<ProduccionFiltrosVm> CargarFiltrosAsync(
        ApplicationUser user, string rol, int? filtroMicro)
    {
        var f = new ProduccionFiltrosVm();
        if (rol is "JefeRed" or "Informatica" && user.IdRed.HasValue)
        {
            var micros = await _organizacion.ListarMicroredesAsync(user.IdRed.Value);
            f.Microredes = micros.Select(m => new ProduccionOpcionVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
            var microId = filtroMicro ?? user.IdMicrored;
            if (microId.HasValue)
            {
                var ipress = await _organizacion.ListarIpressAsync(microId.Value);
                f.Ipress = ipress.Select(i => new ProduccionOpcionVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
            }
        }
        else if (rol == "JefeMicrored" && user.IdMicrored.HasValue)
        {
            var ipress = await _organizacion.ListarIpressAsync(user.IdMicrored.Value);
            f.Ipress = ipress.Select(i => new ProduccionOpcionVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }
        else if (rol == "SuperAdmin")
        {
            // SuperAdmin sin filtro organizacional en UI por ahora
        }

        return f;
    }

    private static (int? IdIpress, int? IdMicrored, int? IdRed, string VistaRol) ResolverAlcance(
        ApplicationUser user, string rol, int? filtroMicro, int? filtroIpress)
    {
        if (rol == "SuperAdmin")
            return (filtroIpress, filtroMicro, null, "red");

        if (rol == "Informatica")
            return (filtroIpress, filtroMicro, user.IdRed, "informatica");

        if (rol == "JefeRed")
            return (filtroIpress, filtroMicro, user.IdRed, "red");

        if (rol == "JefeMicrored")
            return (filtroIpress, user.IdMicrored, user.IdRed, "microred");

        return (user.IdIpress, user.IdMicrored, user.IdRed, "ipress");
    }

    private static (DateTime desde, DateTime hasta, string granularidad) ResolverFecha(
        int? anio, int? mes, int? dia, string? granularidad, string? tipo)
    {
        var hoy = DateTime.Today;
        var y = anio ?? hoy.Year;
        var m = mes ?? hoy.Month;
        m = Math.Clamp(m, 1, 12);

        if (dia.HasValue && dia.Value > 0)
        {
            var d = Math.Clamp(dia.Value, 1, DateTime.DaysInMonth(y, m));
            var fecha = new DateTime(y, m, d);
            return (fecha, fecha, "dia");
        }

        var inicio = new DateTime(y, m, 1);
        var finMes = new DateTime(y, m, DateTime.DaysInMonth(y, m));
        var fin = (y == hoy.Year && m == hoy.Month) ? hoy : finMes;

        var gran = granularidad ?? "dia";
        if (gran is not ("dia" or "semana" or "mes" or "turno"))
            gran = "dia";
        if (gran == "turno" && tipo != "registrador")
            gran = "dia";

        return (inicio, fin, gran);
    }
}
