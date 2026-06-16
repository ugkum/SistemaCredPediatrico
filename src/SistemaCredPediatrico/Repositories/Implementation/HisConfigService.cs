using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisConfigService : IHisConfigService
{
    private readonly DatabaseContext _context;

    public HisConfigService(DatabaseContext context) => _context = context;

    public async Task<List<Ipress>> ListarIpressAlcanceAsync(HisAlcance alcance)
    {
        var q = _context.IpressList
            .Include(i => i.Microred)
            .ThenInclude(m => m!.Red)
            .Where(i => i.Activo);

        if (alcance.IdIpress.HasValue)
            q = q.Where(i => i.IdIpress == alcance.IdIpress);
        else if (alcance.IdMicrored.HasValue)
            q = q.Where(i => i.IdMicrored == alcance.IdMicrored);
        else if (alcance.IdRed.HasValue)
            q = q.Where(i => i.Microred != null && i.Microred.IdRed == alcance.IdRed);

        return await q.OrderBy(i => i.Microred!.Nombre).ThenBy(i => i.Nombre).ToListAsync();
    }

    public async Task SincronizarEstablecimientosAsync()
    {
        var desdeNominal = await _context.HisNominalStaging
            .GroupBy(n => new { n.IdEstablecimiento, n.Renipress })
            .Select(g => new { g.Key.IdEstablecimiento, g.Key.Renipress, Count = g.Count() })
            .ToListAsync();

        foreach (var item in desdeNominal)
        {
            if (item.IdEstablecimiento == 0) continue;
            var est = await _context.HisEstablecimientos.FindAsync(item.IdEstablecimiento);
            if (est == null)
            {
                est = new HisEstablecimiento { IdEstablecimientoHis = item.IdEstablecimiento };
                _context.HisEstablecimientos.Add(est);
            }
            if (!string.IsNullOrEmpty(item.Renipress))
                est.CodigoRenipress = NormalizarRenipress(item.Renipress) ?? item.Renipress;
        }
        await _context.SaveChangesAsync();
    }

    public async Task<List<HisMapeoItemViewModel>> ListarMapeoAsync(HisAlcance alcance)
    {
        await SincronizarEstablecimientosAsync();

        var idsNominal = await _context.HisNominalStaging
            .Select(n => n.IdEstablecimiento)
            .Distinct()
            .ToListAsync();

        var atenciones = await _context.HisNominalStaging
            .GroupBy(n => n.IdEstablecimiento)
            .Select(g => new { IdEst = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.IdEst, x => x.Count);

        var ipressAlcance = await ListarIpressAlcanceAsync(alcance);
        var idsIpressAlcance = ipressAlcance.Select(i => i.IdIpress).ToHashSet();

        var establecimientos = await _context.HisEstablecimientos
            .Include(e => e.Ipress)
            .ThenInclude(i => i!.Microred)
            .OrderBy(e => e.Red)
            .ThenBy(e => e.MicroRed)
            .ThenBy(e => e.Nombre)
            .ToListAsync();

        Red? redUsuario = null;
        if (alcance.IdRed.HasValue)
            redUsuario = await _context.Redes.FindAsync(alcance.IdRed.Value);

        var filtrados = establecimientos.Where(e =>
        {
            if (!alcance.EsSuperAdmin && redUsuario != null && !PerteneceARed(e, redUsuario)) return false;

            if (idsNominal.Count > 0 && !idsNominal.Contains(e.IdEstablecimientoHis)) return false;

            if (!alcance.EsSuperAdmin && alcance.IdMicrored.HasValue)
            {
                if (e.IdIpress.HasValue && e.Ipress?.IdMicrored != alcance.IdMicrored) return false;
                if (!e.IdIpress.HasValue && !PerteneceAMicrored(e, ipressAlcance)) return false;
            }
            return true;
        }).ToList();

        return filtrados.Select(e => new HisMapeoItemViewModel
        {
            IdEstablecimientoHis = e.IdEstablecimientoHis,
            CodigoRenipress = e.CodigoRenipress,
            Nombre = e.Nombre ?? $"Establecimiento HIS {e.IdEstablecimientoHis}",
            Disa = e.Disa,
            Red = e.Red,
            MicroRed = e.MicroRed,
            Departamento = e.Departamento,
            Provincia = e.Provincia,
            IdIpress = e.IdIpress,
            NombreIpress = e.Ipress?.Nombre,
            MapeadoAutomatico = e.IdIpress.HasValue && e.Ipress?.HisIdEstablecimiento == e.IdEstablecimientoHis,
            AtencionesNominal = atenciones.GetValueOrDefault(e.IdEstablecimientoHis),
            IpressEnAlcance = !e.IdIpress.HasValue || idsIpressAlcance.Contains(e.IdIpress.Value)
        }).ToList();
    }

    public async Task GuardarMapeoAsync(int idEstablecimientoHis, int? idIpress, HisAlcance alcance)
    {
        if (idIpress.HasValue)
        {
            var ipressAlcance = await ListarIpressAlcanceAsync(alcance);
            if (!ipressAlcance.Any(i => i.IdIpress == idIpress))
                throw new InvalidOperationException("La IPRESS seleccionada no pertenece a su alcance.");
        }

        var est = await _context.HisEstablecimientos.FindAsync(idEstablecimientoHis)
            ?? throw new InvalidOperationException("Establecimiento HIS no encontrado.");

        if (idIpress.HasValue)
        {
            var yaUsado = await _context.HisEstablecimientos
                .AnyAsync(e => e.IdIpress == idIpress && e.IdEstablecimientoHis != idEstablecimientoHis);
            if (yaUsado)
                throw new InvalidOperationException("Esa IPRESS ya está mapeada a otro establecimiento HIS.");
        }

        est.IdIpress = idIpress;

        if (idIpress.HasValue)
        {
            var ipress = await _context.IpressList.FindAsync(idIpress.Value);
            if (ipress != null)
            {
                ipress.HisIdEstablecimiento = idEstablecimientoHis;
                if (!string.IsNullOrEmpty(est.CodigoRenipress))
                    ipress.CodigoRenipress = est.CodigoRenipress;
            }
        }
        await _context.SaveChangesAsync();
    }

    public async Task<int> AutoMapearPorRenipressAsync(HisAlcance alcance)
    {
        var ipressAlcance = await ListarIpressAlcanceAsync(alcance);
        var porRenipress = ipressAlcance
            .Where(i => !string.IsNullOrWhiteSpace(i.CodigoRenipress))
            .GroupBy(i => i.CodigoRenipress!.Trim())
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var items = await ListarMapeoAsync(alcance);
        var mapeados = 0;

        foreach (var item in items.Where(i => !i.IdIpress.HasValue && !string.IsNullOrEmpty(i.CodigoRenipress)))
        {
            var ren = item.CodigoRenipress!.Trim();
            if (!porRenipress.TryGetValue(ren, out var ipress))
            {
                var norm = NormalizarRenipress(ren);
                if (norm == null || !porRenipress.TryGetValue(norm, out ipress)) continue;
            }

            var est = await _context.HisEstablecimientos.FindAsync(item.IdEstablecimientoHis);
            if (est == null) continue;

            var ocupado = await _context.HisEstablecimientos
                .AnyAsync(e => e.IdIpress == ipress.IdIpress && e.IdEstablecimientoHis != est.IdEstablecimientoHis);
            if (ocupado) continue;

            est.IdIpress = ipress.IdIpress;
            ipress.HisIdEstablecimiento = est.IdEstablecimientoHis;
            if (string.IsNullOrEmpty(ipress.CodigoRenipress))
                ipress.CodigoRenipress = ren;
            mapeados++;
        }

        await _context.SaveChangesAsync();
        return mapeados;
    }

    public async Task<(int Mapeados, int Pendientes, int EnNominal)> ResumenMapeoAsync(HisAlcance alcance)
    {
        var items = await ListarMapeoAsync(alcance);
        return (items.Count(i => i.IdIpress.HasValue), items.Count(i => !i.IdIpress.HasValue), items.Count);
    }

    private static bool PerteneceARed(HisEstablecimiento est, Red red)
    {
        if (string.IsNullOrWhiteSpace(est.Red)) return true;
        return est.Red.Contains(red.Nombre, StringComparison.OrdinalIgnoreCase)
               || red.Nombre.Contains(est.Red, StringComparison.OrdinalIgnoreCase)
               || (!string.IsNullOrWhiteSpace(est.Disa) &&
                   est.Disa.Contains(red.Diresa, StringComparison.OrdinalIgnoreCase));
    }

    private static bool PerteneceAMicrored(HisEstablecimiento est, List<Ipress> ipressAlcance)
    {
        if (string.IsNullOrWhiteSpace(est.MicroRed)) return true;
        return ipressAlcance.Any(i =>
            i.Microred != null &&
            (est.MicroRed.Contains(i.Microred.Nombre, StringComparison.OrdinalIgnoreCase)
             || i.Microred.Nombre.Contains(est.MicroRed, StringComparison.OrdinalIgnoreCase)));
    }

    private static string? NormalizarRenipress(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return null;
        var limpio = codigo.Trim().TrimStart('0');
        return string.IsNullOrEmpty(limpio) ? codigo.Trim() : limpio;
    }
}
