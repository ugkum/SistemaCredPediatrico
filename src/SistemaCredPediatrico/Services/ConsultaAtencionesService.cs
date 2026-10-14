using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.CredCalidad;
namespace SistemaCredPediatrico.Services;

public class ConsultaAtencionesService : IConsultaAtencionesService
{
    private const int MaxResultados = 10_000;

    private readonly DatabaseContext _context;

    public ConsultaAtencionesService(DatabaseContext context) => _context = context;

    public Task<ConsultaAtencionesContextoVm> ObtenerContextoAsync(HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        return Task.FromResult(new ConsultaAtencionesContextoVm
        {
            Rol = alcance.Rol ?? "",
            AlcanceTexto = TextoAlcance(alcance, filtroMicrored, filtroIpress)
        });
    }

    public async Task<ConsultaAtencionesResultadoVm> BuscarAsync(
        HisAlcance alcance,
        string? dni,
        string? apellido,
        int? filtroMicrored,
        int? filtroIpress)
    {
        dni = dni?.Trim();
        apellido = apellido?.Trim();

        if (string.IsNullOrWhiteSpace(dni) && string.IsNullOrWhiteSpace(apellido))
            throw new InvalidOperationException("Indique DNI o apellidos para buscar.");

        if (!string.IsNullOrWhiteSpace(dni) && dni.Length < 4)
            throw new InvalidOperationException("El DNI debe tener al menos 4 caracteres.");

        if (!string.IsNullOrWhiteSpace(apellido) && apellido.Length < 2)
            throw new InvalidOperationException("Los apellidos deben tener al menos 2 caracteres.");

        var pacIds = await HisStagingLookupHelper.BuscarIdsPacienteAsync(_context, dni, apellido);
        if (pacIds.Count == 0)
            return new ConsultaAtencionesResultadoVm { MaxResultados = MaxResultados };

        var (idRed, idMicrored, idIpress) = ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var q = _context.HisNominalStaging.AsNoTracking()
            .Where(n => pacIds.Contains(n.IdPacienteHis));

        if (TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
        {
            var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress);
            if (estIds.Count == 0)
                return new ConsultaAtencionesResultadoVm { MaxResultados = MaxResultados };
            q = q.Where(n => estIds.Contains(n.IdEstablecimiento));
        }

        var nominal = await q
            .OrderByDescending(n => n.FechaAtencion)
            .ThenByDescending(n => n.IdCita)
            .ThenBy(n => n.IdCorrelativo)
            .ThenBy(n => n.CodigoItem)
            .Take(MaxResultados + 1)
            .ToListAsync();

        var truncado = nominal.Count > MaxResultados;
        if (truncado)
            nominal = nominal.Take(MaxResultados).ToList();

        if (nominal.Count == 0)
            return new ConsultaAtencionesResultadoVm { MaxResultados = MaxResultados, Truncado = truncado };

        var pacRefs = nominal.Select(n => (n.IdImportacion, n.IdPacienteHis)).Distinct();
        var pacMap = await HisStagingLookupHelper.ResolverPacientesAsync(_context, pacRefs);
        var estMap = await CargarEstablecimientosAsync(nominal.Select(n => n.IdEstablecimiento).Distinct().ToList());
        var catMap = await CargarCatalogoAsync(nominal.Select(n => n.CodigoItem).Distinct().ToList());

        var items = new List<ConsultaAtencionFilaVm>(nominal.Count);
        for (var i = 0; i < nominal.Count; i++)
        {
            var n = nominal[i];
            pacMap.TryGetValue(n.IdPacienteHis, out var pac);
            estMap.TryGetValue(n.IdEstablecimiento, out var est);
            catMap.TryGetValue(n.CodigoItem, out var desc);

            items.Add(new ConsultaAtencionFilaVm
            {
                NumeroOrden = i + 1,
                FechaAtencion = n.FechaAtencion,
                FechaAtencionTexto = n.FechaAtencion.ToString("dd/MM/yyyy"),
                Dni = pac?.NumeroDocumento ?? "",
                NombreCompleto = pac == null
                    ? ""
                    : TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres),
                Poblacion = ClasificarPoblacion(n, pac),
                Modulo = ClasificarModulo(n.CodigoItem),
                CodigoItem = n.CodigoItem,
                DescripcionItem = desc ?? "",
                ValorLab = n.ValorLab,
                Ipress = TextSanitizer.Entidad(est?.Nombre) ?? "",
                MicroRed = TextSanitizer.Entidad(est?.MicroRed) ?? "",
                Talla = n.Talla,
                Peso = n.Peso,
                Hemoglobina = n.Hemoglobina,
                EdadAtencion = FormatearEdadAtencion(n),
                FechaResultadoHb = n.FechaResultadoHb?.ToString("dd/MM/yyyy")
            });
        }

        return new ConsultaAtencionesResultadoVm
        {
            Total = items.Count,
            MaxResultados = MaxResultados,
            Truncado = truncado,
            Items = items
        };
    }

    private static string ClasificarPoblacion(HisNominalStaging n, HisPacienteStaging? pac)
    {
        if (HisMaternoGestionHelper.EsCodigoGestante(n.CodigoItem))
            return "Gestante";
        if (string.Equals(n.CondicionGestante, "GESTANTE", StringComparison.OrdinalIgnoreCase))
            return "Gestante";

        var meses = HisCredMapper.CalcularEdadMeses(n.AnioActualPaciente, n.MesActualPaciente, n.DiaActualPaciente);
        if (meses <= 132 || HisCredMapper.EsCodigoCred(n.CodigoItem) ||
            CoquitoSuplementacionCatalog.EsCodigoSuplementacion(n.CodigoItem) ||
            HisCredMapper.EsHemoglobina(n.CodigoItem))
            return "Niño CRED";

        if (pac != null)
        {
            var edadPac = (int)((n.FechaAtencion.Date - pac.FechaNacimiento.Date).TotalDays / 30.44);
            if (edadPac <= 132) return "Niño CRED";
        }

        return "General";
    }

    private static string ClasificarModulo(string codigo)
    {
        if (HisMaternoGestionHelper.EsCodigoGestante(codigo)) return "Gestante";
        if (HisCredMapper.EsCodigoCred(codigo)) return "Control CRED";
        if (CoquitoSuplementacionCatalog.EsCodigoSuplementacion(codigo)) return "Suplementación";
        if (HisCredMapper.EsHemoglobina(codigo) || CalidadCodigos.DxIn(codigo, "D509", "D649"))
            return "Anemia";
        return "Otro";
    }

    private static string FormatearEdadAtencion(HisNominalStaging n)
    {
        if (string.Equals(n.TipoEdad, "D", StringComparison.OrdinalIgnoreCase))
            return $"{n.EdadReg} días";

        if (string.Equals(n.TipoEdad, "A", StringComparison.OrdinalIgnoreCase))
        {
            if (n.MesActualPaciente > 0 || n.DiaActualPaciente > 0)
                return $"{n.AnioActualPaciente}a {n.MesActualPaciente}M {n.DiaActualPaciente}d";
            return $"{n.EdadReg} años";
        }

        var meses = HisCredMapper.CalcularEdadMeses(n.AnioActualPaciente, n.MesActualPaciente, n.DiaActualPaciente);
        if (meses > 0)
        {
            if (meses < 12) return $"{meses} meses";
            var anios = meses / 12;
            var rest = meses % 12;
            return rest == 0 ? $"{anios} años" : $"{anios}a {rest}M";
        }

        return $"{n.EdadReg} meses";
    }

    private async Task<Dictionary<int, EstInfo>> CargarEstablecimientosAsync(List<int> ids)
    {
        var map = new Dictionary<int, EstInfo>();
        foreach (var lote in ids.Chunk(1500))
        {
            var rows = await _context.HisEstablecimientos.AsNoTracking()
                .Where(e => lote.Contains(e.IdEstablecimientoHis))
                .Select(e => new { e.IdEstablecimientoHis, e.Nombre, e.MicroRed })
                .ToListAsync();
            foreach (var e in rows)
                map.TryAdd(e.IdEstablecimientoHis, new EstInfo(e.Nombre, e.MicroRed));
        }
        return map;
    }

    private async Task<Dictionary<string, string>> CargarCatalogoAsync(List<string> codigos)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var lote in codigos.Chunk(500))
        {
            var rows = await _context.HisCatalogoCpms.AsNoTracking()
                .Where(c => lote.Contains(c.CodigoItem))
                .Select(c => new { c.CodigoItem, c.Descripcion })
                .ToListAsync();
            foreach (var c in rows)
                map.TryAdd(c.CodigoItem, c.Descripcion);
        }
        return map;
    }

    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(int? idRed, int? idMicrored, int? idIpress)
    {
        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return new HashSet<int>();

        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue) ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0) return new HashSet<int>();

        return (await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis).ToListAsync()).ToHashSet();
    }

    private static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    private static (int? IdRed, int? IdMicrored, int? IdIpress) ResolverFiltros(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return (alcance.IdRed, filtroMicrored ?? alcance.IdMicrored, filtroIpress);
        if (filtroMicrored.HasValue) return (alcance.IdRed, filtroMicrored, null);
        return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);
    }

    private static string TextoAlcance(HisAlcance a, int? filtroMicro, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return "IPRESS seleccionada";
        if (filtroMicro.HasValue) return "Microred seleccionada";
        if (a.IdIpress.HasValue) return "Su IPRESS";
        if (a.IdMicrored.HasValue) return "Su microred";
        if (a.IdRed.HasValue) return "Su red de salud";
        if (a.EsSuperAdmin || a.Rol == "Informatica") return "Nacional";
        return "Nacional";
    }

    private sealed record EstInfo(string? Nombre, string? MicroRed);
}
