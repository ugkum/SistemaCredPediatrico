using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedSi01Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress);
}

public class FedSi01Service : IFedSi01Service
{
    private readonly DatabaseContext _context;

    public FedSi01Service(DatabaseContext context) => _context = context;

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
        if (!FedSi01HisHelper.Fichas.ContainsKey(ficha))
            throw new ArgumentException($"Ficha SI-01 no soportada: {ficha}");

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

        var filasEval = ficha switch
        {
            "SI-01.01" => await EvaluarCaptacionAsync(inicioMes, finMes, estIds, filtrarOrg),
            "SI-01.02" => await EvaluarAnemiaAsync(inicioMes, finMes, estIds, filtrarOrg),
            "SI-01.03" => await EvaluarSinAnemiaAsync(anio, mes, inicioMes, finMes, estIds, filtrarOrg),
            _ => []
        };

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

    private async Task<List<FedSi02FilaVm>> EvaluarCaptacionAsync(
        DateTime inicioMes, DateTime finMes, HashSet<int> estIds, bool filtrarOrg)
    {
        var query = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.FechaAtencion >= inicioMes && n.FechaAtencion <= finMes)
            .Where(n => n.CodigoItem.StartsWith("Z349") || n.CodigoItem.StartsWith("Z359"));

        if (filtrarOrg)
            query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

        var candidatos = await query
            .Select(n => new { n.IdPacienteHis, n.IdEstablecimiento })
            .Distinct()
            .ToListAsync();

        if (candidatos.Count == 0) return [];

        var idsPac = candidatos.Select(c => c.IdPacienteHis).Distinct().ToList();
        var desde = inicioMes.AddDays(-320);
        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsPac, desde, finMes);
        var pacientes = await CargarPacientesAsync(idsPac);
        var mapaEst = await CargarMapaEstablecimientosAsync();
        var estPorPac = candidatos.GroupBy(c => c.IdPacienteHis)
            .ToDictionary(g => g.Key, g => g.First().IdEstablecimiento);

        var filas = new List<FedSi02FilaVm>();
        foreach (var idPac in idsPac)
        {
            if (!pacientes.TryGetValue(idPac, out var pac) || pac.IdTipoDocumento != 1)
                continue;

            hisPorPac.TryGetValue(idPac, out var rows);
            var ev = FedMc01HisHelper.MapearEventos(rows ?? []);
            var cumple = FedSi01HisHelper.EvaluarSi0101(ev, inicioMes, finMes, out var checks);

            var primera = FedSi01HisHelper.PrimeraPrenatalHistorica(ev);
            if (primera == null || primera.Fecha < inicioMes || primera.Fecha > finMes)
                continue;

            estPorPac.TryGetValue(idPac, out var idEst);
            mapaEst.TryGetValue(idEst, out var est);

            filas.Add(CrearFila(pac, est, primera.Fecha, primera.SemanasGestacion ?? 0, cumple, checks, ficha: "SI-01.01"));
        }

        return filas;
    }

    private async Task<List<FedSi02FilaVm>> EvaluarAnemiaAsync(
        DateTime inicioMes, DateTime finMes, HashSet<int> estIds, bool filtrarOrg)
    {
        var ventanaDesde = finMes.AddDays(-120);
        var query = _context.HisNominalStaging.AsNoTracking()
            .Where(n => n.FechaAtencion >= ventanaDesde && n.FechaAtencion <= finMes)
            .Where(n => n.CodigoItem.StartsWith("O990")
                || n.CodigoItem.StartsWith("99199.26")
                || n.CodigoItem.StartsWith("85018")
                || n.CodigoItem.StartsWith("85031")
                || n.CodigoItem.StartsWith("80055"));

        if (filtrarOrg)
            query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

        var idsPac = await query.Select(n => n.IdPacienteHis).Distinct().ToListAsync();
        if (idsPac.Count == 0) return [];

        var desde = ventanaDesde.AddDays(-30);
        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsPac, desde, finMes);
        var pacientes = await CargarPacientesAsync(idsPac);
        var mapaEst = await CargarMapaEstablecimientosAsync();

        var filas = new List<FedSi02FilaVm>();
        foreach (var idPac in idsPac)
        {
            if (!pacientes.TryGetValue(idPac, out var pac) || pac.IdTipoDocumento != 1)
                continue;

            hisPorPac.TryGetValue(idPac, out var rows);
            var ev = FedMc01HisHelper.MapearEventos(rows ?? []);
            var inicioAnemia = FedSi01HisHelper.FechaInicioAnemia(ev);
            if (!inicioAnemia.HasValue || inicioAnemia < ventanaDesde || inicioAnemia > finMes)
                continue;

            if (ev.Any(e => FedMc01HisHelper.EsPartoInstitucional(e.Codigo, e.ValorLab) && e.Fecha < inicioMes))
                continue;

            var cumple = FedSi01HisHelper.EvaluarSi0102(ev, inicioMes, finMes, out var checks);
            mapaEst.TryGetValue(pac.IdEstablecimiento, out var est);

            filas.Add(CrearFila(pac, est, inicioAnemia.Value, 0, cumple, checks, ficha: "SI-01.02"));
        }

        return filas;
    }

    private async Task<List<FedSi02FilaVm>> EvaluarSinAnemiaAsync(
        int anio, int mes, DateTime inicioMes, DateTime finMes,
        HashSet<int> estIds, bool filtrarOrg)
    {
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

        if (partos.Count == 0) return [];

        var idsPac = partos.Select(p => p.IdPacienteHis).Distinct().ToList();
        var desde = inicioMes.AddDays(-320);
        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsPac, desde, finMes);
        var pacientes = await CargarPacientesAsync(idsPac);
        var mapaEst = await CargarMapaEstablecimientosAsync();

        var filas = new List<FedSi02FilaVm>();
        foreach (var parto in partos)
        {
            if (!pacientes.TryGetValue(parto.IdPacienteHis, out var pac) || pac.IdTipoDocumento != 1)
                continue;

            hisPorPac.TryGetValue(parto.IdPacienteHis, out var rows);
            var ev = FedMc01HisHelper.MapearEventos(rows ?? []);
            var sgParto = FedMc01HisHelper.SemanasAlParto(ev, parto.FechaAtencion.Date);
            if (sgParto.HasValue && sgParto < FedMc01HisHelper.SemanasMinParto)
                continue;

            var cumple = FedSi01HisHelper.EvaluarSi0103(ev, parto.FechaAtencion.Date, out var checks);
            var enDenominador = checks.Any(c => c.Codigo == "HB-1T" && c.Cumple)
                && checks.Any(c => c.Codigo == "SIN-ANEM" && c.Cumple)
                && checks.Any(c => c.Codigo == "PARTO-GE37" && c.Cumple);
            if (!enDenominador) continue;

            mapaEst.TryGetValue(parto.IdEstablecimiento, out var est);
            filas.Add(CrearFila(pac, est, parto.FechaAtencion, sgParto ?? 0, cumple, checks, ficha: "SI-01.03"));
        }

        return filas;
    }

    private static FedSi02FilaVm CrearFila(
        HisPacienteInfo pac, EstInfo est, DateTime fechaRef, int sg,
        bool cumple, List<(string Codigo, bool Cumple)> checks, string ficha)
    {
        var criterios = checks.Select(c => FedCriterioHelper.CriterioSinVentana(
            c.Codigo, DescripcionCriterio(c.Codigo, ficha), c.Cumple, fechaRef, null)).ToList();

        var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
        var nombre = $"{pac.ApellidoPaterno} {pac.ApellidoMaterno} {pac.Nombres}".Trim();

        return new FedSi02FilaVm
        {
            Microred = est.MicroRed,
            Establecimiento = est.Nombre,
            TipoDoc = "DNI",
            NumDoc = pac.NumeroDocumento,
            NombreCompleto = nombre,
            FechaNacimiento = fechaRef.ToString("yyyy-MM-dd"),
            EdadDias = sg,
            Cumple = cumple,
            Criterios = criterios,
            DetalleCumplimiento = cumple ? $"Cumple {ficha}" : $"Falta: {falta}"
        };
    }

    private static (string Titulo, string Meta) InfoFicha(string ficha) =>
        FedSi01HisHelper.Fichas.TryGetValue(ficha, out var info)
            ? info
            : (ficha, "");

    private static string DescripcionCriterio(string codigo, string ficha) => codigo switch
    {
        "PREN-1RA" => "1ra atención prenatal en el mes",
        "CAPT-T1" => "Captación 1er trim. (<14 SG, Z3491/Z3591)",
        "SG-14" => "Semanas gestación ≤13",
        "INIC-ANEM" => "Inicio anemia (Hb+O990+hierro mismo día)",
        "NO-PARTO-PREV" => "Sin parto en meses previos",
        "HIERRO-4" => "≥4 entregas tratamiento hierro",
        "HB-3" => "≥3 dosajes hemoglobina",
        "PARTO-GE37" => "Parto institucional ≥37 SG",
        "HB-1T" => "Hb 1er trimestre (<14 SG)",
        "SIN-ANEM" => "Sin diagnóstico O990 en gestación",
        "SUPL-5" => "≥5 suplementos hierro (desde 14 SG)",
        "HB-25-28" => "2do dosaje Hb (25-28 SG)",
        "HB-37-40" => "3er dosaje Hb (37-40 SG)",
        "DOSAJES" => "Esquema 2do y 3er dosaje Hb",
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
