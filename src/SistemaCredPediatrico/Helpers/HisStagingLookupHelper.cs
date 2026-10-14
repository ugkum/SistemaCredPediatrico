using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Resuelve pacientes/personal/registrador HIS usando IdImportacion + Id HIS (clave compuesta en staging).
/// Fallback: última importación del mismo Id HIS, luego tabla Pacientes (HisIdPaciente).
/// </summary>
public static class HisStagingLookupHelper
{
    public static async Task<Dictionary<long, HisPacienteStaging>> ResolverPacientesAsync(
        DatabaseContext ctx,
        IEnumerable<(int IdImportacion, long IdPacienteHis)> referencias)
    {
        var refs = referencias.Distinct().ToList();
        if (refs.Count == 0) return new Dictionary<long, HisPacienteStaging>();

        var ids = refs.Select(r => r.IdPacienteHis).Distinct().ToList();
        var refSet = refs.ToHashSet();

        var rows = await ctx.HisPacientesStaging.AsNoTracking()
            .Where(p => ids.Contains(p.IdPacienteHis))
            .ToListAsync();

        var pacRows = await ctx.Pacientes.AsNoTracking()
            .Where(p => p.HisIdPaciente != null && ids.Contains(p.HisIdPaciente.Value))
            .ToListAsync();
        var pacPorHis = pacRows
            .GroupBy(p => p.HisIdPaciente!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        var map = new Dictionary<long, HisPacienteStaging>();
        foreach (var id in ids)
        {
            var staging = rows
                .Where(p => p.IdPacienteHis == id && refSet.Contains((p.IdImportacion, id)))
                .OrderByDescending(p => p.IdImportacion)
                .FirstOrDefault()
                ?? rows.Where(p => p.IdPacienteHis == id)
                    .OrderByDescending(p => p.IdImportacion)
                    .FirstOrDefault();

            if (staging != null && TieneIdentidadPaciente(staging))
            {
                map[id] = staging;
                continue;
            }

            if (pacPorHis.TryGetValue(id, out var pac))
                map[id] = PacienteDesdeSistema(pac, staging?.IdImportacion ?? 0, id);
        }

        return map;
    }

    public static async Task<HashSet<long>> BuscarIdsPacienteAsync(
        DatabaseContext ctx, string? dni, string? apellido)
    {
        var ids = new HashSet<long>();

        if (!string.IsNullOrWhiteSpace(dni))
        {
            var d = dni.Trim();
            foreach (var id in await ctx.HisPacientesStaging.AsNoTracking()
                         .Where(p => p.NumeroDocumento.Contains(d))
                         .Select(p => p.IdPacienteHis).Distinct().Take(500).ToListAsync())
                ids.Add(id);

            foreach (var id in await ctx.Pacientes.AsNoTracking()
                         .Where(p => p.Dni != null && p.Dni.Contains(d) && p.HisIdPaciente != null)
                         .Select(p => p.HisIdPaciente!.Value).Distinct().Take(500).ToListAsync())
                ids.Add(id);
        }

        if (!string.IsNullOrWhiteSpace(apellido))
        {
            var t = apellido.Trim();
            var like = $"%{t}%";

            foreach (var id in await ctx.HisPacientesStaging.AsNoTracking()
                         .Where(p =>
                             EF.Functions.Like(p.ApellidoPaterno, like) ||
                             EF.Functions.Like(p.ApellidoMaterno, like) ||
                             EF.Functions.Like(p.Nombres, like) ||
                             EF.Functions.Like(p.ApellidoPaterno + " " + p.ApellidoMaterno, like) ||
                             EF.Functions.Like(
                                 p.ApellidoPaterno + " " + p.ApellidoMaterno + " " + p.Nombres, like))
                         .Select(p => p.IdPacienteHis).Distinct().Take(500).ToListAsync())
                ids.Add(id);

            foreach (var id in await ctx.Pacientes.AsNoTracking()
                         .Where(p => p.HisIdPaciente != null && (
                             (p.Apellidos != null && EF.Functions.Like(p.Apellidos, like)) ||
                             (p.Nombres != null && EF.Functions.Like(p.Nombres, like)) ||
                             (p.Apellidos != null && p.Nombres != null &&
                              EF.Functions.Like(p.Apellidos + " " + p.Nombres, like))))
                         .Select(p => p.HisIdPaciente!.Value).Distinct().Take(500).ToListAsync())
                ids.Add(id);
        }

        return ids;
    }

    /// <summary>
    /// Todos los IdPacienteHis posibles por documento (maestro staging + Pacientes + histórico por importación).
    /// Usado por FED/convenios para no perder atenciones nominal cuando el DNI tiene más de un Id HIS.
    /// </summary>
    public static async Task<Dictionary<string, HashSet<long>>> ResolverIdsPorDocumentosAsync(
        DatabaseContext ctx, IReadOnlyList<string> documentos)
    {
        var docs = documentos
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var result = new Dictionary<string, HashSet<long>>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in docs)
            result[d] = new HashSet<long>();

        if (docs.Count == 0) return result;

        foreach (var lote in docs.Chunk(400))
        {
            var loteList = lote.ToList();

            var staging = await ctx.HisPacientesStaging.AsNoTracking()
                .Where(p => p.NumeroDocumento != null && loteList.Contains(p.NumeroDocumento))
                .Select(p => new { p.NumeroDocumento, p.IdPacienteHis })
                .ToListAsync();
            foreach (var p in staging)
                VincularDocumentoPaciente(result, loteList, p.NumeroDocumento!, p.IdPacienteHis);

            var pacs = await ctx.Pacientes.AsNoTracking()
                .Where(p => p.Dni != null && loteList.Contains(p.Dni) && p.HisIdPaciente != null)
                .Select(p => new { p.Dni, Id = p.HisIdPaciente!.Value })
                .ToListAsync();
            foreach (var p in pacs)
                VincularDocumentoPaciente(result, loteList, p.Dni!, p.Id);
        }

        foreach (var lote in docs.Chunk(80))
        {
            foreach (var doc in lote)
            {
                foreach (var id in await BuscarIdsPacienteAsync(ctx, doc, null))
                    result[doc].Add(id);
            }
        }

        return result;
    }

    private static void VincularDocumentoPaciente(
        Dictionary<string, HashSet<long>> result,
        List<string> loteList,
        string numeroDocumento,
        long idPacienteHis)
    {
        var doc = numeroDocumento.Trim();
        foreach (var key in loteList.Where(k => string.Equals(k, doc, StringComparison.OrdinalIgnoreCase)))
            result[key].Add(idPacienteHis);
    }

    public static async Task<Dictionary<long, HisPersonalStaging>> ResolverPersonalAsync(
        DatabaseContext ctx,
        IEnumerable<(int IdImportacion, long IdPersonalHis)> referencias)
    {
        var refs = referencias.Distinct().ToList();
        if (refs.Count == 0) return new Dictionary<long, HisPersonalStaging>();

        var ids = refs.Select(r => r.IdPersonalHis).Distinct().ToList();
        var refSet = refs.ToHashSet();

        var rows = await ctx.HisPersonalStaging.AsNoTracking()
            .Where(p => ids.Contains(p.IdPersonalHis))
            .ToListAsync();

        var map = new Dictionary<long, HisPersonalStaging>();
        foreach (var id in ids)
        {
            var match = rows
                .Where(p => p.IdPersonalHis == id && refSet.Contains((p.IdImportacion, id)))
                .OrderByDescending(p => p.IdImportacion)
                .FirstOrDefault()
                ?? rows.Where(p => p.IdPersonalHis == id)
                    .OrderByDescending(p => p.IdImportacion)
                    .FirstOrDefault();
            if (match != null) map[id] = match;
        }
        return map;
    }

    public static async Task<Dictionary<long, HisRegistradorStaging>> ResolverRegistradoresAsync(
        DatabaseContext ctx,
        IEnumerable<(int IdImportacion, long IdRegistradorHis)> referencias)
    {
        var refs = referencias.Distinct().ToList();
        if (refs.Count == 0) return new Dictionary<long, HisRegistradorStaging>();

        var ids = refs.Select(r => r.IdRegistradorHis).Distinct().ToList();
        var refSet = refs.ToHashSet();

        var rows = await ctx.HisRegistradoresStaging.AsNoTracking()
            .Where(r => ids.Contains(r.IdRegistradorHis))
            .ToListAsync();

        var map = new Dictionary<long, HisRegistradorStaging>();
        foreach (var id in ids)
        {
            var match = rows
                .Where(r => r.IdRegistradorHis == id && refSet.Contains((r.IdImportacion, id)))
                .OrderByDescending(r => r.IdImportacion)
                .FirstOrDefault()
                ?? rows.Where(r => r.IdRegistradorHis == id)
                    .OrderByDescending(r => r.IdImportacion)
                    .FirstOrDefault();
            if (match != null) map[id] = match;
        }
        return map;
    }

    private static bool TieneIdentidadPaciente(HisPacienteStaging p) =>
        !string.IsNullOrWhiteSpace(p.NumeroDocumento) ||
        !string.IsNullOrWhiteSpace(p.ApellidoPaterno) ||
        !string.IsNullOrWhiteSpace(p.Nombres);

    private static HisPacienteStaging PacienteDesdeSistema(Paciente pac, int idImportacion, long idHis)
    {
        var apellidos = (pac.Apellidos ?? "").Trim();
        var partes = apellidos.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return new HisPacienteStaging
        {
            IdImportacion = idImportacion,
            IdPacienteHis = idHis,
            IdTipoDocumento = pac.IdTipoDocumento,
            NumeroDocumento = pac.Dni ?? "",
            ApellidoPaterno = partes.Length > 0 ? partes[0] : apellidos,
            ApellidoMaterno = partes.Length > 1 ? partes[1] : "",
            Nombres = pac.Nombres ?? "",
            FechaNacimiento = pac.FechaNacimiento,
            Genero = string.Equals(pac.Sexo, "F", StringComparison.OrdinalIgnoreCase) ? "F" : "M",
            HistoriaClinica = pac.HistoriClinica
        };
    }
}
