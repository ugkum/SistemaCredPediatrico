using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedVi01Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        string ficha, HisAlcance alcance, int anio, int mes,
        int? filtroMicrored, int? filtroIpress);
}

public class FedVi01Service : IFedVi01Service
{
    private readonly DatabaseContext _context;

    public FedVi01Service(DatabaseContext context) => _context = context;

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
        if (!FedVi01HisHelper.Fichas.ContainsKey(ficha))
            throw new ArgumentException($"Ficha VI-01 no soportada: {ficha}");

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

        List<long> idsPac;
        DateTime desde;

        if (ficha == "VI-01.01")
        {
            var query = _context.HisNominalStaging.AsNoTracking()
                .Where(n => n.FechaAtencion >= inicioMes && n.FechaAtencion <= finMes)
                .Where(n => n.CodigoItem.StartsWith("Z349") || n.CodigoItem.StartsWith("Z359"));

            if (filtrarOrg)
                query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

            idsPac = await query.Select(n => n.IdPacienteHis).Distinct().ToListAsync();
            desde = inicioMes.AddDays(-30);
        }
        else
        {
            desde = finMes.AddDays(-200);
            var query = _context.HisNominalStaging.AsNoTracking()
                .Where(n => n.FechaAtencion >= desde && n.FechaAtencion <= finMes)
                .Where(n => n.CodigoItem.StartsWith("T74")
                    || n.CodigoItem.StartsWith("Y04")
                    || n.CodigoItem.StartsWith("Y05")
                    || n.CodigoItem.StartsWith("Y06")
                    || n.CodigoItem.StartsWith("Y07")
                    || n.CodigoItem.StartsWith("Y08")
                    || n.CodigoItem.StartsWith("R456")
                    || n.CodigoItem.StartsWith("96150"));

            if (filtrarOrg)
                query = query.Where(n => estIds.Contains(n.IdEstablecimiento));

            idsPac = await query.Select(n => n.IdPacienteHis).Distinct().ToListAsync();
        }

        if (idsPac.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var pacientes = await CargarPacientesAsync(idsPac);
        var idsElegibles = idsPac
            .Where(id => pacientes.TryGetValue(id, out var p) && p.IdTipoDocumento == 1)
            .ToList();

        if (idsElegibles.Count == 0)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var hisPorPac = await FedHisDocumentLoader.CargarPorPacientesAsync(_context, idsElegibles, desde, finMes);
        var mapaEst = await CargarMapaEstablecimientosAsync();

        var filasEval = new List<FedSi02FilaVm>();
        foreach (var idPac in idsElegibles)
        {
            if (!pacientes.TryGetValue(idPac, out var pac)) continue;

            hisPorPac.TryGetValue(idPac, out var rows);
            var ev = FedVi01HisHelper.MapearEventos(rows ?? []);

            List<(string Codigo, bool Cumple)> checks;
            bool cumple;
            bool enDenominador;

            if (ficha == "VI-01.01")
            {
                cumple = FedVi01HisHelper.EvaluarVi0101(ev, inicioMes, finMes, out checks);
                enDenominador = checks.Any(c => c.Codigo == "APN-TAM" && c.Cumple);
            }
            else
            {
                cumple = FedVi01HisHelper.EvaluarVi0102(ev, inicioMes, finMes, out checks);
                enDenominador = FedVi01HisHelper.EnDenominadorVi0102(ev, inicioMes, finMes, checks);
            }

            if (!enDenominador) continue;

            var fechaRef = ficha == "VI-01.02"
                ? FedVi01HisHelper.FechaDiagnosticoViolencia(ev, FedVi01HisHelper.FechaTamizajePositivo(ev)) ?? inicioMes
                : ev.Where(e => e.Fecha >= inicioMes && e.Fecha <= finMes && FedVi01HisHelper.EsPrenatal(e.Codigo))
                    .Select(e => e.Fecha)
                    .DefaultIfEmpty(inicioMes)
                    .Min();

            var idEst = ev
                .Where(e => e.Fecha >= inicioMes && e.Fecha <= finMes)
                .Select(e => e.IdEstablecimiento)
                .FirstOrDefault();

            mapaEst.TryGetValue(idEst, out var est);
            filasEval.Add(CrearFila(pac, est, fechaRef, cumple, checks, ficha));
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
        GestPacienteInfo pac, EstInfo est, DateTime fechaRef,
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
            FechaNacimiento = fechaRef.ToString("yyyy-MM-dd"),
            EdadDias = 0,
            Cumple = cumple,
            Criterios = criterios,
            DetalleCumplimiento = cumple ? $"Cumple {ficha}" : $"Falta: {falta}"
        };
    }

    private static (string Titulo, string Meta) InfoFicha(string ficha) =>
        FedVi01HisHelper.Fichas.TryGetValue(ficha, out var info) ? info : (ficha, "");

    private static string DescripcionCriterio(string codigo) => codigo switch
    {
        "APN-TAM" => "APN + tamizaje violencia (96150.01) mismo día",
        "R456-D" => "Tamizaje positivo R456 (diagnóstico D)",
        "TAM-R456" => "Tamizaje positivo R456 en gestación",
        "DX-VIO" => "Diagnóstico violencia T74x/Y04-Y08 (≤15 días post R456)",
        "NO-PARTO-PREV" => "Sin parto en meses previos",
        "CSM-2" => "≥2 consultas salud mental (99207/99214/99215)",
        "PSICO-6" => "≥6 psicoterapias individuales",
        _ => codigo
    };

    private async Task<Dictionary<long, GestPacienteInfo>> CargarPacientesAsync(List<long> ids)
    {
        var map = new Dictionary<long, GestPacienteInfo>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis))
                .Select(p => new GestPacienteInfo(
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

    private readonly record struct GestPacienteInfo(
        long IdPacienteHis, int IdTipoDocumento, string NumeroDocumento,
        string ApellidoPaterno, string ApellidoMaterno, string Nombres, int IdEstablecimiento);

    private readonly record struct EstInfo(string MicroRed, string Nombre);
}
