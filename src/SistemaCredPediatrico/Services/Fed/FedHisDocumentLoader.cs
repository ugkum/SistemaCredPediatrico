using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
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

        var docList = docs
            .Select(d => d.Trim())
            .Where(d => d.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var idsPorDoc = await HisStagingLookupHelper.ResolverIdsPorDocumentosAsync(context, docList);
        var allIds = idsPorDoc.Values.SelectMany(s => s).Distinct().ToList();
        if (allIds.Count == 0) return map;

        var porPac = new Dictionary<long, List<HisNominalStaging>>();
        foreach (var lote in allIds.Chunk(500))
        {
            var rows = await context.HisNominalStaging.AsNoTracking()
                .Where(n => lote.Contains(n.IdPacienteHis))
                .Where(n => n.FechaAtencion >= desde && n.FechaAtencion <= hasta)
                .ToListAsync();

            foreach (var g in rows.GroupBy(n => n.IdPacienteHis))
            {
                if (porPac.TryGetValue(g.Key, out var existing))
                    existing.AddRange(g);
                else
                    porPac[g.Key] = g.ToList();
            }
        }

        foreach (var kv in idsPorDoc)
        {
            if (kv.Value.Count == 0) continue;

            var merged = new List<HisNominalStaging>();
            foreach (var idPac in kv.Value)
            {
                if (porPac.TryGetValue(idPac, out var list))
                    merged.AddRange(list);
            }

            if (merged.Count == 0) continue;

            map[kv.Key] = merged
                .GroupBy(n => n.Id)
                .Select(g => g.First())
                .OrderBy(n => n.FechaAtencion)
                .ThenBy(n => n.IdCita)
                .ThenBy(n => n.IdCorrelativo)
                .ToList();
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
