using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

internal static class FedOrgHelper
{
    public static (int? IdRed, int? IdMicrored, int? IdIpress) ResolverFiltros(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return (alcance.IdRed, filtroMicrored ?? alcance.IdMicrored, filtroIpress);
        if (filtroMicrored.HasValue) return (alcance.IdRed, filtroMicrored, null);
        return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);
    }

    public static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    public static string NormalizarRenipress(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return "";
        return codigo.Trim().TrimStart('0');
    }

    public static async Task<Dictionary<string, (string Microred, string Ipress, int IdMicrored, int IdIpress)>> CargarMapaRenipressAsync(
        DatabaseContext context)
    {
        var rows = await context.IpressList.AsNoTracking()
            .Include(i => i.Microred)
            .Where(i => i.Activo && i.CodigoRenipress != null && i.CodigoRenipress != "")
            .Select(i => new
            {
                Codigo = i.CodigoRenipress!,
                i.Nombre,
                i.IdIpress,
                i.IdMicrored,
                Microred = i.Microred != null ? i.Microred.Nombre : ""
            })
            .ToListAsync();

        var map = new Dictionary<string, (string, string, int, int)>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            var key = NormalizarRenipress(r.Codigo);
            if (string.IsNullOrEmpty(key)) continue;
            map.TryAdd(key, (r.Microred, r.Nombre, r.IdMicrored, r.IdIpress));
        }
        return map;
    }

    public static async Task<HashSet<string>> ObtenerCodigosRenipressAlcanceAsync(
        DatabaseContext context, int? idRed, int? idMicrored, int? idIpress)
    {
        if (!TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var q = context.IpressList.AsNoTracking().Where(i => i.Activo && i.CodigoRenipress != null && i.CodigoRenipress != "");
        if (idIpress.HasValue) q = q.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) q = q.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) q = q.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var codigos = await q.Select(i => i.CodigoRenipress!).ToListAsync();
        return codigos
            .Select(NormalizarRenipress)
            .Where(c => !string.IsNullOrEmpty(c))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public static bool PasaFiltroOrg(
        FedPadronNino n,
        HashSet<string> codigosPermitidos,
        bool filtrar)
    {
        if (!filtrar) return true;
        if (codigosPermitidos.Count == 0) return false;
        var cod = NormalizarRenipress(n.CodigoEess);
        return !string.IsNullOrEmpty(cod) && codigosPermitidos.Contains(cod);
    }

    public static (string? Microred, string? Ipress) ResolverOrgPadron(
        FedPadronNino n,
        Dictionary<string, (string Microred, string Ipress, int IdMicrored, int IdIpress)> mapa)
    {
        var cod = NormalizarRenipress(n.CodigoEess);
        if (!string.IsNullOrEmpty(cod) && mapa.TryGetValue(cod, out var org))
            return (org.Microred, org.Ipress);
        return (null, n.NombreEess);
    }
}
