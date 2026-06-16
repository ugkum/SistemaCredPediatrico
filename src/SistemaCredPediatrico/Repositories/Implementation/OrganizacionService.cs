using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class OrganizacionService : IOrganizacionService
{
    private readonly DatabaseContext _context;

    public OrganizacionService(DatabaseContext context)
    {
        _context = context;
    }

    // ── Redes ─────────────────────────────────────────
    public async Task<List<Red>> ListarRedesAsync() =>
        await _context.Redes
            .Include(r => r.Microredes)
                .ThenInclude(m => m.IpressList)
            .Where(r => r.Activo)
            .OrderBy(r => r.Region)
            .ThenBy(r => r.Nombre)
            .ToListAsync();

    public async Task<Red?> ObtenerRedAsync(int id) =>
        await _context.Redes
            .Include(r => r.Microredes)
            .ThenInclude(m => m.IpressList)
            .FirstOrDefaultAsync(r => r.IdRed == id);

    public async Task<bool> CrearRedAsync(Red red)
    {
        try
        {
            _context.Redes.Add(red);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ActualizarRedAsync(Red red)
    {
        try
        {
            var existente = await _context.Redes.FindAsync(red.IdRed);
            if (existente == null) return false;

            existente.Nombre = red.Nombre;
            existente.Pais = red.Pais;
            existente.Region = red.Region;
            existente.Provincia = red.Provincia;
            existente.Distrito = red.Distrito;
            existente.Diresa = red.Diresa;
            existente.Activo = red.Activo;

            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarRedAsync(int id)
    {
        try
        {
            var red = await _context.Redes
                .Include(r => r.Microredes)
                .ThenInclude(m => m.IpressList)
                .FirstOrDefaultAsync(r => r.IdRed == id);
            if (red == null) return false;

            red.Activo = false;
            foreach (var micro in red.Microredes)
            {
                micro.Activo = false;
                foreach (var ipress in micro.IpressList)
                    ipress.Activo = false;
            }

            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    // ── Microredes ────────────────────────────────────
    public async Task<List<Microred>> ListarMicroredesAsync(int idRed) =>
        await _context.Microredes
            .Include(m => m.IpressList)
            .Where(m => m.IdRed == idRed && m.Activo)
            .OrderBy(m => m.Nombre)
            .ToListAsync();

    public async Task<Microred?> ObtenerMicroredAsync(int id) =>
        await _context.Microredes
            .Include(m => m.Red)
            .Include(m => m.IpressList)
            .FirstOrDefaultAsync(m => m.IdMicrored == id);

    public async Task<bool> CrearMicroredAsync(Microred microred)
    {
        try
        {
            _context.Microredes.Add(microred);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ActualizarMicroredAsync(Microred microred)
    {
        try
        {
            var existente = await _context.Microredes.FindAsync(microred.IdMicrored);
            if (existente == null) return false;

            existente.Nombre = microred.Nombre;
            existente.IdRed = microred.IdRed;
            existente.Activo = microred.Activo;

            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarMicroredAsync(int id)
    {
        try
        {
            var micro = await _context.Microredes
                .Include(m => m.IpressList)
                .FirstOrDefaultAsync(m => m.IdMicrored == id);
            if (micro == null) return false;

            micro.Activo = false;
            foreach (var ipress in micro.IpressList)
                ipress.Activo = false;

            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    // ── IPRESS ────────────────────────────────────────
    public async Task<List<Ipress>> ListarIpressAsync(int idMicrored) =>
        await _context.IpressList
            .Where(i => i.IdMicrored == idMicrored && i.Activo)
            .OrderBy(i => i.Nombre)
            .ToListAsync();

    public async Task<Ipress?> ObtenerIpressAsync(int id) =>
        await _context.IpressList
            .Include(i => i.Microred)
            .ThenInclude(m => m!.Red)
            .FirstOrDefaultAsync(i => i.IdIpress == id);

    public async Task<bool> CrearIpressAsync(Ipress ipress)
    {
        try
        {
            _context.IpressList.Add(ipress);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ActualizarIpressAsync(Ipress ipress)
    {
        try
        {
            var existente = await _context.IpressList.FindAsync(ipress.IdIpress);
            if (existente == null) return false;

            existente.Nombre = ipress.Nombre;
            existente.CodigoRenipress = ipress.CodigoRenipress;
            existente.Direccion = ipress.Direccion;
            existente.IdMicrored = ipress.IdMicrored;
            existente.Activo = ipress.Activo;

            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarIpressAsync(int id)
    {
        try
        {
            var ipress = await _context.IpressList.FindAsync(id);
            if (ipress == null) return false;

            ipress.Activo = false;
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<PaginaRedesVm> ListarRedesPaginadoAsync(int? idRedAlcance, int pagina, int tamano, string? busqueda)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 5, 50);

        var query = _context.Redes.AsNoTracking().Where(r => r.Activo);
        if (idRedAlcance.HasValue)
            query = query.Where(r => r.IdRed == idRedAlcance);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            busqueda = busqueda.Trim();
            query = query.Where(r =>
                r.Nombre.Contains(busqueda) ||
                r.Region.Contains(busqueda) ||
                r.Provincia.Contains(busqueda) ||
                r.Distrito.Contains(busqueda) ||
                r.Diresa.Contains(busqueda));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(r => r.Region)
            .ThenBy(r => r.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(r => new RedFilaVm
            {
                IdRed = r.IdRed,
                Nombre = r.Nombre,
                Region = r.Region,
                Provincia = r.Provincia,
                Distrito = r.Distrito,
                Diresa = r.Diresa,
                Microredes = _context.Microredes.Count(m => m.IdRed == r.IdRed && m.Activo)
            })
            .ToListAsync();

        return new PaginaRedesVm { Pagina = pagina, Tamano = tamano, Total = total, Items = items };
    }

    public async Task<PaginaMicroredesVm> ListarMicroredesPaginadoAsync(
        int? idRedAlcance, int? idRed, int pagina, int tamano, string? busqueda)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 5, 50);

        var query = from m in _context.Microredes.AsNoTracking()
                    join r in _context.Redes on m.IdRed equals r.IdRed
                    where m.Activo && r.Activo
                    select new { m, r };

        if (idRedAlcance.HasValue)
            query = query.Where(x => x.m.IdRed == idRedAlcance);
        if (idRed.HasValue)
            query = query.Where(x => x.m.IdRed == idRed);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            busqueda = busqueda.Trim();
            query = query.Where(x =>
                x.m.Nombre.Contains(busqueda) ||
                x.r.Nombre.Contains(busqueda));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.r.Nombre)
            .ThenBy(x => x.m.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(x => new MicroredFilaVm
            {
                IdMicrored = x.m.IdMicrored,
                IdRed = x.m.IdRed,
                NombreRed = x.r.Nombre,
                Nombre = x.m.Nombre,
                Ipress = _context.IpressList.Count(i => i.IdMicrored == x.m.IdMicrored && i.Activo)
            })
            .ToListAsync();

        return new PaginaMicroredesVm { Pagina = pagina, Tamano = tamano, Total = total, Items = items };
    }

    public async Task<PaginaIpressVm> ListarIpressPaginadoAsync(
        int? idRedAlcance, int? idMicrored, int pagina, int tamano, string? busqueda)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 5, 50);

        var query = from i in _context.IpressList.AsNoTracking()
                    join m in _context.Microredes on i.IdMicrored equals m.IdMicrored
                    join r in _context.Redes on m.IdRed equals r.IdRed
                    where i.Activo && m.Activo && r.Activo
                    select new { i, m, r };

        if (idRedAlcance.HasValue)
            query = query.Where(x => x.r.IdRed == idRedAlcance);
        if (idMicrored.HasValue)
            query = query.Where(x => x.i.IdMicrored == idMicrored);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            busqueda = busqueda.Trim();
            query = query.Where(x =>
                x.i.Nombre.Contains(busqueda) ||
                (x.i.CodigoRenipress != null && x.i.CodigoRenipress.Contains(busqueda)) ||
                x.m.Nombre.Contains(busqueda));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.m.Nombre)
            .ThenBy(x => x.i.Nombre)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(x => new IpressFilaVm
            {
                IdIpress = x.i.IdIpress,
                IdMicrored = x.i.IdMicrored,
                NombreMicrored = x.m.Nombre,
                Nombre = x.i.Nombre,
                CodigoRenipress = x.i.CodigoRenipress,
                Direccion = x.i.Direccion
            })
            .ToListAsync();

        return new PaginaIpressVm { Pagina = pagina, Tamano = tamano, Total = total, Items = items };
    }

    public async Task<List<Red>> ListarRedesOpcionesAsync(int? idRedAlcance)
    {
        var q = _context.Redes.AsNoTracking().Where(r => r.Activo);
        if (idRedAlcance.HasValue)
            q = q.Where(r => r.IdRed == idRedAlcance);
        return await q.OrderBy(r => r.Nombre).ToListAsync();
    }

    public async Task<List<Microred>> ListarMicroredesOpcionesAsync(int? idRedAlcance, int? idRed)
    {
        var q = _context.Microredes.AsNoTracking().Where(m => m.Activo);
        if (idRedAlcance.HasValue)
            q = q.Where(m => m.IdRed == idRedAlcance);
        else if (idRed.HasValue)
            q = q.Where(m => m.IdRed == idRed);
        return await q.OrderBy(m => m.Nombre).ToListAsync();
    }
}
