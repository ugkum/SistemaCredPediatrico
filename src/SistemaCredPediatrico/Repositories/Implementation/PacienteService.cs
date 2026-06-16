using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

public class PacienteService : IPacienteService
{
    private readonly DatabaseContext _context;

    public PacienteService(DatabaseContext context)
    {
        _context = context;
    }

    public async Task<PaginacionResultado<Paciente>> ListarPaginadoAsync(
        int pagina,
        int tamano,
        string? buscar = null,
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null,
        string? grupoEdad = null,
        int? filtroAnio = null,
        int? filtroMes = null,
        int? filtroDia = null)
    {
        var query = AplicarFiltrosBase(
            _context.Pacientes
                .Include(p => p.TipoDocumento)
                .Include(p => p.Ipress)
                    .ThenInclude(i => i!.Microred),
            buscar, idIpress, idMicrored, idRed, filtroAnio, filtroMes, filtroDia);

        query = AplicarFiltroGrupoEdad(query, grupoEdad);

        var total = await query.CountAsync();
        
        var items = await query
            .OrderByDescending(p => p.FechaRegistro)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync();

        return new PaginacionResultado<Paciente>
        {
            Items = items,
            TotalRegistros = total,
            PaginaActual = pagina,
            TamanoPagina = tamano
        };
    }

    public async Task<Paciente?> ObtenerPorIdAsync(int id)
    {
        return await _context.Pacientes
            .Include(p => p.TipoDocumento)
            .Include(p => p.Ipress)
                .ThenInclude(i => i!.Microred)
            .Include(p => p.ControlIntegradoList)
            .FirstOrDefaultAsync(p => p.IdPaciente == id);
    }

    public async Task<Paciente?> ObtenerPorDniAsync(string dni)
    {
        return await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Dni == dni);
    }

    public async Task<bool> CrearAsync(Paciente paciente)
    {
        try
        {
            paciente.FechaRegistro = DateTime.Now;
            _context.Pacientes.Add(paciente);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ActualizarAsync(Paciente paciente)
    {
        try
        {
            _context.Pacientes.Update(paciente);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> EliminarAsync(int id)
    {
        try
        {
            var paciente = await _context.Pacientes.FindAsync(id);
            if (paciente == null) return false;
            _context.Pacientes.Remove(paciente);
            await _context.SaveChangesAsync();
            return true;
        }
        catch { return false; }
    }

    public async Task<bool> ExisteDniAsync(string dni, int? excludeId = null)
    {
        return await _context.Pacientes
            .AnyAsync(p => p.Dni == dni &&
                      (!excludeId.HasValue || p.IdPaciente != excludeId.Value));
    }

    public async Task<string> GenerarCodigoTemporalAsync()
    {
        var year = DateTime.Now.Year;
        var prefix = $"SD-{year}-";

        var ultimo = await _context.Pacientes
            .Where(p => p.IdTipoDocumento == TipoDocumento.IdSinDocumento && p.Dni!.StartsWith(prefix))
            .OrderByDescending(p => p.Dni)
            .Select(p => p.Dni)
            .FirstOrDefaultAsync();

        var siguiente = 1;
        if (!string.IsNullOrEmpty(ultimo))
        {
            var parte = ultimo.Substring(prefix.Length);
            if (int.TryParse(parte, out var num))
                siguiente = num + 1;
        }

        return $"{prefix}{siguiente:D6}";
    }

    public async Task<Dictionary<string, int>> ContarPorGruposEdadAsync(
        string? buscar = null,
        int? idIpress = null,
        int? idMicrored = null,
        int? idRed = null,
        int? filtroAnio = null,
        int? filtroMes = null,
        int? filtroDia = null)
    {
        var baseQuery = AplicarFiltrosBase(
            _context.Pacientes.AsQueryable(),
            buscar, idIpress, idMicrored, idRed, filtroAnio, filtroMes, filtroDia);

        var resultado = new Dictionary<string, int>();
        foreach (var tab in CredGrupoEdadHelper.TabsPediatricos)
        {
            resultado[tab.Clave] = await AplicarFiltroGrupoEdad(baseQuery, tab.Clave).CountAsync();
        }
        return resultado;
    }

    private static IQueryable<Paciente> AplicarFiltrosBase(
        IQueryable<Paciente> query,
        string? buscar,
        int? idIpress,
        int? idMicrored,
        int? idRed,
        int? filtroAnio,
        int? filtroMes,
        int? filtroDia)
    {
        if (idIpress.HasValue)
            query = query.Where(p => p.IdIpress == idIpress.Value);
        else if (idMicrored.HasValue)
            query = query.Where(p => p.Ipress != null && p.Ipress.IdMicrored == idMicrored.Value);
        else if (idRed.HasValue)
            query = query.Where(p => p.Ipress != null && p.Ipress.Microred != null && p.Ipress.Microred.IdRed == idRed.Value);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim().ToLower();
            query = query.Where(p =>
                p.Dni!.Contains(buscar) ||
                p.Nombres!.ToLower().Contains(buscar) ||
                p.Apellidos!.ToLower().Contains(buscar) ||
                p.HistoriClinica!.Contains(buscar));
        }

        if (filtroAnio.HasValue)
        {
            query = query.Where(p => p.ControlIntegradoList.Any(c =>
                c.FechaControl.Year == filtroAnio.Value &&
                (!filtroMes.HasValue || c.FechaControl.Month == filtroMes.Value) &&
                (!filtroDia.HasValue || c.FechaControl.Day == filtroDia.Value)));
        }

        return query;
    }

    private static IQueryable<Paciente> AplicarFiltroGrupoEdad(IQueryable<Paciente> query, string? grupoEdad)
    {
        if (string.IsNullOrWhiteSpace(grupoEdad)) return query;
        var hoy = DateTime.Today;

        return grupoEdad switch
        {
            "rn" => query.Where(p => EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 30),
            "m1" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 30 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 365),
            "1" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 365 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 730),
            "2" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 730 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 1095),
            "3" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 1095 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 1460),
            "4" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 1460 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 1825),
            "5" => query.Where(p =>
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) >= 1825 &&
                EF.Functions.DateDiffDay(p.FechaNacimiento, hoy) < 2190),
            _ => query
        };
    }
}
