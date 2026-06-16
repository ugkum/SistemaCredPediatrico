using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedMc01Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        FedMc01Variante variante, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        FedMc01Variante variante, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress);
}

public class FedMc01Service : IFedMc01Service
{
    private const string Ficha = "MC-01.01";

    private readonly DatabaseContext _context;
    private readonly IFedQuintilCatalogoService _quintilService;

    public FedMc01Service(DatabaseContext context, IFedQuintilCatalogoService quintilService)
    {
        _context = context;
        _quintilService = quintilService;
    }

    public Task<FedSi02PaginaVm> EvaluarAsync(
        FedMc01Variante variante, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano) =>
        EvaluarInternoAsync(variante, alcance, anio, mes, filtroMicrored, filtroIpress, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        FedMc01Variante variante, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress)
    {
        var info = FedMc01VarianteHelper.Info(variante);
        var data = await EvaluarInternoAsync(
            variante, alcance, anio, mes, filtroMicrored, filtroIpress, 1, int.MaxValue, sinPaginacion: true);
        var slug = FedMc01VarianteHelper.Slug(variante);
        return FedExcelExportHelper.Generar(data, $"MC-01-01-{slug}", info.Titulo, incluirFechasEsperadas: true);
    }

    private async Task<FedSi02PaginaVm> EvaluarInternoAsync(
        FedMc01Variante variante, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano, bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var info = FedMc01VarianteHelper.Info(variante);
        var cultura = CultureInfo.GetCultureInfo("es-PE");
        var resumen = new FedSi02ResumenVm
        {
            Ficha = Ficha,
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

        var queryPartos = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.Anio == anio && n.Mes == mes)
            .Where(n => n.CodigoItem.StartsWith("O800"));

        if (filtrarOrg)
            queryPartos = queryPartos.Where(n => estIds.Contains(n.IdEstablecimiento));

        var partosRaw = await queryPartos
            .Select(n => new
            {
                n.IdPacienteHis,
                n.IdEstablecimiento,
                n.FechaAtencion,
                n.CodigoItem,
                n.ValorLab
            })
            .ToListAsync();

        var partos = partosRaw
            .Where(p => FedMc01HisHelper.EsPartoInstitucional(p.CodigoItem.Trim(), p.ValorLab))
            .GroupBy(p => p.IdPacienteHis)
            .Select(g => g.OrderByDescending(x => x.FechaAtencion).First())
            .ToList();

        if (partos.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var idsPac = partos.Select(p => p.IdPacienteHis).Distinct().ToList();
        var desde = inicioMes.AddDays(-320);
        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsPac, desde, finMes);

        var mapaEst = await CargarMapaEstablecimientosAsync();
        var mapaUbigeo = await CargarUbigeoEstablecimientosAsync();
        var pacientes = await CargarPacientesAsync(idsPac);

        var filasEval = new List<FedSi02FilaVm>();
        foreach (var parto in partos)
        {
            hisPorPac.TryGetValue(parto.IdPacienteHis, out var rows);
            var ev = FedMc01HisHelper.MapearEventos(rows ?? []);
            var sgParto = FedMc01HisHelper.SemanasAlParto(ev, parto.FechaAtencion.Date);
            if (sgParto.HasValue && sgParto.Value < FedMc01HisHelper.SemanasMinParto)
                continue;

            var tienePac = pacientes.TryGetValue(parto.IdPacienteHis, out var pac);
            if (tienePac && pac.IdTipoDocumento != 1)
                continue;

            mapaEst.TryGetValue(parto.IdEstablecimiento, out var est);

            var ubigeoRes = ResolverUbigeoResidencia(tienePac ? pac.IdEstablecimiento : 0, parto.IdEstablecimiento, mapaUbigeo);
            if (variante == FedMc01Variante.QuintilQ1Q2 && !await _quintilService.EsQuintilQ1Q2Async(ubigeoRes))
                continue;

            var cumplePaquete = FedMc01HisHelper.CumplePaqueteIntegrado(ev, out var checks);
            var cumpleGe37 = !sgParto.HasValue || sgParto >= FedMc01HisHelper.SemanasMinParto;
            var cumple = cumplePaquete && cumpleGe37;

            var criterios = checks
                .Where(c => c.Codigo is "EXAM-1T" or "PREN-T1" or "PREN-T2" or "PREN-T3" or "SUPL-5")
                .Select(c => FedCriterioHelper.CriterioSinVentana(
                    c.Codigo,
                    DescripcionCriterio(c.Codigo),
                    c.Cumple,
                    null,
                    null))
                .ToList();

            criterios.Insert(0, FedCriterioHelper.CriterioSinVentana(
                "PARTO-GE37",
                "Parto institucional ≥37 SG",
                !sgParto.HasValue || sgParto >= FedMc01HisHelper.SemanasMinParto,
                parto.FechaAtencion,
                sgParto?.ToString()));

            var nombre = tienePac
                ? $"{pac.ApellidoPaterno} {pac.ApellidoMaterno} {pac.Nombres}".Trim()
                : $"Paciente HIS {parto.IdPacienteHis}";

            var detalleExtra = variante == FedMc01Variante.QuintilQ1Q2 && !string.IsNullOrEmpty(ubigeoRes)
                ? $" · Ubigeo {ubigeoRes}"
                : "";

            var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
            filasEval.Add(new FedSi02FilaVm
            {
                Microred = est.MicroRed,
                Establecimiento = est.Nombre,
                TipoDoc = tienePac && pac.IdTipoDocumento == 1 ? "DNI" : "DOC",
                NumDoc = tienePac ? pac.NumeroDocumento : null,
                NombreCompleto = nombre,
                FechaNacimiento = parto.FechaAtencion.ToString("yyyy-MM-dd"),
                EdadDias = sgParto ?? 0,
                Cumple = cumple,
                Criterios = criterios,
                DetalleCumplimiento = cumple
                    ? $"Cumple paquete MC-01.01{detalleExtra}"
                    : $"Falta: {falta}{detalleExtra}"
            });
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

    private static string? ResolverUbigeoResidencia(
        int idEstablecimientoPaciente, int idEstablecimientoParto,
        IReadOnlyDictionary<int, string> mapaUbigeo)
    {
        if (idEstablecimientoPaciente > 0
            && mapaUbigeo.TryGetValue(idEstablecimientoPaciente, out var ubPac)
            && !string.IsNullOrWhiteSpace(ubPac))
            return ubPac;

        if (mapaUbigeo.TryGetValue(idEstablecimientoParto, out var ubParto)
            && !string.IsNullOrWhiteSpace(ubParto))
            return ubParto;

        return null;
    }

    private static string DescripcionCriterio(string codigo) => codigo switch
    {
        "PERFIL-OBS" => "Perfil obstétrico 80055.01 (1er trim.)",
        "EXAM-HB" => "Hb 1er trimestre",
        "EXAM-SIF" => "Tamizaje sífilis 1er trim.",
        "EXAM-VIH" => "Tamizaje VIH 1er trim.",
        "EXAM-ORU" => "Tamizaje bacteriuria 1er trim.",
        "EXAM-1T" => "Exámenes auxiliares 1er trim. (4 o perfil)",
        "PREN-T1" => "≥1 control prenatal 1er trim.",
        "PREN-T2" => "≥2 controles 2do trim.",
        "PREN-T3" => "≥3 controles 3er trim.",
        "SUPL-5" => "≥5 entregas hierro + ác. fólico",
        _ => codigo
    };

    private async Task<Dictionary<long, HisPacienteInfo>> CargarPacientesAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisPacienteInfo>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis))
                .Select(p => new HisPacienteInfo(
                    p.IdPacienteHis, p.IdTipoDocumento, p.NumeroDocumento,
                    p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres, p.IdEstablecimiento))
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

    private async Task<Dictionary<int, string>> CargarUbigeoEstablecimientosAsync()
    {
        var rows = await _context.HisEstablecimientos.AsNoTracking()
            .Where(e => e.Ubigeo != null && e.Ubigeo != "")
            .Select(e => new { e.IdEstablecimientoHis, e.Ubigeo })
            .ToListAsync();
        return rows.ToDictionary(r => r.IdEstablecimientoHis, r => r.Ubigeo!.Trim());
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

    private readonly record struct HisPacienteInfo(
        long IdPacienteHis, int IdTipoDocumento, string NumeroDocumento,
        string ApellidoPaterno, string ApellidoMaterno, string Nombres, int IdEstablecimiento);

    private readonly record struct EstInfo(string MicroRed, string Nombre);
}
