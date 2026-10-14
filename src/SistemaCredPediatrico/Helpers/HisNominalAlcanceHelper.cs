using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Helpers;

/// <summary>Filtro de nominal staging por workspace (Profesional) u organización (Enterprise).</summary>
public static class HisNominalAlcanceHelper
{
    public static (int? idRed, int? idMicrored, int? idIpress) ResolverFiltros(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (alcance.EsProfesional)
            return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);

        if (alcance.EsSuperAdmin)
            return (filtroMicrored.HasValue || filtroIpress.HasValue
                ? (null, filtroMicrored, filtroIpress)
                : (null, null, null));

        if (alcance.Rol is "JefeRed" or "Enterprise" or "ConsultaUgel")
            return (alcance.IdRed, filtroMicrored, filtroIpress);

        if (alcance.Rol == "JefeMicrored")
            return (alcance.IdRed, alcance.IdMicrored, filtroIpress);

        return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);
    }

    public static bool TieneAlcanceRestrictivo(HisAlcance alcance, int? idRed, int? idMicrored, int? idIpress) =>
        alcance.UsaWorkspace || idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    public static async Task<IQueryable<HisNominalStaging>> FiltrarNominalAsync(
        DatabaseContext ctx,
        IQueryable<HisNominalStaging> query,
        HisAlcance alcance,
        int? filtroMicrored,
        int? filtroIpress)
    {
        if (alcance.EsSuperAdmin && !alcance.UsaWorkspace)
            return query;

        if (alcance.UsaWorkspace)
        {
            if (!alcance.IdWorkspace.HasValue)
                return query.Where(_ => false);
            return query.Where(n => n.IdWorkspace == alcance.IdWorkspace);
        }

        query = query.Where(n => n.IdWorkspace == null);

        var (idRed, idMicrored, idIpress) = ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        if (!TieneAlcanceOrg(idRed, idMicrored, idIpress))
            return query;

        var estIds = await ObtenerEstablecimientosAlcanceAsync(ctx, idRed, idMicrored, idIpress);
        if (estIds.Count == 0)
            return query.Where(_ => false);

        return query.Where(n => estIds.Contains(n.IdEstablecimiento));
    }

    public static async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(
        DatabaseContext ctx, int? idRed, int? idMicrored, int? idIpress)
    {
        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return new HashSet<int>();

        var ipressQuery = ctx.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue)
            ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue)
            ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue)
            ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0)
            return new HashSet<int>();

        var estIds = await ctx.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis)
            .ToListAsync();

        return estIds.ToHashSet();
    }

    public static string TextoAlcance(HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (alcance.UsaWorkspace)
            return "Mi espacio de trabajo (datos privados)";

        if (alcance.EsSuperAdmin)
            return "Toda la organización (SuperAdmin)";

        if (filtroIpress.HasValue)
            return $"IPRESS filtrada (#{filtroIpress})";

        if (filtroMicrored.HasValue)
            return $"Microred filtrada (#{filtroMicrored})";

        return alcance.Rol switch
        {
            "Enterprise" or "JefeRed" => "Red asignada",
            "JefeMicrored" => "Microred asignada",
            "Enfermero" or "Tecnico" => "Su IPRESS",
            "Informatica" => "Alcance informática / red",
            _ => alcance.Rol
        };
    }

    private static bool TieneAlcanceOrg(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;
}
