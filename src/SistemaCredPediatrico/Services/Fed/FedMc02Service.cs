using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedMc02Service
{
    Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress);
}

public class FedMc02Service : IFedMc02Service
{
    private const string Ficha = "MC-02.01";
    private const string Titulo = "Paquete infantil: vacunas + hierro + Hb 6M + DNI";
    private const string Meta = "Meta verificación Nov-2026 · Niños <12 meses · SIS/Sin seguro";

    private readonly DatabaseContext _context;
    private readonly IFedPadronImportService _padronService;

    public FedMc02Service(DatabaseContext context, IFedPadronImportService padronService)
    {
        _context = context;
        _padronService = padronService;
    }

    public Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano) =>
        EvaluarInternoAsync(alcance, anio, mes, idPadron, filtroMicrored, filtroIpress, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress)
    {
        var data = await EvaluarInternoAsync(
            alcance, anio, mes, idPadron, filtroMicrored, filtroIpress, 1, int.MaxValue, sinPaginacion: true);
        return FedExcelExportHelper.Generar(data, "MC-02-01", Titulo, incluirFechasEsperadas: true);
    }

    private async Task<FedSi02PaginaVm> EvaluarInternoAsync(
        HisAlcance alcance, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano, bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var padronImp = idPadron.HasValue
            ? await _context.FedPadronImportaciones.AsNoTracking().FirstOrDefaultAsync(p => p.IdImportacion == idPadron)
            : await _padronService.ObtenerActivoAsync();

        var finMes = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
        var cultura = CultureInfo.GetCultureInfo("es-PE");

        var resumen = new FedSi02ResumenVm
        {
            Ficha = Ficha,
            Titulo = Titulo,
            Anio = anio,
            Mes = mes,
            PeriodoTexto = $"{cultura.DateTimeFormat.GetMonthName(mes)} {anio}",
            MetaTexto = Meta
        };

        if (padronImp == null)
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };

        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var filtrarOrg = FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress);
        var codigosPermitidos = await FedOrgHelper.ObtenerCodigosRenipressAlcanceAsync(_context, idRed, idMicrored, idIpress);
        var mapaOrg = await FedOrgHelper.CargarMapaRenipressAsync(_context);

        var candidatos = await _context.FedPadronNinos.AsNoTracking()
            .Where(n => n.IdImportacion == padronImp.IdImportacion && n.EsDenominadorFed && n.FechaNacimiento != null)
            .Where(n => n.TipoSeguro == null || n.TipoSeguro == 0 || n.TipoSeguro == 1)
            .ToListAsync();

        if (filtrarOrg)
            candidatos = candidatos.Where(n => FedOrgHelper.PasaFiltroOrg(n, codigosPermitidos, true)).ToList();

        candidatos = candidatos
            .Where(n => n.FechaNacimiento != null && FedMc02HisHelper.EsDenominadorMc02(FedMc02HisHelper.EdadDias(n.FechaNacimiento.Value, finMes)))
            .ToList();

        var docs = candidatos
            .Where(c => !string.IsNullOrWhiteSpace(c.NumeroDocumento))
            .Select(c => c.NumeroDocumento!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var hisPorDoc = await FedHisDocumentLoader.CargarPorDocumentosAsync(
            _context, docs, finMes.AddYears(-1), finMes);

        var filasEval = new List<FedSi02FilaVm>();
        foreach (var n in candidatos)
        {
            if (n.FechaNacimiento == null || string.IsNullOrWhiteSpace(n.NumeroDocumento)) continue;
            var fnac = n.FechaNacimiento.Value;
            var edadRef = FedMc02HisHelper.EdadDias(fnac, finMes);

            hisPorDoc.TryGetValue(n.NumeroDocumento.Trim().ToUpperInvariant(), out var hisRows);
            var eventos = FedMc02HisHelper.MapearEventos(hisRows ?? [], fnac);
            var (microred, ipress) = FedOrgHelper.ResolverOrgPadron(n, mapaOrg);
            filasEval.Add(EvaluarNino(n, fnac, edadRef, eventos, microred, ipress));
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
            Items = items,
            Padron = new FedPadronResumenVm
            {
                IdImportacion = padronImp.IdImportacion,
                ArchivoNombre = padronImp.ArchivoNombre,
                TotalFilas = padronImp.TotalFilas,
                FilasDenominador = padronImp.FilasDenominador,
                FechaCarga = padronImp.FechaCarga,
                Activo = padronImp.Activo
            }
        };
    }

    private static FedSi02FilaVm EvaluarNino(
        FedPadronNino n, DateTime fnac, int edadRef, List<FedEventoHis> ev,
        string? microred, string? ipress)
    {
        var nombre = $"{n.ApellidoPaterno} {n.ApellidoMaterno} {n.Nombres}".Trim();
        var tipoDoc = n.TipoDocumentoResuelto == 1 ? "DNI" : "CNV";
        var tieneDni = n.TipoDocumentoResuelto == 1 && !string.IsNullOrWhiteSpace(n.Dni ?? n.NumeroDocumento);

        var penta2 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Penta, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max);
        var penta4 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Penta, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max);
        var penta6 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Penta, FedMc02HisHelper.M6Min, FedMc02HisHelper.M6Max);

        var polio2 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Polio, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max);
        var polio4 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Polio, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max);
        var polio6 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Polio, FedMc02HisHelper.M6Min, FedMc02HisHelper.M6Max);

        var neumo2 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Neumo, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max);
        var neumo4 = FedMc02HisHelper.PrimeraVacuna(ev, FedMc02HisHelper.Neumo, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max);

        var (rota1, rota2) = FedMc02HisHelper.RotavirusDosis(ev);
        var rotaOk = FedMc02HisHelper.RotavirusOk(ev);

        var sup4a5 = edadRef >= FedMc02HisHelper.M4SupMin
            ? FedMc02HisHelper.Suplementacion4a5M(ev, fnac)
            : true;
        var sup6a11 = FedMc02HisHelper.Suplementacion6a11M(ev, fnac, edadRef);
        var supDet = FedMc02HisHelper.DetalleSuplementacion6a11M(ev, fnac, edadRef);
        var hb6 = FedMc02HisHelper.PrimerHb6M(ev);

        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("PENTA-2M", "Pentavalente 1ra dosis (90722)", penta2 != null, fnac, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max, penta2?.Fecha, penta2?.ValorLab),
            FedCriterioHelper.Criterio("PENTA-4M", "Pentavalente 2da dosis", penta4 != null, fnac, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max, penta4?.Fecha, penta4?.ValorLab),
            FedCriterioHelper.Criterio("PENTA-6M", "Pentavalente 3ra dosis", penta6 != null, fnac, FedMc02HisHelper.M6Min, FedMc02HisHelper.M6Max, penta6?.Fecha, penta6?.ValorLab),
            FedCriterioHelper.Criterio("POLIO-2M", "Antipolio 1ra dosis (90713)", polio2 != null, fnac, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max, polio2?.Fecha, polio2?.ValorLab),
            FedCriterioHelper.Criterio("POLIO-4M", "Antipolio 2da dosis", polio4 != null, fnac, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max, polio4?.Fecha, polio4?.ValorLab),
            FedCriterioHelper.Criterio("POLIO-6M", "Antipolio 3ra dosis", polio6 != null, fnac, FedMc02HisHelper.M6Min, FedMc02HisHelper.M6Max, polio6?.Fecha, polio6?.ValorLab),
            FedCriterioHelper.Criterio("NEUMO-2M", "Neumococo 1ra dosis (90670)", neumo2 != null, fnac, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max, neumo2?.Fecha, neumo2?.ValorLab),
            FedCriterioHelper.Criterio("NEUMO-4M", "Neumococo 2da dosis", neumo4 != null, fnac, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max, neumo4?.Fecha, neumo4?.ValorLab),
            FedCriterioHelper.Criterio("ROTA-2M", "Rotavirus 1ra dosis (90681)", rota1 != null, fnac, FedMc02HisHelper.M2Min, FedMc02HisHelper.M2Max, rota1?.Fecha, rota1?.ValorLab),
            FedCriterioHelper.Criterio("ROTA-4M", "Rotavirus 2da dosis (≥28d)", rotaOk, fnac, FedMc02HisHelper.M4Min, FedMc02HisHelper.M4Max, rota2?.Fecha, rota2?.ValorLab),
        };

        if (edadRef >= FedMc02HisHelper.M4SupMin)
        {
            var supEv = FedMc02HisHelper.PrimeraSuplementacion4a5M(ev, fnac);
            var labTxt = supEv != null ? $"LAB {FedMc02HisHelper.EtiquetaLabCoquito(supEv)}" : null;
            criterios.Add(FedCriterioHelper.Criterio(
                "SUPL-4-5M",
                "99199.17 COQUITO — 1 entrega hierro 4-5M (LAB 1 o 2)",
                sup4a5, fnac, FedMc02HisHelper.M4SupMin, FedMc02HisHelper.M5SupMax,
                supEv?.Fecha, labTxt));
        }

        if (edadRef >= FedMc02HisHelper.M6Min)
        {
            var valor6 = $"99199.17:{supDet.Hierro} · 99199.19:{supDet.Micro}"
                + (supDet.Anemia ? " · anemia" : "");
            criterios.Add(FedCriterioHelper.CriterioSinVentana(
                "SUPL-6-11M",
                "99199.17 COQUITO ≥2 preventivo, o 99199.19 ≥6, o 99199.17 ≥3 tratamiento anemia",
                sup6a11, null, valor6,
                FormatearVentana(fnac, FedMc02HisHelper.M6Min, 364)));
        }

        criterios.Add(FedCriterioHelper.Criterio("HB-6M", "Dosaje hemoglobina 6 meses", hb6 != null, fnac, FedMc02HisHelper.M6Min, FedMc02HisHelper.M6Max, hb6?.Fecha, hb6?.Hemoglobina?.ToString("0.0")));
        criterios.Add(FedCriterioHelper.CriterioDni(fnac, tieneDni));

        var cumpleVacunas = criterios.Where(c => c.Codigo.StartsWith("PENTA") || c.Codigo.StartsWith("POLIO") || c.Codigo.StartsWith("NEUMO") || c.Codigo.StartsWith("ROTA")).All(c => c.Cumple);
        var cumple = tieneDni && cumpleVacunas && criterios.Where(c => c.Codigo.StartsWith("SUPL") || c.Codigo == "HB-6M").All(c => c.Cumple);

        var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
        return new FedSi02FilaVm
        {
            Microred = microred,
            Establecimiento = ipress ?? n.NombreEess,
            TipoDoc = tipoDoc,
            NumDoc = n.NumeroDocumento,
            NombreCompleto = nombre,
            FechaNacimiento = fnac.ToString("yyyy-MM-dd"),
            EdadDias = edadRef,
            Cumple = cumple,
            Criterios = criterios,
            DetalleCumplimiento = cumple ? "Cumple paquete MC-02.01" : $"Falta: {falta}"
        };
    }

    private static string FormatearVentana(DateTime fnac, int edadMin, int edadMax)
    {
        var d1 = fnac.AddDays(edadMin).ToString("dd/MM/yy");
        var d2 = fnac.AddDays(edadMax).ToString("dd/MM/yy");
        return $"{d1}–{d2}";
    }
}
