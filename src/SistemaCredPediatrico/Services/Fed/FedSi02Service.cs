using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.Fed;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;

namespace SistemaCredPediatrico.Services.Fed;

public interface IFedSi02Service
{
    Task<FedConveniosContextoVm> ObtenerContextoAsync();
    Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, string ficha, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano);
    Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, string ficha, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress);
}

public class FedSi02Service : IFedSi02Service
{
    private readonly DatabaseContext _context;
    private readonly IFedPadronImportService _padronService;

    private static readonly Dictionary<string, (string Titulo, string Meta)> Fichas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SI-02.01"] = ("CP: Suplementación 4M + Hb 6M (niños 6 meses)", "Meta 1ra Verif. 70% · 2da 73%"),
        ["SI-02.02"] = ("Prematuros/BPN 6M — hierro y Hb", "Meta 1ra Verif. 35% · 2da 41%"),
        ["SI-02.03"] = ("12 meses CON anemia — tratamiento hierro + Hb", "Meta 1ra Verif. 32% · 2da 42%"),
        ["SI-02.04"] = ("12 meses SIN anemia — suplementación + Hb", "Meta 1ra Verif. 66% · 2da 70%"),
    };

    public FedSi02Service(DatabaseContext context, IFedPadronImportService padronService)
    {
        _context = context;
        _padronService = padronService;
    }

    public async Task<FedConveniosContextoVm> ObtenerContextoAsync()
    {
        var padrones = await _padronService.ListarImportacionesAsync();
        var activo = padrones.FirstOrDefault(p => p.Activo);
        var hoy = DateTime.Today;
        return new FedConveniosContextoVm
        {
            Padrones = padrones,
            PadronActivoId = activo?.IdImportacion,
            AnioDefault = hoy.Year,
            MesDefault = hoy.Month,
            FichasSi02 = Fichas.Select(kv => new FedFichaVm
            {
                Codigo = kv.Key,
                Titulo = kv.Value.Titulo,
                Meta = kv.Value.Meta
            }).ToList(),
            FichaMc03 = new FedFichaVm
            {
                Codigo = "MC-03.01",
                Titulo = "Paquete RN: BCG + HvB + 3 CRED + tamizaje neonatal",
                Meta = "RN 29 días en el mes · SIS/Sin seguro · verificación Nov-2026"
            },
            FichaMc02 = new FedFichaVm
            {
                Codigo = "MC-02.01",
                Titulo = "Paquete infantil <12M: vacunas + hierro + Hb 6M + DNI",
                Meta = "Verificación Nov-2026 · quintiles 1-2 · SIS/Sin seguro"
            },
            FichaMc01 = new FedFichaVm
            {
                Codigo = "MC-01.01",
                Titulo = "Paquete integrado de servicios — gestante (parto institucional)",
                Meta = "Verif. Sep–Nov 2026 · ≥ meta regional 2/3 meses · ref. ~41.5%"
            },
            FichasMc01 =
            [
                new FedFichaVm
                {
                    Codigo = "MC-01.01",
                    Titulo = "Departamental — parto institucional del departamento",
                    Meta = "MOQ/TAC/TUMB y demás GR · ref. ~41%"
                },
                new FedFichaVm
                {
                    Codigo = "MC-01.01",
                    Titulo = "Q1-Q2 — quintiles 1 y 2 de pobreza departamental",
                    Meta = "Procedencia distrito Q1/Q2 · ref. ~41.5%"
                }
            ],
            FichasSi01 = FedSi01HisHelper.Fichas.Select(kv => new FedFichaVm
            {
                Codigo = kv.Key,
                Titulo = kv.Value.Titulo,
                Meta = kv.Value.Meta
            }).ToList(),
            FichasSi03 = FedSi03HisHelper.Fichas.Select(kv => new FedFichaVm
            {
                Codigo = kv.Key,
                Titulo = kv.Value.Titulo,
                Meta = kv.Value.Meta
            }).ToList(),
            FichasVi01 = FedVi01HisHelper.Fichas.Select(kv => new FedFichaVm
            {
                Codigo = kv.Key,
                Titulo = kv.Value.Titulo,
                Meta = kv.Value.Meta
            }).ToList(),
            MostrarFiltrosOrg = true
        };
    }

    public Task<FedSi02PaginaVm> EvaluarAsync(
        HisAlcance alcance, string ficha, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano) =>
        EvaluarInternoAsync(alcance, ficha, anio, mes, idPadron, filtroMicrored, filtroIpress, pagina, tamano);

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance, string ficha, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress)
    {
        var data = await EvaluarInternoAsync(
            alcance, ficha, anio, mes, idPadron, filtroMicrored, filtroIpress, 1, int.MaxValue, sinPaginacion: true);

        using var wb = new XLWorkbook();
        var hoja = wb.Worksheets.Add(ficha.Replace(".", "-"));
        var res = data.Resumen;

        hoja.Cell(1, 1).Value = res.Titulo;
        hoja.Cell(2, 1).Value = $"Periodo: {res.PeriodoTexto}";
        hoja.Cell(3, 1).Value = $"Denominador: {res.Denominador}  Numerador: {res.Numerador}  Avance: {res.Porcentaje}%";

        var headers = new[]
        {
            "Microred", "IPRESS", "Tipo doc", "N° documento", "Niño", "F. nacimiento",
            "Edad (días)", "Cumple", "Detalle", "Criterios pendientes"
        };
        const int hdrRow = 5;
        for (var c = 0; c < headers.Length; c++)
        {
            hoja.Cell(hdrRow, c + 1).Value = headers[c];
            hoja.Cell(hdrRow, c + 1).Style.Font.Bold = true;
            hoja.Cell(hdrRow, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");
        }

        var row = hdrRow + 1;
        foreach (var f in data.Items)
        {
            hoja.Cell(row, 1).Value = f.Microred ?? "";
            hoja.Cell(row, 2).Value = f.Establecimiento ?? "";
            hoja.Cell(row, 3).Value = f.TipoDoc;
            hoja.Cell(row, 4).Value = f.NumDoc ?? "";
            hoja.Cell(row, 5).Value = f.NombreCompleto;
            hoja.Cell(row, 6).Value = f.FechaNacimiento ?? "";
            hoja.Cell(row, 7).Value = f.EdadDias;
            hoja.Cell(row, 8).Value = f.Cumple ? "Sí" : "No";
            hoja.Cell(row, 9).Value = f.DetalleCumplimiento ?? "";
            hoja.Cell(row, 10).Value = string.Join("; ", f.Criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
            row++;
        }

        hoja.Columns().AdjustToContents(1, Math.Min(row, 200));
        hoja.SheetView.FreezeRows(hdrRow);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<FedSi02PaginaVm> EvaluarInternoAsync(
        HisAlcance alcance, string ficha, int anio, int mes, int? idPadron,
        int? filtroMicrored, int? filtroIpress, int pagina, int tamano, bool sinPaginacion = false)
    {
        ficha = ficha.Trim().ToUpperInvariant();
        if (!Fichas.TryGetValue(ficha, out _))
            ficha = "SI-02.01";

        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? int.MaxValue : Math.Clamp(tamano, 10, 200);

        var padronImp = idPadron.HasValue
            ? await _context.FedPadronImportaciones.AsNoTracking().FirstOrDefaultAsync(p => p.IdImportacion == idPadron)
            : await _padronService.ObtenerActivoAsync();

        var finMes = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
        var cultura = CultureInfo.GetCultureInfo("es-PE");

        var resumen = new FedSi02ResumenVm
        {
            Ficha = ficha,
            Titulo = Fichas[ficha].Titulo,
            Anio = anio,
            Mes = mes,
            PeriodoTexto = $"{cultura.DateTimeFormat.GetMonthName(mes)} {anio}",
            MetaTexto = Fichas[ficha].Meta
        };

        if (padronImp == null)
        {
            return new FedSi02PaginaVm { Resumen = resumen, Pagina = pagina, Tamano = tamano };
        }

        var (idRed, idMicrored, idIpress) = FedOrgHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);
        var filtrarOrg = FedOrgHelper.TieneAlcanceRestrictivo(idRed, idMicrored, idIpress);
        var codigosPermitidos = await FedOrgHelper.ObtenerCodigosRenipressAlcanceAsync(_context, idRed, idMicrored, idIpress);
        var mapaOrg = await FedOrgHelper.CargarMapaRenipressAsync(_context);

        var candidatos = await _context.FedPadronNinos.AsNoTracking()
            .Where(n => n.IdImportacion == padronImp.IdImportacion && n.EsDenominadorFed && n.FechaNacimiento != null)
            .ToListAsync();

        if (filtrarOrg)
            candidatos = candidatos.Where(n => FedOrgHelper.PasaFiltroOrg(n, codigosPermitidos, true)).ToList();

        var filasEval = new List<FedSi02FilaVm>();
        var docs = candidatos
            .Where(c => !string.IsNullOrWhiteSpace(c.NumeroDocumento))
            .Select(c => c.NumeroDocumento!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var hisPorDoc = await FedHisDocumentLoader.CargarPorDocumentosAsync(
            _context, docs, finMes.AddYears(-2), finMes);

        foreach (var n in candidatos)
        {
            if (n.FechaNacimiento == null || string.IsNullOrWhiteSpace(n.NumeroDocumento)) continue;
            var fnac = n.FechaNacimiento.Value;
            var edadRef = FedSi02HisHelper.EdadDias(fnac, finMes);
            if (!EsDenominadorFicha(ficha, edadRef)) continue;

            hisPorDoc.TryGetValue(n.NumeroDocumento.Trim().ToUpperInvariant(), out var hisRows);
            var eventos = FedSi02HisHelper.MapearEventos(hisRows ?? [], fnac);
            var (microred, ipress) = FedOrgHelper.ResolverOrgPadron(n, mapaOrg);
            var fila = EvaluarNino(ficha, n, fnac, edadRef, eventos, microred, ipress);
            filasEval.Add(fila);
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

    private static bool EsDenominadorFicha(string ficha, int edadDiasRef) => ficha switch
    {
        "SI-02.01" or "SI-02.02" => FedSi02HisHelper.EnVentana6M(edadDiasRef),
        "SI-02.03" or "SI-02.04" => FedSi02HisHelper.EnVentana12M29(edadDiasRef),
        _ => false
    };

    private static FedSi02FilaVm EvaluarNino(
        string ficha, FedPadronNino n, DateTime fnac, int edadRef, List<FedEventoHis> ev,
        string? microred, string? ipress)
    {
        var nombre = $"{n.ApellidoPaterno} {n.ApellidoMaterno} {n.Nombres}".Trim();
        var tipoDoc = n.TipoDocumentoResuelto == 1 ? "DNI" : "CNV";
        var fila = new FedSi02FilaVm
        {
            Microred = microred,
            Establecimiento = ipress ?? n.NombreEess,
            TipoDoc = tipoDoc,
            NumDoc = n.NumeroDocumento,
            NombreCompleto = nombre,
            FechaNacimiento = fnac.ToString("yyyy-MM-dd"),
            EdadDias = edadRef
        };

        var (cumple, criterios, detalle) = ficha switch
        {
            "SI-02.01" => EvaluarSi0201(ev, fnac),
            "SI-02.02" => EvaluarSi0202(ev, fnac),
            "SI-02.03" => EvaluarSi0203(ev, fnac),
            "SI-02.04" => EvaluarSi0204(ev, fnac),
            _ => (false, new List<FedSi02CriterioVm>(), "")
        };

        fila.Cumple = cumple;
        fila.Criterios = criterios;
        fila.DetalleCumplimiento = detalle;
        return fila;
    }

    private static (bool, List<FedSi02CriterioVm>, string) EvaluarSi0201(List<FedEventoHis> ev, DateTime fnac)
    {
        var supl4 = FedSi02HisHelper.PrimerSuple(ev, 105, 135);
        var hb6 = FedSi02HisHelper.PrimerHb(ev, 180, 239);
        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("SUPL-4M", "Suplementación hierro ~4 meses (99199.17)", supl4 != null, fnac, 105, 135, supl4?.Fecha, supl4?.ValorLab),
            FedCriterioHelper.Criterio("HB-6M", "Dosaje hemoglobina ~6 meses (85018/85031)", hb6 != null, fnac, 180, 239, hb6?.Fecha, hb6?.Hemoglobina?.ToString("0.0"))
        };
        var cumple = supl4 != null && hb6 != null;
        var falta = string.Join(", ", criterios.Where(c => !c.Cumple).Select(c => c.Codigo));
        return (cumple, criterios, cumple ? "Cumple CP SI-02.01" : $"Falta: {falta}");
    }

    private static (bool, List<FedSi02CriterioVm>, string) EvaluarSi0202(List<FedEventoHis> ev, DateTime fnac)
    {
        var hb30 = FedSi02HisHelper.PrimerHb(ev, 25, 40);
        var supl30 = FedSi02HisHelper.PrimerSuple(ev, 25, 40);
        var supl34 = FedSi02HisHelper.PrimerSuple(ev, 85, 135);
        var hb3m = FedSi02HisHelper.PrimerHb(ev, 80, 120);
        var hb6 = FedSi02HisHelper.PrimerHb(ev, 180, 239);
        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("HB-30D", "Hb ~30 días", hb30 != null, fnac, 25, 40, hb30?.Fecha, hb30?.Hemoglobina?.ToString("0.0")),
            FedCriterioHelper.Criterio("SUPL-30D", "Hierro ~30 días", supl30 != null, fnac, 25, 40, supl30?.Fecha, supl30?.ValorLab),
            FedCriterioHelper.Criterio("SUPL-3-4M", "Hierro 3-4 meses", supl34 != null, fnac, 85, 135, supl34?.Fecha, supl34?.ValorLab),
            FedCriterioHelper.Criterio("HB-3M", "Hb ~3 meses post suplementación", hb3m != null, fnac, 80, 120, hb3m?.Fecha, hb3m?.Hemoglobina?.ToString("0.0")),
            FedCriterioHelper.Criterio("HB-6M", "Hb ~6 meses", hb6 != null, fnac, 180, 239, hb6?.Fecha, hb6?.Hemoglobina?.ToString("0.0"))
        };
        var cumple = criterios.All(c => c.Cumple);
        return (cumple, criterios, cumple ? "Cumple SI-02.02" : "Revisar entregas Hb/hierro prematuro-BPN");
    }

    private static (bool, List<FedSi02CriterioVm>, string) EvaluarSi0203(List<FedEventoHis> ev, DateTime fnac)
    {
        var hb6 = FedSi02HisHelper.PrimerHb(ev, 180, 239);
        var anemia6 = FedSi02HisHelper.TieneAnemiaEntre(ev, 180, 239);
        var suplCount = FedSi02HisHelper.ContarSuple(ev, 180, 500);
        var hbPost = FedSi02HisHelper.ContarHb(ev, 210, 500);
        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("HB-6M-D", "Hb 6M (denominador)", hb6 != null, fnac, 180, 239, hb6?.Fecha, hb6?.Hemoglobina?.ToString("0.0")),
            FedCriterioHelper.CriterioSinVentana("ANEMIA-6M", "Dx anemia D509/D649 ~6M", anemia6, hb6?.Fecha, null, fnac.AddDays(180).ToString("dd/MM/yy") + "–" + fnac.AddDays(239).ToString("dd/MM/yy")),
            FedCriterioHelper.CriterioSinVentana("SUPL-3+", "≥3 entregas hierro tratamiento", suplCount >= 3, null, suplCount.ToString(), "Post 6M"),
            FedCriterioHelper.CriterioSinVentana("HB-4+", "≥4 dosajes Hb control post tratamiento", hbPost >= 4, null, hbPost.ToString(), "Post 6M")
        };
        if (!anemia6)
            return (false, criterios, "No califica denominador SI-02.03 (sin anemia 6M en HIS)");
        var cumple = suplCount >= 3 && hbPost >= 4;
        return (cumple, criterios, cumple ? "Cumple SI-02.03" : "Faltan entregas hierro o dosajes Hb");
    }

    private static (bool, List<FedSi02CriterioVm>, string) EvaluarSi0204(List<FedEventoHis> ev, DateTime fnac)
    {
        var hb6 = FedSi02HisHelper.PrimerHb(ev, 180, 239);
        var anemia6 = FedSi02HisHelper.TieneAnemiaEntre(ev, 180, 239);
        var anemia210_364 = FedSi02HisHelper.TieneAnemiaEntre(ev, 210, 364);
        var supl6 = FedSi02HisHelper.PrimerSuple(ev, 180, 239);
        var suplCount = FedSi02HisHelper.ContarSuple(ev, 180, 500);
        var hb85_119 = FedSi02HisHelper.PrimerHb(ev, 85, 119);
        var hb170_209 = FedSi02HisHelper.PrimerHb(ev, 170, 209);
        var criterios = new List<FedSi02CriterioVm>
        {
            FedCriterioHelper.Criterio("HB-6M-D", "Hb 6M (denominador)", hb6 != null, fnac, 180, 239, hb6?.Fecha, hb6?.Hemoglobina?.ToString("0.0")),
            FedCriterioHelper.CriterioSinVentana("SIN-ANEMIA-6M", "Sin anemia 6M", !anemia6, hb6?.Fecha, null),
            FedCriterioHelper.Criterio("SUPL-INICIO", "Inicio suplementación ~6M", supl6 != null, fnac, 180, 239, supl6?.Fecha, supl6?.ValorLab),
            FedCriterioHelper.CriterioSinVentana("SUPL-2+", "≥2 entregas hierro preventivo", suplCount >= 2, null, suplCount.ToString(), "6–12M"),
            FedCriterioHelper.Criterio("HB-9M", "Hb 85-119 días post 1ra suplementación", hb85_119 != null, fnac, supl6 != null ? supl6.EdadDias + 85 : 265, supl6 != null ? supl6.EdadDias + 119 : 299, hb85_119?.Fecha, hb85_119?.Hemoglobina?.ToString("0.0")),
            FedCriterioHelper.Criterio("HB-12M", "Hb 170-209 días post 1ra suplementación", hb170_209 != null, fnac, supl6 != null ? supl6.EdadDias + 170 : 350, supl6 != null ? supl6.EdadDias + 209 : 389, hb170_209?.Fecha, hb170_209?.Hemoglobina?.ToString("0.0"))
        };
        if (anemia6 || anemia210_364)
            return (false, criterios, "Excluido: anemia registrada (SI-02.04 sin anemia)");
        var cumple = suplCount >= 2 && hb85_119 != null && hb170_209 != null;
        return (cumple, criterios, cumple ? "Cumple SI-02.04" : "Faltan suplementación o dosajes Hb");
    }
}
