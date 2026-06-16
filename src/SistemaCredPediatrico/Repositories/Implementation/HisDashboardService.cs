using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class HisDashboardService : IHisDashboardService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(3);

    private readonly DatabaseContext _context;
    private readonly IHisCatalogoService _catalogoService;
    private readonly IMemoryCache _cache;

    public HisDashboardService(
        DatabaseContext context,
        IControlIntegradoService credService,
        IHisCatalogoService catalogoService,
        IMemoryCache cache)
    {
        _context = context;
        _catalogoService = catalogoService;
        _cache = cache;
    }

    public Task<HisDashboardViewModel> ObtenerDashboardAsync(int? idIpress, int? idMicrored, int? idRed)
    {
        var key = $"his-dash:{idIpress}:{idMicrored}:{idRed}";
        return _cache.GetOrCreateAsync(key, async e =>
        {
            e.AbsoluteExpirationRelativeToNow = CacheTtl;
            e.Size = 1;
            return await CargarDashboardAsync(idIpress, idMicrored, idRed);
        })!;
    }

    private async Task<HisDashboardViewModel> CargarDashboardAsync(int? idIpress, int? idMicrored, int? idRed)
    {
        var vm = new HisDashboardViewModel();
        var hoy = DateTime.Today;
        var idsPacientes = QueryIdsPacientesHis(idIpress, idMicrored, idRed);

        vm.PacientesImportados = await idsPacientes.CountAsync();

        vm.ControlesRealizados = await _context.ControlIntegrados
            .AsNoTracking()
            .CountAsync(c => c.ImportadoHis && c.Realizado && idsPacientes.Contains(c.IdPaciente));

        vm.HemoglobinasRegistradas = await _context.Hemoglobinas
            .AsNoTracking()
            .CountAsync(h => idsPacientes.Contains(h.IdPaciente));

        vm.EstablecimientosMapeados = await _context.HisEstablecimientos.CountAsync(e => e.IdIpress != null);
        vm.EstablecimientosSinMapear = await _context.HisEstablecimientos.CountAsync(e => e.IdIpress == null);

        var (ups, cpms) = await _catalogoService.ObtenerConteosAsync();
        vm.CatalogoUpsCargado = ups;
        vm.CatalogoCpmsCargado = cpms;

        vm.Historial = await _context.HisImportaciones
            .OrderByDescending(i => i.FechaInicio)
            .Take(5)
            .ToListAsync();
        vm.UltimaImportacion = vm.Historial.FirstOrDefault();

        var codigos = await _context.ControlIntegrados
            .AsNoTracking()
            .Where(c => c.ImportadoHis && c.HisCodigoItem != null && idsPacientes.Contains(c.IdPaciente))
            .GroupBy(c => c.HisCodigoItem!)
            .Select(g => new { Codigo = g.Key, Cantidad = g.Count() })
            .OrderByDescending(x => x.Cantidad)
            .Take(8)
            .ToListAsync();

        foreach (var c in codigos)
        {
            vm.CodigosFrecuentes.Add(new HisCodigoResumen
            {
                CodigoItem = c.Codigo,
                Descripcion = await _catalogoService.ObtenerDescripcionCpmsAsync(c.Codigo),
                Cantidad = c.Cantidad
            });
        }

        var recientes = await QueryPacientesHis(idIpress, idMicrored, idRed)
            .OrderByDescending(p => p.FechaRegistro)
            .Take(15)
            .Select(p => new
            {
                p.IdPaciente,
                p.Apellidos,
                p.Nombres,
                p.Dni,
                p.FechaNacimiento,
                IpressNombre = p.Ipress != null ? p.Ipress.Nombre : "—"
            })
            .ToListAsync();

        var idsRecientes = recientes.Select(p => p.IdPaciente).ToList();

        var resumenes = idsRecientes.Count == 0
            ? new Dictionary<int, CredResumenPaciente>()
            : await _context.CredResumenesPaciente
                .AsNoTracking()
                .Where(r => idsRecientes.Contains(r.IdPaciente))
                .ToDictionaryAsync(r => r.IdPaciente);

        var realizadosMap = idsRecientes.Count == 0
            ? new Dictionary<int, int>()
            : await _context.ControlIntegrados
                .AsNoTracking()
                .Where(c => idsRecientes.Contains(c.IdPaciente) && c.Realizado)
                .GroupBy(c => c.IdPaciente)
                .Select(g => new { g.Key, Total = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Total);

        int pendientesTotal = 0, vencidosTotal = 0;
        foreach (var p in recientes)
        {
            var edadMeses = (int)((hoy - p.FechaNacimiento).TotalDays / 30.44);
            var realizados = realizadosMap.GetValueOrDefault(p.IdPaciente);

            int pendientes;
            int vencidos;
            if (resumenes.TryGetValue(p.IdPaciente, out var resumen))
            {
                pendientes = resumen.ControlesPendientes;
                vencidos = resumen.ControlesVencidos;
            }
            else
            {
                pendientes = 0;
                vencidos = 0;
            }

            pendientesTotal += pendientes;
            vencidosTotal += vencidos;

            vm.PacientesRecientes.Add(new HisPacienteResumen
            {
                IdPaciente = p.IdPaciente,
                NombreCompleto = $"{p.Apellidos}, {p.Nombres}",
                Dni = p.Dni ?? "",
                Ipress = p.IpressNombre,
                ControlesRealizados = realizados,
                ControlesPendientes = pendientes,
                EdadMeses = edadMeses
            });
        }

        vm.ControlesPendientes = pendientesTotal;
        vm.ControlesVencidos = vencidosTotal;

        return vm;
    }

    private IQueryable<Paciente> QueryPacientesHis(int? idIpress, int? idMicrored, int? idRed)
    {
        var q = _context.Pacientes.AsNoTracking().Where(p => p.ImportadoHis);

        if (idIpress.HasValue)
            return q.Where(p => p.IdIpress == idIpress);

        if (idMicrored.HasValue)
        {
            return from p in q
                   join i in _context.IpressList.AsNoTracking() on p.IdIpress equals i.IdIpress
                   where i.IdMicrored == idMicrored
                   select p;
        }

        if (idRed.HasValue)
        {
            return from p in q
                   join i in _context.IpressList.AsNoTracking() on p.IdIpress equals i.IdIpress
                   join m in _context.Microredes.AsNoTracking() on i.IdMicrored equals m.IdMicrored
                   where m.IdRed == idRed
                   select p;
        }

        return q;
    }

    private IQueryable<int> QueryIdsPacientesHis(int? idIpress, int? idMicrored, int? idRed) =>
        QueryPacientesHis(idIpress, idMicrored, idRed).Select(p => p.IdPaciente);
}
