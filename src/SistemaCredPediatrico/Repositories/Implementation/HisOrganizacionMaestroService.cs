using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisOrganizacionMaestroService : IHisOrganizacionMaestroService
{
    private readonly DatabaseContext _context;

    public HisOrganizacionMaestroService(DatabaseContext context) => _context = context;

    public async Task<List<string>> ListarDisasAsync() =>
        await _context.HisEstablecimientos
            .Where(e => e.Disa != null && e.Disa != "")
            .Select(e => e.Disa!)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

    public async Task<List<string>> ListarRedesHisAsync(string? disa)
    {
        var q = _context.HisEstablecimientos.Where(e => e.Red != null && e.Red != "");
        if (!string.IsNullOrEmpty(disa))
            q = q.Where(e => e.Disa == disa);
        return await q.Select(e => e.Red!).Distinct().OrderBy(r => r).ToListAsync();
    }

    public async Task<List<string>> ListarMicroredesHisAsync(string? disa, string? red)
    {
        var q = _context.HisEstablecimientos.Where(e => e.MicroRed != null && e.MicroRed != "");
        if (!string.IsNullOrEmpty(disa)) q = q.Where(e => e.Disa == disa);
        if (!string.IsNullOrEmpty(red)) q = q.Where(e => e.Red == red);
        return await q.Select(e => e.MicroRed!).Distinct().OrderBy(m => m).ToListAsync();
    }

    public async Task<List<(int IdEstablecimientoHis, string Nombre, string? Renipress)>> ListarEstablecimientosHisAsync(
        string? disa, string? red, string? microRed)
    {
        var q = _context.HisEstablecimientos.AsQueryable();
        if (!string.IsNullOrEmpty(disa)) q = q.Where(e => e.Disa == disa);
        if (!string.IsNullOrEmpty(red)) q = q.Where(e => e.Red == red);
        if (!string.IsNullOrEmpty(microRed)) q = q.Where(e => e.MicroRed == microRed);
        return await q
            .OrderBy(e => e.Nombre)
            .Select(e => new ValueTuple<int, string, string?>(e.IdEstablecimientoHis, e.Nombre ?? $"HIS {e.IdEstablecimientoHis}", e.CodigoRenipress))
            .ToListAsync();
    }

    public async Task<(int Redes, int Microredes, int Ipress)> SincronizarEstructuraDesdeMaestroAsync(int batchSize = 500)
    {
        var establecimientos = await _context.HisEstablecimientos
            .Where(e => e.Red != null && e.Red != "" && e.Red != "NO PERTENECE A NINGUNA RED")
            .ToListAsync();

        var redesPorNombre = await _context.Redes.ToDictionaryAsync(r => r.Nombre);
        var microPorClave = await _context.Microredes.ToDictionaryAsync(m => (m.IdRed, m.Nombre));

        var ipressPorHis = await _context.IpressList
            .Where(i => i.HisIdEstablecimiento != null)
            .ToDictionaryAsync(i => i.HisIdEstablecimiento!.Value);

        var ipressPorRenipress = new Dictionary<string, Ipress>();
        foreach (var ip in await _context.IpressList
                     .Where(i => i.CodigoRenipress != null && i.CodigoRenipress != "")
                     .ToListAsync())
        {
            ipressPorRenipress.TryAdd(ip.CodigoRenipress!, ip);
        }

        int redes = 0, micros = 0, ipress = 0;

        var redKeys = establecimientos
            .Select(e => new
            {
                Nombre = e.Red!,
                e.Disa,
                e.Departamento,
                e.Provincia,
                e.Distrito
            })
            .DistinctBy(x => x.Nombre)
            .ToList();

        foreach (var key in redKeys)
        {
            if (redesPorNombre.ContainsKey(key.Nombre)) continue;

            var red = new Red
            {
                Nombre = key.Nombre,
                Diresa = key.Disa ?? AppBranding.Empresa,
                Region = key.Departamento ?? "",
                Provincia = key.Provincia ?? "",
                Distrito = key.Distrito ?? "",
                Pais = "Perú"
            };
            _context.Redes.Add(red);
            redesPorNombre[key.Nombre] = red;
            redes++;
        }

        if (redes > 0)
            await _context.SaveChangesAsync();

        var microKeys = establecimientos
            .Where(e => !string.IsNullOrEmpty(e.MicroRed) && e.MicroRed != "NO PERTENECE A NINGUNA MICRORED")
            .Select(e => new { Red = e.Red!, Micro = e.MicroRed! })
            .Distinct()
            .ToList();

        foreach (var key in microKeys)
        {
            if (!redesPorNombre.TryGetValue(key.Red, out var red)) continue;

            var microClave = (red.IdRed, key.Micro);
            if (microPorClave.ContainsKey(microClave)) continue;

            var micro = new Microred { IdRed = red.IdRed, Nombre = key.Micro };
            _context.Microredes.Add(micro);
            microPorClave[microClave] = micro;
            micros++;
        }

        if (micros > 0)
            await _context.SaveChangesAsync();

        var pendientes = 0;
        foreach (var est in establecimientos)
        {
            if (string.IsNullOrEmpty(est.MicroRed) || est.MicroRed == "NO PERTENECE A NINGUNA MICRORED")
                continue;
            if (string.IsNullOrEmpty(est.Red)) continue;
            if (!redesPorNombre.TryGetValue(est.Red, out var red)) continue;
            if (!microPorClave.TryGetValue((red.IdRed, est.MicroRed), out var micro)) continue;

            Ipress? ip = null;
            if (ipressPorHis.TryGetValue(est.IdEstablecimientoHis, out var porHis))
                ip = porHis;
            else if (est.CodigoRenipress != null && ipressPorRenipress.TryGetValue(est.CodigoRenipress, out var porRenipress))
                ip = porRenipress;

            if (ip == null)
            {
                ip = new Ipress
                {
                    IdMicrored = micro.IdMicrored,
                    Nombre = est.Nombre ?? $"IPRESS {est.IdEstablecimientoHis}",
                    CodigoRenipress = est.CodigoRenipress,
                    HisIdEstablecimiento = est.IdEstablecimientoHis
                };
                _context.IpressList.Add(ip);
                ipressPorHis[est.IdEstablecimientoHis] = ip;
                if (est.CodigoRenipress != null)
                    ipressPorRenipress[est.CodigoRenipress] = ip;
                ipress++;
            }
            else
            {
                ip.Nombre = est.Nombre ?? ip.Nombre;
                ip.CodigoRenipress ??= est.CodigoRenipress;
                ip.HisIdEstablecimiento ??= est.IdEstablecimientoHis;
                ip.IdMicrored = micro.IdMicrored;
            }

            pendientes++;
            if (pendientes >= batchSize)
            {
                await _context.SaveChangesAsync();
                pendientes = 0;
            }
        }

        await _context.SaveChangesAsync();

        foreach (var est in establecimientos)
        {
            if (ipressPorHis.TryGetValue(est.IdEstablecimientoHis, out var linked))
                est.IdIpress = linked.IdIpress;
        }

        await _context.SaveChangesAsync();
        return (redes, micros, ipress);
    }

    public async Task<(int? IdRed, int? IdMicrored, int? IdIpress)> AsegurarYResolverAsync(
        string? disa, string? red, string? microRed, int? idEstablecimientoHis)
    {
        int? idRed = null, idMicro = null, idIpress = null;

        if (!string.IsNullOrWhiteSpace(red))
        {
            var qRed = _context.HisEstablecimientos.Where(e => e.Red == red);
            if (!string.IsNullOrEmpty(disa)) qRed = qRed.Where(e => e.Disa == disa);
            var muestra = await qRed.FirstOrDefaultAsync();
            if (muestra == null) return (null, null, null);

            var entRed = await _context.Redes.FirstOrDefaultAsync(r => r.Nombre == red);
            if (entRed == null)
            {
                entRed = new Red
                {
                    Nombre = red,
                    Diresa = muestra.Disa ?? disa ?? AppBranding.Empresa,
                    Region = muestra.Departamento ?? "",
                    Provincia = muestra.Provincia ?? "",
                    Distrito = muestra.Distrito ?? "",
                    Pais = "Perú"
                };
                _context.Redes.Add(entRed);
                await _context.SaveChangesAsync();
            }
            idRed = entRed.IdRed;

            if (!string.IsNullOrWhiteSpace(microRed)
                && microRed != "NO PERTENECE A NINGUNA MICRORED")
            {
                var entMicro = await _context.Microredes
                    .FirstOrDefaultAsync(m => m.IdRed == entRed.IdRed && m.Nombre == microRed);
                if (entMicro == null)
                {
                    entMicro = new Microred { IdRed = entRed.IdRed, Nombre = microRed };
                    _context.Microredes.Add(entMicro);
                    await _context.SaveChangesAsync();
                }
                idMicro = entMicro.IdMicrored;
            }
        }

        if (idEstablecimientoHis.HasValue)
        {
            var est = await _context.HisEstablecimientos
                .FirstOrDefaultAsync(e => e.IdEstablecimientoHis == idEstablecimientoHis.Value);
            if (est != null)
            {
                if (!idRed.HasValue && !string.IsNullOrEmpty(est.Red))
                {
                    var res = await AsegurarYResolverAsync(est.Disa, est.Red, est.MicroRed, null);
                    idRed = res.IdRed;
                    idMicro = res.IdMicrored;
                }

                if (idMicro.HasValue)
                {
                    var ip = await _context.IpressList.FirstOrDefaultAsync(i =>
                        i.HisIdEstablecimiento == est.IdEstablecimientoHis
                        || (est.CodigoRenipress != null && i.CodigoRenipress == est.CodigoRenipress));
                    if (ip == null)
                    {
                        ip = new Ipress
                        {
                            IdMicrored = idMicro.Value,
                            Nombre = est.Nombre ?? $"IPRESS {est.IdEstablecimientoHis}",
                            CodigoRenipress = est.CodigoRenipress,
                            HisIdEstablecimiento = est.IdEstablecimientoHis
                        };
                        _context.IpressList.Add(ip);
                        await _context.SaveChangesAsync();
                    }
                    else
                    {
                        ip.HisIdEstablecimiento ??= est.IdEstablecimientoHis;
                        ip.CodigoRenipress ??= est.CodigoRenipress;
                        await _context.SaveChangesAsync();
                    }
                    idIpress = ip.IdIpress;
                }
            }
        }

        return (idRed, idMicro, idIpress);
    }
}
