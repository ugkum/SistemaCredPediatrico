using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class CredMaterializadoService : ICredMaterializadoService
{
    private const int BatchSize = 150;

    private readonly DatabaseContext _context;
    private readonly IControlIntegradoService _controlService;

    public CredMaterializadoService(DatabaseContext context, IControlIntegradoService controlService)
    {
        _context = context;
        _controlService = controlService;
    }

    public Task RefrescarPacienteAsync(int idPaciente) =>
        RefrescarPacientesAsync(new[] { idPaciente });

    public async Task RefrescarPacientesAsync(IReadOnlyList<int> idsPaciente)
    {
        if (idsPaciente.Count == 0) return;

        foreach (var lote in idsPaciente.Distinct().Chunk(BatchSize))
        {
            var pacientes = await _context.Pacientes
                .AsNoTracking()
                .Include(p => p.Ipress)!.ThenInclude(i => i!.Microred)
                .Where(p => lote.Contains(p.IdPaciente))
                .ToListAsync();

            var controles = await _context.ControlIntegrados
                .AsNoTracking()
                .Where(c => lote.Contains(c.IdPaciente))
                .ToListAsync();

            var controlesPorPaciente = controles
                .GroupBy(c => c.IdPaciente)
                .ToDictionary(g => g.Key, g => g.ToList());

            await _context.CredAlertasPaciente
                .Where(a => lote.Contains(a.IdPaciente))
                .ExecuteDeleteAsync();

            var resumenesExistentes = await _context.CredResumenesPaciente
                .Where(r => lote.Contains(r.IdPaciente))
                .ToDictionaryAsync(r => r.IdPaciente);

            var ahora = DateTime.Now;
            var hoy = DateTime.Today;
            var nuevasAlertas = new List<CredAlertaPaciente>();

            foreach (var paciente in pacientes)
            {
                controlesPorPaciente.TryGetValue(paciente.IdPaciente, out var realizados);
                realizados ??= new List<ControlIntegrado>();

                var prog = _controlService.GenerarProgramacionEnMemoria(paciente, realizados);
                var (idIpress, idMicrored, idRed) = ObtenerAlcance(paciente);

                nuevasAlertas.AddRange(prog.Select(ctrl => new CredAlertaPaciente
                {
                    IdPaciente = paciente.IdPaciente,
                    IdIpress = idIpress,
                    IdMicrored = idMicrored,
                    IdRed = idRed,
                    FechaProgramada = ctrl.FechaProgramada.Date,
                    GrupoEdad = ctrl.GrupoEdad,
                    NumeroControl = ctrl.NumeroControl,
                    TipoProgramacion = ctrl.TipoProgramacion,
                    Realizado = ctrl.EsRealizado,
                    IdControl = ctrl.IdControlRealizado,
                    TocaHemoglobina = ctrl.TocaHemoglobina,
                    TocaSuplementacion = ctrl.TocaSuplementacion,
                    TocaVitaminaA = ctrl.TocaVitaminaA,
                    TocaTamizajeEDI = ctrl.TocaTamizajeEDI,
                    FechaActualizacion = ahora
                }));

                var pendientes = prog.Count(c => !c.EsRealizado);
                var vencidos = prog.Count(c => !c.EsRealizado && c.FechaProgramada < hoy);
                var proximo = prog.FirstOrDefault(c => !c.EsRealizado);

                if (resumenesExistentes.TryGetValue(paciente.IdPaciente, out var resumen))
                {
                    resumen.ControlesPendientes = pendientes;
                    resumen.ControlesVencidos = vencidos;
                    resumen.ProximoControlFecha = proximo?.FechaProgramada;
                    resumen.ProximoControlDetalle = proximo == null
                        ? null
                        : $"{proximo.GrupoEdad} — Control {proximo.NumeroControl}";
                    resumen.FechaActualizacion = ahora;
                }
                else
                {
                    _context.CredResumenesPaciente.Add(new CredResumenPaciente
                    {
                        IdPaciente = paciente.IdPaciente,
                        ControlesPendientes = pendientes,
                        ControlesVencidos = vencidos,
                        ProximoControlFecha = proximo?.FechaProgramada,
                        ProximoControlDetalle = proximo == null
                            ? null
                            : $"{proximo.GrupoEdad} — Control {proximo.NumeroControl}",
                        FechaActualizacion = ahora
                    });
                }
            }

            if (nuevasAlertas.Count > 0)
                await _context.CredAlertasPaciente.AddRangeAsync(nuevasAlertas);

            await _context.SaveChangesAsync();
        }
    }

    public async Task RefrescarAlcanceAsync(int? idIpress, int? idMicrored, int? idRed)
    {
        var ids = await ObtenerIdsPacientesAlcanceAsync(idIpress, idMicrored, idRed);
        await RefrescarPacientesAsync(ids);
        await RefrescarResumenMensualAsync(DateTime.Today.Year, DateTime.Today.Month, idIpress, idMicrored, idRed);
    }

    public async Task RefrescarTodosAsync()
    {
        var ids = await _context.Pacientes.Select(p => p.IdPaciente).ToListAsync();
        await RefrescarPacientesAsync(ids);

        var hoy = DateTime.Today;
        await RefrescarResumenMensualAsync(hoy.Year, hoy.Month, null, null, null);

        var ipressIds = await _context.IpressList.Select(i => i.IdIpress).ToListAsync();
        foreach (var idIpress in ipressIds)
            await RefrescarResumenMensualAsync(hoy.Year, hoy.Month, idIpress, null, null);
    }

    public async Task<int> RefrescarMaterializacionPendienteAsync(int lote = 250, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sinResumen = await _context.Pacientes
            .Where(p => !_context.CredResumenesPaciente.Any(r => r.IdPaciente == p.IdPaciente))
            .OrderBy(p => p.IdPaciente)
            .Take(lote)
            .Select(p => p.IdPaciente)
            .ToListAsync(cancellationToken);

        if (sinResumen.Count > 0)
        {
            await RefrescarPacientesAsync(sinResumen);
            return sinResumen.Count;
        }

        var limite = DateTime.Now.AddHours(-2);
        var desactualizados = await _context.CredResumenesPaciente
            .Where(r => r.FechaActualizacion < limite)
            .OrderBy(r => r.FechaActualizacion)
            .Take(lote)
            .Select(r => r.IdPaciente)
            .ToListAsync(cancellationToken);

        if (desactualizados.Count > 0)
        {
            await RefrescarPacientesAsync(desactualizados);
            return desactualizados.Count;
        }

        var hoy = DateTime.Today;
        await RefrescarResumenMensualAsync(hoy.Year, hoy.Month, null, null, null);
        return 0;
    }

    public async Task RefrescarResumenMensualAsync(int anio, int mes, int? idIpress, int? idMicrored, int? idRed)
    {
        var inicioMes = new DateTime(anio, mes, 1);
        var finMes = inicioMes.AddMonths(1);
        var hoy = DateTime.Today;
        var limiteProximos = hoy.AddDays(7);

        var existente = await _context.CredResumenesMensuales.FirstOrDefaultAsync(r =>
            r.Anio == anio && r.Mes == mes &&
            r.IdIpress == idIpress && r.IdMicrored == idMicrored && r.IdRed == idRed);

        var controlesQuery = _context.ControlIntegrados
            .Where(c => c.Realizado && c.FechaControl >= inicioMes && c.FechaControl < finMes);
        var alertasQuery = _context.CredAlertasPaciente.AsQueryable();

        if (idIpress.HasValue)
        {
            controlesQuery = controlesQuery.Where(c => c.Paciente != null && c.Paciente.IdIpress == idIpress);
            alertasQuery = alertasQuery.Where(a => a.IdIpress == idIpress);
        }
        else if (idMicrored.HasValue)
        {
            controlesQuery = controlesQuery.Where(c =>
                c.Paciente != null && c.Paciente.Ipress != null && c.Paciente.Ipress.IdMicrored == idMicrored);
            alertasQuery = alertasQuery.Where(a => a.IdMicrored == idMicrored);
        }
        else if (idRed.HasValue)
        {
            controlesQuery = controlesQuery.Where(c =>
                c.Paciente != null && c.Paciente.Ipress != null && c.Paciente.Ipress.Microred != null
                && c.Paciente.Ipress.Microred.IdRed == idRed);
            alertasQuery = alertasQuery.Where(a => a.IdRed == idRed);
        }

        var realizados = await controlesQuery.CountAsync();
        var programados = await alertasQuery
            .CountAsync(a => a.FechaProgramada >= inicioMes && a.FechaProgramada < finMes);
        var vencidosActivos = await alertasQuery
            .CountAsync(a => !a.Realizado && a.FechaProgramada < hoy);
        var proximos7 = await alertasQuery
            .CountAsync(a => !a.Realizado && a.FechaProgramada >= hoy && a.FechaProgramada <= limiteProximos);
        var pacientesActivos = await alertasQuery
            .Where(a => a.FechaProgramada >= inicioMes && a.FechaProgramada < finMes)
            .Select(a => a.IdPaciente)
            .Distinct()
            .CountAsync();

        if (existente == null)
        {
            _context.CredResumenesMensuales.Add(new CredResumenMensual
            {
                Anio = anio,
                Mes = mes,
                IdIpress = idIpress,
                IdMicrored = idMicrored,
                IdRed = idRed,
                ControlesRealizados = realizados,
                EventosProgramados = programados,
                ControlesVencidosActivos = vencidosActivos,
                ControlesProximos7Dias = proximos7,
                PacientesActivos = pacientesActivos,
                FechaActualizacion = DateTime.Now
            });
        }
        else
        {
            existente.ControlesRealizados = realizados;
            existente.EventosProgramados = programados;
            existente.ControlesVencidosActivos = vencidosActivos;
            existente.ControlesProximos7Dias = proximos7;
            existente.PacientesActivos = pacientesActivos;
            existente.FechaActualizacion = DateTime.Now;
        }

        await _context.SaveChangesAsync();
    }

    private async Task<List<int>> ObtenerIdsPacientesAlcanceAsync(int? idIpress, int? idMicrored, int? idRed)
    {
        var query = _context.Pacientes.AsQueryable();

        if (idIpress.HasValue)
            query = query.Where(p => p.IdIpress == idIpress);
        else if (idMicrored.HasValue)
            query = query.Where(p => p.Ipress != null && p.Ipress.IdMicrored == idMicrored);
        else if (idRed.HasValue)
            query = query.Where(p => p.Ipress != null && p.Ipress.Microred != null
                && p.Ipress.Microred.IdRed == idRed);

        return await query.Select(p => p.IdPaciente).ToListAsync();
    }

    private static (int? idIpress, int? idMicrored, int? idRed) ObtenerAlcance(Paciente paciente)
    {
        var idIpress = paciente.IdIpress;
        var idMicrored = paciente.Ipress?.IdMicrored;
        var idRed = paciente.Ipress?.Microred?.IdRed;
        return (idIpress, idMicrored, idRed);
    }
}
