using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedSi03Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress);
}

public class FedSi03Service : IFedSi03Service
{
    private readonly DatabaseContext _context;

    public FedSi03Service(DatabaseContext context) => _context = context;

    public Task<FedSi02PaginaVm> EvaluarAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano) =>
        EvaluarInternoAsync(ficha, alcance, anio, mes, filtroMicrored, filtroIpress, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress)
    {
        var data = await EvaluarInternoAsync(
            ficha, alcance, anio, mes, filtroMicrored, filtroIpress, 1, int.MaxValue, sinPaginacion: true);
        var info = InfoFicha(ficha);
        return FedExcelExportHelper.Generar(data, ficha.Replace(".", "-"), info.Titulo, incluirFechasEsperadas: true);
    }

    private async Task<FedSi02PaginaVm> EvaluarInternoAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano, bool sinPaginacion = false)
    {
        ficha = ficha.Trim().ToUpperInvariant();
        if (!FedSi03HisHelper.Fichas.ContainsKey(ficha))
            throw new ArgumentException($"Ficha SI-03 no soportada: {ficha}");

        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var info = InfoFicha(ficha);
        var cultura = CultureInfo.GetCultureInfo("es-PE");
        var resumen = new FedSi02ResumenVm
        {
            Ficha = ficha,
            Titulo = info.Titulo,
            Anio = anio,
            Mes = mes,
            PeriodoTexto = $"{cultura.DateTimeFormat.GetMonthName(mes)} {anio}",
            MetaTexto = info.Meta
        };

        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var filtrarOrg = FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress);
        var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress, alcance.EsSuperAdmin);

        if (filtrarOrg && estIds.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var inicioMes = new DateTime(anio, mes, 1);
        var finMes = inicioMes.AddMonths(1).AddDays(-1);

        var queryMes = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.FechaAtencion >= inicioMes && n.FechaAtencion <= finMes);

        if (filtrarOrg)
            queryMes = queryMes.Where(n => estIds.Contains(n.IdEstablecimiento));

        var idsPacMes = await queryMes.Select(n => n.IdPacienteHis).Distinct().ToListAsync();
        if (idsPacMes.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var pacientes = await CargarPacientesAsync(idsPacMes);
        var idsElegibles = idsPacMes
            .Where(id => pacientes.TryGetValue(id, out var p)
                && p.IdTipoDocumento == 1
                && FedSi03HisHelper.EsAdolescenteMujer(p.FechaNacimiento, p.Genero, finMes))
            .ToList();

        if (idsElegibles.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var desde = ficha == "SI-03.02"
            ? inicioMes.AddDays(-(FedSi03HisHelper.DiasMesesPreviosHb + FedSi03HisHelper.DiasSegundoHbMax + 30))
            : inicioMes.AddDays(-30);

        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsElegibles, desde, finMes);
        var mapaEst = await CargarMapaEstablecimientosAsync();

        var filasEval = new List<FedSi02FilaVm>();
        foreach (var idPac in idsElegibles)
        {
            if (!pacientes.TryGetValue(idPac, out var pac)) continue;

            hisPorPac.TryGetValue(idPac, out var rows);
            var ev = FedSi03HisHelper.MapearEventos(rows ?? []);

            List<(string Codigo, bool Cumple)> checks;
            bool cumple;
            if (ficha == "SI-03.01")
                cumple = FedSi03HisHelper.EvaluarSi0301(ev, inicioMes, finMes, out checks);
            else
                cumple = FedSi03HisHelper.EvaluarSi0302(ev, inicioMes, finMes, out checks);

            var enDenominador = ficha == "SI-03.01"
                ? checks.Any(c => c.Codigo == "ATEN-MES" && c.Cumple) && !FedSi03HisHelper.PacienteGestante(ev)
                : checks.Any(c => c.Codigo == "ATEN-MES" && c.Cumple)
                    && checks.Any(c => c.Codigo == "HB-119D" && c.Cumple)
                    && !FedSi03HisHelper.PacienteGestante(ev);

            if (!enDenominador) continue;

            var fechaRef = ficha == "SI-03.02"
                ? FedSi03HisHelper.FechaHbIndiceSinAnemia(ev, inicioMes) ?? inicioMes
                : FedSi03HisHelper.DiasAtencionMes(ev, inicioMes, finMes).FirstOrDefault();

            if (fechaRef == default) fechaRef = inicioMes;

            var idEst = ev
                .Where(e => e.Fecha >= inicioMes && e.Fecha <= finMes)
                .Select(e => e.IdEstablecimiento)
                .FirstOrDefault();

            mapaEst.TryGetValue(idEst, out var est);
            var edad = FedSi03HisHelper.EdadAnios(pac.FechaNacimiento, finMes);

            filasEval.Add(CrearFila(pac, est, fechaRef, edad, cumple, checks, ficha));
        }

        resumen.Denominador = filasEval.Count;
        resumen.Numerador = filasEval.Count(f => f.Cumple);
        resumen.Porcentaje = resumen.Denominador > 0
            ? Math.Round(100m * resumen.Numerador / resumen.Denominador, 1)
            : 0;

        var items = filasEval
            .OrderBy(f => f.Microred)
            .ThenBy(f => f.Establecimiento)
            .ThenBy(f => f.NombreCompleto)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToList();

        return new FedSi02PaginaVm
        {
            Resumen = resumen,
            Total = filasEval.Count,
            Pagina = pagina,
            Tamano = sinPaginacion ? filasEval.Count : tamano,
            Items = items
        };
    }

    private static FedSi02FilaVm CrearFila(
        AdolPacienteInfo pac, EstInfo est, DateTime fechaRef, int edad,
        bool cumple, List<(string Codigo, bool Cumple)> checks, string ficha)
    {
        var criterios = checks.Select(c => FedCriterioHelper.CriterioSinVentana(
            c.Codigo, DescripcionCriterio(c.Codigo), c.Cumple, fechaRef, null)).ToList();

        var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
        var nombre = $"{pac.ApellidoPaterno} {pac.ApellidoMaterno} {pac.Nombres}".Trim();

        return new FedSi02FilaVm
        {
            Microred = est.MicroRed,
            Establecimiento = est.Nombre,
            TipoDoc = "DNI",
            NumDoc = pac.NumeroDocumento,
            NombreCompleto = nombre,
            FechaNacimiento = pac.FechaNacimiento.ToString("yyyy-MM-dd"),
            EdadDias = edad,
            Cumple = cumple,
            Criterios = criterios,
            DetalleCumplimiento = cumple ? $"Cumple {ficha}" : $"Falta: {falta}"
        };
    }

    private static (string Titulo, string Meta) InfoFicha(string ficha) =>
        FedSi03HisHelper.Fichas.TryGetValue(ficha, out var info) ? info : (ficha, "");

    private static string DescripcionCriterio(string codigo) => codigo switch
    {
        "ATEN-MES" => "Atención en el mes (no solo vacuna/telemedicina)",
        "HB-DIA" => "Dosaje Hb mismo día de atención",
        "NO-GEST" => "No gestante",
        "HB-119D" => "Hb sin anemia ~119 días antes del mes",
        "SIN-ANEM" => "Sin D509/D649 el día del Hb índice",
        "HIERRO-IDX" => "Hierro + ác. fólico (99199.26) día Hb índice",
        "CONSEJ-IDX" => "Consejería alimentaria/nutricional (99403)",
        "HB-3M" => "2do dosaje Hb ~3 meses post suplemento",
        _ => codigo
    };

    private async Task<Dictionary<long, AdolPacienteInfo>> CargarPacientesAsync(List<long> ids)
    {
        var map = new Dictionary<long, AdolPacienteInfo>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis))
                .Select(p => new AdolPacienteInfo(
                    p.IdPacienteHis, p.IdTipoDocumento, p.NumeroDocumento,
                    p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres,
                    p.FechaNacimiento, p.Genero, p.IdEstablecimiento))
                .ToListAsync();
            foreach (var r in rows)
                map[r.IdPacienteHis] = r;
        }
        return map;
    }

    private async Task<Dictionary<int, EstInfo>> CargarMapaEstablecimientosAsync()
    {
        var rows = await _context.HisEstablecimientos.AsNoTracking()
            .Select(e => new { e.IdEstablecimientoHis, e.Nombre, e.MicroRed })
            .ToListAsync();
        return rows.ToDictionary(r => r.IdEstablecimientoHis, r => new EstInfo(r.MicroRed ?? "", r.Nombre ?? ""));
    }

    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(
        int? idRed, int? idMicrored, int? idIpress, bool superAdmin)
    {
        if (superAdmin && !FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress))
            return [];

        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)
            return superAdmin ? [] : new HashSet<int>();

        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (idIpress.HasValue) ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);
        else if (idMicrored.HasValue) ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);
        else if (idRed.HasValue) ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);

        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();
        if (ipressIds.Count == 0) return new HashSet<int>();

        return (await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))
            .Select(e => e.IdEstablecimientoHis)
            .ToListAsync()).ToHashSet();
    }

    private readonly record struct AdolPacienteInfo(
        long IdPacienteHis, int IdTipoDocumento, string NumeroDocumento,
        string ApellidoPaterno, string ApellidoMaterno, string Nombres,
        DateTime FechaNacimiento, string Genero, int IdEstablecimiento);

    private readonly record struct EstInfo(string MicroRed, string Nombre);
}
