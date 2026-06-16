using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Fed;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services.IndicadoresMaterno;

public interface IIndicadoresMaternoService
{
    Task<IndicadoresMaternoDashboardVm> ObtenerDashboardAsync(
        HisAlcance alcance,
        string rol,
        int anio,
        int? mes,
        int? filtroMicro,
        int? filtroIpress,
        string? agrupar);
}

public class IndicadoresMaternoService : IIndicadoresMaternoService
{
    private readonly DatabaseContext _context;
    private readonly IOrganizacionService _organizacion;

    public IndicadoresMaternoService(DatabaseContext context, IOrganizacionService organizacion)
    {
        _context = context;
        _organizacion = organizacion;
    }

    public async Task<IndicadoresMaternoDashboardVm> ObtenerDashboardAsync(
        HisAlcance alcance,
        string rol,
        int anio,
        int? mes,
        int? filtroMicro,
        int? filtroIpress,
        string? agrupar)
    {
        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicro, filtroIpress);
        var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress, alcance.EsSuperAdmin);

        agrupar = NormalizarAgrupar(agrupar ?? HisMaternoGestionHelper.ResolverAgruparDefault(rol, filtroIpress, filtroMicro), rol, filtroIpress);

        var vm = new IndicadoresMaternoDashboardVm
        {
            Rol = rol,
            Anio = anio,
            Mes = mes,
            Agrupar = agrupar,
            Subtitulo = ConstruirSubtitulo(anio, mes, agrupar, idIpress, idMicrored)
        };

        if (!alcance.EsSuperAdmin && estIds.Count == 0)
        {
            vm.Filtros = await CargarFiltrosAsync(alcance, rol, filtroMicro);
            return vm;
        }

        var flags = await CalcularFlagsAsync(anio, mes, estIds, alcance.EsSuperAdmin);
        vm.Filas = AgregarFilas(flags, agrupar, mes);
        vm.Resumen = SumarResumenDesdeFlags(flags, mes);
        vm.Filtros = await CargarFiltrosAsync(alcance, rol, filtroMicro);
        return vm;
    }

    private static string NormalizarAgrupar(string agrupar, string rol, int? filtroIpress)
    {
        agrupar = agrupar.ToLowerInvariant();
        if (agrupar is not ("mes" or "ipress" or "microred")) agrupar = "mes";
        if (rol is "Enfermero" or "Tecnico") agrupar = "mes";
        if (filtroIpress.HasValue) agrupar = "mes";
        return agrupar;
    }

    private static string ConstruirSubtitulo(int anio, int? mes, string agrupar, int? idIpress, int? idMicrored)
    {
        var partes = new List<string> { $"Año {anio}" };
        if (mes.HasValue) partes.Add(HisMaternoGestionHelper.MesLargo(mes.Value));
        partes.Add(agrupar switch
        {
            "ipress" => "Por IPRESS",
            "microred" => "Por microred",
            _ => "Tendencia mensual"
        });
        if (idIpress.HasValue) partes.Add("IPRESS seleccionada");
        else if (idMicrored.HasValue) partes.Add("Microred seleccionada");
        return string.Join(" · ", partes);
    }

    private async Task<Dictionary<MaternoPacienteMesKey, MaternoPacienteFlags>> CalcularFlagsAsync(
        int anio, int? mes, HashSet<int> estIds, bool sinFiltroEst)
    {
        var query = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.Anio == anio);

        if (mes.HasValue)
            query = query.Where(n => n.Mes == mes.Value);

        if (!sinFiltroEst)
            query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

        query = query.Where(n =>
            n.CodigoItem.StartsWith("Z359")
            || n.CodigoItem.StartsWith("99199.26")
            || n.CodigoItem.StartsWith("Z298")
            || n.CodigoItem.StartsWith("O800"));

        var rows = await query
            .Select(n => new
            {
                n.Anio,
                n.Mes,
                n.IdEstablecimiento,
                n.IdPacienteHis,
                n.IdCita,
                n.CodigoItem,
                n.IdCorrelativo,
                n.ValorLab,
                n.TipoEdad,
                n.EdadReg
            })
            .ToListAsync();

        var citasGestante = rows
            .Where(r => HisMaternoGestionHelper.EsCodigo(r.CodigoItem, "Z3592", "Z3593"))
            .Select(r => r.IdCita)
            .ToHashSet();

        var estMap = await CargarMapaEstablecimientosAsync(
            rows.Select(r => r.IdEstablecimiento).Distinct().ToList());

        var acc = new Dictionary<MaternoPacienteMesKey, MaternoPacienteFlags>();

        foreach (var r in rows)
        {
            var key = new MaternoPacienteMesKey
            {
                Anio = r.Anio,
                Mes = r.Mes,
                IdEstablecimiento = r.IdEstablecimiento,
                IdPaciente = r.IdPacienteHis
            };

            if (!acc.TryGetValue(key, out var f))
            {
                estMap.TryGetValue(r.IdEstablecimiento, out var est);
                f = new MaternoPacienteFlags
                {
                    MicroRed = est.MicroRed ?? "",
                    NombreEst = est.Nombre ?? $"EESS {r.IdEstablecimiento}"
                };
            }

            if (HisMaternoGestionHelper.EsGestanteCaptada(r.CodigoItem, r.IdCorrelativo, r.ValorLab))
                f.Captada = true;
            if (HisMaternoGestionHelper.EsGestanteControlada(r.CodigoItem, r.IdCorrelativo, r.ValorLab))
                f.Controlada = true;
            if (HisMaternoGestionHelper.EsGestanteITrimestre(r.CodigoItem, r.IdCorrelativo, r.ValorLab))
                f.ITrimestre = true;
            if (HisMaternoGestionHelper.EsAdolescente(r.CodigoItem, r.IdCorrelativo, r.ValorLab, r.TipoEdad, r.EdadReg))
                f.Adolescente = true;
            if (HisMaternoGestionHelper.EsSuplementada(r.CodigoItem, r.IdCorrelativo, r.ValorLab, r.IdCita, citasGestante))
                f.Suplementada = true;
            if (HisMaternoGestionHelper.EsPartoInstitucional(r.CodigoItem, r.ValorLab))
                f.PartoInst = true;

            acc[key] = f;
        }

        return acc;
    }

    private static List<IndicadoresMaternoFilaVm> AgregarFilas(
        Dictionary<MaternoPacienteMesKey, MaternoPacienteFlags> flags,
        string agrupar,
        int? mesFiltro)
    {
        var grupos = new Dictionary<string, (IndicadoresMaternoFilaVm Fila, HashSet<long> Captadas, HashSet<long> Controladas,
            HashSet<long> Suplementadas, HashSet<long> ITrim, HashSet<long> Adol, HashSet<long> Parto)>();

        foreach (var (key, f) in flags)
        {
            var (clave, etiqueta, mesNum, micro, est) = agrupar switch
            {
                "ipress" => ($"E{key.IdEstablecimiento}", f.NombreEst, key.Mes, f.MicroRed, f.NombreEst),
                "microred" => ($"M{f.MicroRed}", string.IsNullOrWhiteSpace(f.MicroRed) ? "Sin microred" : f.MicroRed, key.Mes, f.MicroRed, null),
                _ => ($"MES{key.Mes:D2}", HisMaternoGestionHelper.MesCorto(key.Mes), key.Mes, f.MicroRed, f.NombreEst)
            };

            if (mesFiltro.HasValue && agrupar != "mes" && key.Mes != mesFiltro.Value)
                continue;

            if (!grupos.TryGetValue(clave, out var g))
            {
                g = (new IndicadoresMaternoFilaVm
                {
                    Clave = clave,
                    Etiqueta = etiqueta,
                    Mes = mesNum,
                    MicroRed = micro,
                    NombreEstablecimiento = est
                }, [], [], [], [], [], []);
            }

            var fila = g.Fila;
            if (f.Captada && g.Captadas.Add(key.IdPaciente)) fila.GestanteCaptada++;
            if (f.Controlada && g.Controladas.Add(key.IdPaciente)) fila.GestanteControlada++;
            if (f.Suplementada && g.Suplementadas.Add(key.IdPaciente)) fila.GestanteSuplementada++;
            if (f.ITrimestre && g.ITrim.Add(key.IdPaciente)) fila.GestanteITrimestre++;
            if (f.Adolescente && g.Adol.Add(key.IdPaciente)) fila.Adolescente++;
            if (f.PartoInst && g.Parto.Add(key.IdPaciente)) fila.PartoInstitucional++;

            grupos[clave] = (fila, g.Captadas, g.Controladas, g.Suplementadas, g.ITrim, g.Adol, g.Parto);
        }

        return grupos.Values
            .Select(x => x.Fila)
            .OrderBy(f => agrupar == "mes" ? f.Mes : 0)
            .ThenBy(f => f.Etiqueta)
            .ToList();
    }

    private static IndicadoresMaternoResumenVm SumarResumenDesdeFlags(
        Dictionary<MaternoPacienteMesKey, MaternoPacienteFlags> flags, int? mesFiltro)
    {
        var capt = new HashSet<long>();
        var ctrl = new HashSet<long>();
        var supl = new HashSet<long>();
        var itrim = new HashSet<long>();
        var adol = new HashSet<long>();
        var parto = new HashSet<long>();

        foreach (var (key, f) in flags)
        {
            if (mesFiltro.HasValue && key.Mes != mesFiltro.Value) continue;
            if (f.Captada) capt.Add(key.IdPaciente);
            if (f.Controlada) ctrl.Add(key.IdPaciente);
            if (f.Suplementada) supl.Add(key.IdPaciente);
            if (f.ITrimestre) itrim.Add(key.IdPaciente);
            if (f.Adolescente) adol.Add(key.IdPaciente);
            if (f.PartoInst) parto.Add(key.IdPaciente);
        }

        return new IndicadoresMaternoResumenVm
        {
            GestanteCaptada = capt.Count,
            GestanteControlada = ctrl.Count,
            GestanteSuplementada = supl.Count,
            GestanteITrimestre = itrim.Count,
            Adolescente = adol.Count,
            PartoInstitucional = parto.Count
        };
    }

    private async Task<Dictionary<int, (string? Nombre, string? MicroRed)>> CargarMapaEstablecimientosAsync(List<int> ids)
    {
        if (ids.Count == 0) return [];
        var rows = await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => ids.Contains(e.IdEstablecimientoHis))
            .Select(e => new { e.IdEstablecimientoHis, e.Nombre, e.MicroRed })
            .ToListAsync();
        return rows.ToDictionary(e => e.IdEstablecimientoHis, e => (e.Nombre, e.MicroRed));
    }

    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(
        int? idRed, int? idMicrored, int? idIpress, bool superAdmin)
    {
        if (superAdmin && !FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
            return [];

        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return superAdmin ? [] : new HashSet<int>();

        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue) ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0) return new HashSet<int>();

        return (await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis)
            .ToListAsync()).ToHashSet();
    }

    private async Task<IndicadoresMaternoFiltrosVm> CargarFiltrosAsync(HisAlcance alcance, string rol, int? filtroMicro)
    {
        var f = new IndicadoresMaternoFiltrosVm
        {
            AgrupacionesPermitidas = ResolverAgrupaciones(rol)
        };

        if (rol is "JefeRed" or "Informatica" or "SuperAdmin")
        {
            f.MostrarMicrored = rol is "JefeRed" or "Informatica" or "SuperAdmin";
            if (alcance.IdRed.HasValue || rol == "SuperAdmin")
            {
                if (alcance.IdRed.HasValue)
                {
                    var micros = await _organizacion.ListarMicroredesAsync(alcance.IdRed.Value);
                    f.Microredes = micros.Select(m => new SeguimientoOrgItemVm { Id = m.IdMicrored, Nombre = m.Nombre }).ToList();
                }
                var microId = filtroMicro ?? alcance.IdMicrored;
                if (microId.HasValue)
                {
                    f.MostrarIpress = true;
                    var ipress = await _organizacion.ListarIpressAsync(microId.Value);
                    f.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
                }
            }
        }
        else if (rol == "JefeMicrored" && alcance.IdMicrored.HasValue)
        {
            f.MostrarIpress = true;
            var ipress = await _organizacion.ListarIpressAsync(alcance.IdMicrored.Value);
            f.Ipress = ipress.Select(i => new SeguimientoOrgItemVm { Id = i.IdIpress, Nombre = i.Nombre }).ToList();
        }

        return f;
    }

    private static List<string> ResolverAgrupaciones(string rol) => rol switch
    {
        "Enfermero" or "Tecnico" => ["mes"],
        "JefeMicrored" => ["mes", "ipress"],
        _ => ["mes", "ipress", "microred"]
    };
}
