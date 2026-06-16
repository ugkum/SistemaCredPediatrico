using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedHisDocumentLoader
{
    public static async Task<Dictionary<string, List<HisNominalStaging>>> CargarPorDocumentosAsync(
        DatabaseContext context,
        List<string> docs,
        DateTime desde,
        DateTime hasta)
    {
        var map = new Dictionary<string, List<HisNominalStaging>>(StringComparer.OrdinalIgnoreCase);
        if (docs.Count == 0) return map;

        var pacHisIds = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var lote in docs.Chunk(800))
        {
            var pacRows = await context.HisPacientesStaging.AsNoTracking()
                .Where(p => p.NumeroDocumento != null && lote.Contains(p.NumeroDocumento))
                .Select(p => new { p.NumeroDocumento, p.IdPacienteHis })
                .ToListAsync();
            foreach (var p in pacRows)
                pacHisIds.TryAdd(p.NumeroDocumento!.Trim().ToUpperInvariant(), p.IdPacienteHis);

            var pacApp = await context.Pacientes.AsNoTracking()
                .Where(p => p.Dni != null && lote.Contains(p.Dni) && p.HisIdPaciente != null)
                .Select(p => new { p.Dni, p.HisIdPaciente })
                .ToListAsync();
            foreach (var p in pacApp)
            {
                if (p.Dni != null && p.HisIdPaciente.HasValue)
                    pacHisIds.TryAdd(p.Dni.Trim().ToUpperInvariant(), p.HisIdPaciente.Value);
            }
        }

        var ids = pacHisIds.Values.Distinct().ToList();
        if (ids.Count == 0) return map;

        var nominal = new List<HisNominalStaging>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await context.HisNominalStaging.AsNoTracking()
                .Where(n => lote.Contains(n.IdPacienteHis))
                .Where(n => n.FechaAtencion >= desde && n.FechaAtencion <= hasta)
                .ToListAsync();
            nominal.AddRange(rows);
        }

        var porPac = nominal.GroupBy(n => n.IdPacienteHis).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var kv in pacHisIds)
        {
            if (porPac.TryGetValue(kv.Value, out var list))
                map[kv.Key] = list;
        }

        return map;
    }

    public static async Task<Dictionary<long, List<HisNominalStaging>>> CargarPorPacientesAsync(
        DatabaseContext context,
        List<long> idPacientes,
        DateTime desde,
        DateTime hasta)
    {
        var map = new Dictionary<long, List<HisNominalStaging>>();
        if (idPacientes.Count == 0) return map;

        foreach (var lote in idPacientes.Distinct().Chunk(500))
        {
            var rows = await context.HisNominalStaging.AsNoTracking()
                .Where(n => lote.Contains(n.IdPacienteHis))
                .Where(n => n.FechaAtencion >= desde && n.FechaAtencion <= hasta)
                .ToListAsync();
            foreach (var g in rows.GroupBy(n => n.IdPacienteHis))
                map[g.Key] = g.ToList();
        }

        return map;
    }
}
