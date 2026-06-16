using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisGestionService : IHisGestionService
{
    private readonly DatabaseContext _context;
    private readonly IHisMaestrosService _maestrosService;

    public HisGestionService(DatabaseContext context, IHisMaestrosService maestrosService)
    {
        _context = context;
        _maestrosService = maestrosService;
    }

    public async Task<HisGestionViewModel> ObtenerPanelAsync()
    {
        var vm = new HisGestionViewModel
        {
            StagingPacientes = await _context.HisPacientesStaging.CountAsync(),
            StagingPersonal = await _context.HisPersonalStaging.CountAsync(),
            StagingRegistradores = await _context.HisRegistradoresStaging.CountAsync(),
            StagingNominal = await _context.HisNominalStaging.CountAsync(),
            PacientesImportados = await _context.Pacientes.CountAsync(p => p.ImportadoHis),
            ControlesImportados = await _context.ControlIntegrados.CountAsync(c => c.ImportadoHis),
            MaestrosEstablecimientos = await _context.HisEstablecimientos.CountAsync(),
            MaestrosCargados = await _maestrosService.EstanCargadosAsync(),
            UltimasImportaciones = await _context.HisImportaciones
                .OrderByDescending(i => i.FechaInicio).Take(8).ToListAsync()
        };

        var grupos = await _context.HisNominalStaging
            .GroupBy(n => new { n.Anio, n.Mes })
            .Select(g => new
            {
                g.Key.Anio,
                g.Key.Mes,
                Filas = g.Count(),
                Pacientes = g.Select(x => x.IdPacienteHis).Distinct().Count(),
                Procesados = g.Count(x => x.Procesado)
            })
            .OrderByDescending(x => x.Anio).ThenByDescending(x => x.Mes)
            .ToListAsync();

        foreach (var g in grupos)
        {
            var inicio = new DateTime(g.Anio, g.Mes, 1);
            var fin = inicio.AddMonths(1);
            var controles = await _context.ControlIntegrados.CountAsync(c =>
                c.ImportadoHis && c.FechaControl >= inicio && c.FechaControl < fin);

            vm.NominalPorMes.Add(new HisNominalMesResumen
            {
                Anio = g.Anio,
                Mes = g.Mes,
                PeriodoTexto = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Mes)} {g.Anio}",
                FilasStaging = g.Filas,
                PacientesDistintos = g.Pacientes,
                ControlesProduccion = controles,
                Procesado = g.Procesados == g.Filas && g.Filas > 0
            });
        }

        return vm;
    }

    public async Task<int> LimpiarStagingPacientesAsync()
    {
        var n = await _context.HisPacientesStaging.CountAsync();
        _context.HisPacientesStaging.RemoveRange(_context.HisPacientesStaging);
        await _context.SaveChangesAsync();
        return n;
    }

    public async Task<int> LimpiarStagingPersonalAsync()
    {
        var n = await _context.HisPersonalStaging.CountAsync();
        _context.HisPersonalStaging.RemoveRange(_context.HisPersonalStaging);
        await _context.SaveChangesAsync();
        return n;
    }

    public async Task<int> LimpiarStagingRegistradoresAsync()
    {
        var n = await _context.HisRegistradoresStaging.CountAsync();
        _context.HisRegistradoresStaging.RemoveRange(_context.HisRegistradoresStaging);
        await _context.SaveChangesAsync();
        return n;
    }

    public async Task<int> LimpiarStagingNominalCompletoAsync()
    {
        var n = await _context.HisNominalStaging.CountAsync();
        _context.HisNominalStaging.RemoveRange(_context.HisNominalStaging);
        await _context.SaveChangesAsync();
        return n;
    }

    public async Task<int> LimpiarNominalMesAsync(int anio, int mes)
    {
        var inicio = new DateTime(anio, mes, 1);
        var fin = inicio.AddMonths(1);

        var controles = await _context.ControlIntegrados
            .Where(c => c.ImportadoHis && c.FechaControl >= inicio && c.FechaControl < fin)
            .ToListAsync();
        var idsPacientes = controles.Select(c => c.IdPaciente).Distinct().ToList();

        _context.ControlIntegrados.RemoveRange(controles);

        var hbs = await _context.Hemoglobinas
            .Where(h => idsPacientes.Contains(h.IdPaciente) &&
                        h.FechaEvaluacion >= inicio && h.FechaEvaluacion < fin &&
                        h.UsuarioRegistro == "IMPORT-HIS")
            .ToListAsync();
        _context.Hemoglobinas.RemoveRange(hbs);

        var nominal = await _context.HisNominalStaging
            .Where(n => n.Anio == anio && n.Mes == mes)
            .ToListAsync();
        _context.HisNominalStaging.RemoveRange(nominal);

        await _context.SaveChangesAsync();
        return nominal.Count + controles.Count;
    }

    public async Task<(int Pacientes, int Personal, int Registradores)> LimpiarTodosMaestrosStagingAsync()
    {
        var p = await LimpiarStagingPacientesAsync();
        var pe = await LimpiarStagingPersonalAsync();
        var r = await LimpiarStagingRegistradoresAsync();
        return (p, pe, r);
    }

    public async Task<int> LimpiarPacientesImportadosAsync()
    {
        var ids = await _context.Pacientes
            .Where(p => p.ImportadoHis)
            .Select(p => p.IdPaciente)
            .ToListAsync();

        if (ids.Count == 0)
        {
            _context.HisPacientesStaging.RemoveRange(_context.HisPacientesStaging);
            await _context.SaveChangesAsync();
            return 0;
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            // Romper ciclos de IdPacienteReferenciaDuplicado antes de borrar
            await _context.Pacientes
                .Where(p => p.ImportadoHis)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.IdPacienteReferenciaDuplicado, (int?)null)
                    .SetProperty(p => p.EsDuplicadoDni, false));

            await _context.Pacientes
                .Where(p => !p.ImportadoHis
                    && p.IdPacienteReferenciaDuplicado != null
                    && ids.Contains(p.IdPacienteReferenciaDuplicado.Value))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.IdPacienteReferenciaDuplicado, (int?)null)
                    .SetProperty(p => p.EsDuplicadoDni, false));

            var controles = await _context.ControlIntegrados
                .Where(c => ids.Contains(c.IdPaciente))
                .ToListAsync();
            _context.ControlIntegrados.RemoveRange(controles);

            var hemoglobinas = await _context.Hemoglobinas
                .Where(h => ids.Contains(h.IdPaciente))
                .ToListAsync();
            _context.Hemoglobinas.RemoveRange(hemoglobinas);

            await _context.AtencionesProduccion
                .Where(a => a.IdPaciente != null && ids.Contains(a.IdPaciente.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.IdPaciente, (int?)null));

            var pacientes = await _context.Pacientes.Where(p => p.ImportadoHis).ToListAsync();
            var n = pacientes.Count;
            _context.Pacientes.RemoveRange(pacientes);
            _context.HisPacientesStaging.RemoveRange(_context.HisPacientesStaging);

            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return n;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
