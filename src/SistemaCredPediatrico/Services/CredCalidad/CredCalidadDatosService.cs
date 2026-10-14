using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Caching.Memory;

using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;

using SistemaCredPediatrico.Models.ViewModels;

using SistemaCredPediatrico.Respositories.Abstract;



namespace SistemaCredPediatrico.Services.CredCalidad;



public class CredCalidadDatosService : ICredCalidadDatosService

{

    private const int MaxFilasMes = 120_000;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(8);



    private readonly DatabaseContext _context;

    private readonly IMemoryCache _cache;



    public CredCalidadDatosService(DatabaseContext context, IMemoryCache cache)

    {

        _context = context;

        _cache = cache;

    }



    public async Task<CalidadDatosContextoVm> ObtenerContextoAsync(

        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)

    {

        var hoy = DateTime.Today;

        var nominalQuery = await HisNominalAlcanceHelper.FiltrarNominalAsync(
            _context, _context.HisNominalStaging.AsNoTracking(), alcance, filtroMicrored, filtroIpress);

        if (alcance.UsaWorkspace && !await nominalQuery.AnyAsync())
            return new CalidadDatosContextoVm { Rol = alcance.Rol ?? "", AlcanceTexto = HisNominalAlcanceHelper.TextoAlcance(alcance, filtroMicrored, filtroIpress) };

        var meses = await nominalQuery

            .GroupBy(n => new { n.Anio, n.Mes })

            .Select(g => new { g.Key.Anio, g.Key.Mes, Filas = g.Count() })

            .OrderByDescending(x => x.Anio).ThenByDescending(x => x.Mes)

            .Take(24)

            .ToListAsync();



        return new CalidadDatosContextoVm

        {

            AnioDefault = meses.FirstOrDefault()?.Anio ?? hoy.Year,

            MesDefault = meses.FirstOrDefault()?.Mes ?? hoy.Month,

            Rol = alcance.Rol ?? "",

            AlcanceTexto = HisNominalAlcanceHelper.TextoAlcance(alcance, filtroMicrored, filtroIpress),

            MesesDisponibles = meses.Select(m => new CalidadMesDisponibleVm

            {

                Anio = m.Anio,

                Mes = m.Mes,

                PeriodoTexto = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m.Mes)} {m.Anio}",

                FilasNominal = m.Filas

            }).ToList()

        };

    }



    public Task<CalidadAnalisisVm> AnalizarAsync(

        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,

        int pagina, int tamano, int? filtroMicrored, int? filtroIpress) =>

        AnalizarInternoAsync(alcance, anio, mes, categoria, busqueda, pagina, tamano, filtroMicrored, filtroIpress);



    public async Task<CalidadResumenVm> ObtenerResumenAsync(

        HisAlcance alcance, int anio, int mes, int? filtroMicrored, int? filtroIpress)

    {

        var r = await AnalizarInternoAsync(alcance, anio, mes, null, null, 1, 40, filtroMicrored, filtroIpress);

        return r.Resumen;

    }



    public async Task<Dictionary<long, List<RegistroCoquitoObservacionVm>>> ObservacionesPorCitasAsync(

        int? idRed, int? idMicrored, int? idIpress, int anio, int mes, IEnumerable<long> idCitas)

    {

        var ids = idCitas.Where(id => id > 0).Distinct().ToHashSet();

        if (ids.Count == 0)

            return new Dictionary<long, List<RegistroCoquitoObservacionVm>>();



        var alcanceOrg = new HisAlcance
        {
            Rol = "Enterprise",
            IdRed = idRed,
            IdMicrored = idMicrored,
            IdIpress = idIpress
        };

        var cached = await ObtenerCacheEntryPorAlcanceAsync(
            alcanceOrg, idRed, idMicrored, idIpress, null, null, anio, mes);



        return cached.Observaciones

            .Where(o => ids.Contains(o.IdCita))

            .GroupBy(o => o.IdCita)

            .ToDictionary(

                g => g.Key,

                g => g.Select(o => new RegistroCoquitoObservacionVm

                {

                    CodigoError = o.CodigoError,

                    Categoria = o.Categoria,

                    CategoriaLabel = CredCalidadReglasEngine.LabelCategoria(o.Categoria),

                    Mensaje = o.Mensaje,

                    EsperadoCoquito = o.EsperadoCoquito,

                    Dx = o.Dx,

                    Lab = o.Lab

                }).ToList());

    }



    public async Task<CalidadObservacionesPaginaVm> ListarObservacionesAsync(

        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,

        int pagina, int tamano, int? filtroMicrored, int? filtroIpress)

    {

        var r = await AnalizarInternoAsync(alcance, anio, mes, categoria, busqueda, pagina, tamano, filtroMicrored, filtroIpress);

        return r.Observaciones;

    }



    public async Task<byte[]> GenerarExcelAsync(

        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,

        int? filtroMicrored, int? filtroIpress)

    {

        var cached = await ObtenerCacheEntryAsync(alcance, anio, mes, filtroMicrored, filtroIpress);

        var filtradas = FiltrarObservaciones(cached.Observaciones, categoria, busqueda);

        using var wb = new XLWorkbook();

        var hoja = wb.Worksheets.Add("Calidad datos");

        var headers = new[]

        {

            "Observación", "Código error", "COQUITO / esperado", "Lot-P-R", "Paciente", "DNI",

            "DX", "LAB", "Edad", "IPRESS", "Microred", "Fecha atención", "Personal", "Id cita"

        };

        for (var c = 0; c < headers.Length; c++)

        {

            hoja.Cell(1, c + 1).Value = headers[c];

            hoja.Cell(1, c + 1).Style.Font.Bold = true;

            hoja.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e8f1f7");

        }



        var row = 2;

        string? claveEsperadoPrev = null;

        foreach (var o in filtradas)

        {

            hoja.Cell(row, 1).Value = o.Mensaje;

            hoja.Cell(row, 2).Value = o.CodigoError;

            var claveEsperado = $"{o.Dni}|{o.IdCita}|{o.EsperadoCoquito}";

            var mostrarEsperado = o.EsperadoCoquito ?? "";

            if (!string.IsNullOrEmpty(mostrarEsperado) &&

                string.Equals(claveEsperado, claveEsperadoPrev, StringComparison.OrdinalIgnoreCase))

            {

                mostrarEsperado = "";

            }

            else if (!string.IsNullOrEmpty(mostrarEsperado))

            {

                claveEsperadoPrev = claveEsperado;

            }

            hoja.Cell(row, 3).Value = mostrarEsperado;

            hoja.Cell(row, 4).Value = o.Trazabilidad ?? "";

            hoja.Cell(row, 5).Value = o.Paciente ?? "";

            hoja.Cell(row, 6).Value = o.Dni ?? "";

            hoja.Cell(row, 7).Value = o.Dx ?? "";

            hoja.Cell(row, 8).Value = o.Lab ?? "";

            hoja.Cell(row, 9).Value = o.EdadTexto ?? "";

            hoja.Cell(row, 10).Value = o.Establecimiento ?? "";

            hoja.Cell(row, 11).Value = o.Microred ?? "";

            hoja.Cell(row, 12).Value = o.FechaAtencion ?? "";

            hoja.Cell(row, 13).Value = o.Personal ?? "";

            hoja.Cell(row, 14).Value = o.IdCita;

            row++;

        }



        hoja.Columns().AdjustToContents(1, Math.Min(row, 150));

        hoja.SheetView.FreezeRows(1);



        using var ms = new MemoryStream();

        wb.SaveAs(ms);

        return ms.ToArray();

    }



    private async Task<CalidadCacheEntry> ObtenerCacheEntryAsync(

        HisAlcance alcance, int anio, int mes, int? filtroMicrored, int? filtroIpress)

    {

        var (idRed, idMicrored, idIpress) = HisNominalAlcanceHelper.ResolverFiltros(alcance, filtroMicrored, filtroIpress);

        return await ObtenerCacheEntryPorAlcanceAsync(alcance, idRed, idMicrored, idIpress, filtroMicrored, filtroIpress, anio, mes);

    }



    private async Task<CalidadCacheEntry> ObtenerCacheEntryPorAlcanceAsync(

        HisAlcance alcance, int? idRed, int? idMicrored, int? idIpress,
        int? filtroMicrored, int? filtroIpress, int anio, int mes)

    {

        var cacheKey = $"calidad-v15:{alcance.IdWorkspace}:{idRed}:{idMicrored}:{idIpress}:{anio}:{mes}";



        return await _cache.GetOrCreateAsync(cacheKey, async entry =>

        {

            entry.AbsoluteExpirationRelativeToNow = CacheTtl;

            entry.Size = 8;

            var ds = await ConstruirDatasetAsync(alcance, filtroMicrored, filtroIpress, anio, mes);

            var obs = CredCalidadReglasEngine.Evaluar(ds);

            return new CalidadCacheEntry(ds, obs);

        }) ?? new CalidadCacheEntry(new CalidadDataset(new List<CalidadFila>()), new List<CalidadObservacionVm>());

    }



    private async Task<CalidadAnalisisVm> AnalizarInternoAsync(

        HisAlcance alcance, int anio, int mes, string? categoria, string? busqueda,

        int pagina, int tamano, int? filtroMicrored, int? filtroIpress)

    {

        pagina = Math.Max(1, pagina);

        tamano = Math.Clamp(tamano, 10, 100);



        var cached = await ObtenerCacheEntryAsync(alcance, anio, mes, filtroMicrored, filtroIpress);



        var filtradas = FiltrarObservaciones(cached.Observaciones, categoria, busqueda);

        var resumen = ArmarResumen(anio, mes, cached.Dataset, cached.Observaciones);



        return new CalidadAnalisisVm

        {

            Resumen = resumen,

            Observaciones = new CalidadObservacionesPaginaVm

            {

                Total = filtradas.Count,

                Pagina = pagina,

                Tamano = tamano,

                Items = filtradas

                    .Skip((pagina - 1) * tamano)

                    .Take(tamano)

                    .ToList()

            }

        };

    }



    private static List<CalidadObservacionVm> FiltrarObservaciones(

        List<CalidadObservacionVm> obs, string? categoria, string? busqueda)

    {

        IEnumerable<CalidadObservacionVm> q = obs;

        if (!string.IsNullOrWhiteSpace(categoria))

            q = q.Where(o => o.Categoria == categoria);

        if (!string.IsNullOrWhiteSpace(busqueda))

        {

            var b = busqueda.Trim();

            q = q.Where(o =>

                (o.Dni?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||

                (o.Paciente?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||

                o.Mensaje.Contains(b, StringComparison.OrdinalIgnoreCase) ||

                (o.Establecimiento?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||

                (o.CodigoLote?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||

                (o.Trazabilidad?.Contains(b, StringComparison.OrdinalIgnoreCase) ?? false) ||

                o.Pagina.ToString().Contains(b) ||

                o.Registro.ToString().Contains(b));

        }

        return q

            .OrderBy(o => o.Microred)

            .ThenBy(o => o.Establecimiento)

            .ThenBy(o => o.Dni)

            .ThenBy(o => o.Dx)

            .ToList();

    }



    private static CalidadResumenVm ArmarResumen(

        int anio, int mes, CalidadDataset ds, List<CalidadObservacionVm> obs) => new()

    {

        Anio = anio,

        Mes = mes,

        PeriodoTexto = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(mes)} {anio}",

        TotalFilasNominal = ds.Filas.Count,

        TotalObservaciones = obs.Count,

        TotalCitas = ds.PorCita.Count,

        PorCategoria = obs.GroupBy(o => o.Categoria)

            .Select(g => new CalidadResumenCategoriaVm

            {

                Categoria = g.Key,

                CategoriaLabel = CredCalidadReglasEngine.LabelCategoria(g.Key),

                Cantidad = g.Count()

            })

            .OrderByDescending(x => x.Cantidad)

            .ToList()

    };



    private async Task<CalidadDataset> ConstruirDatasetAsync(

        HisAlcance alcance, int? filtroMicrored, int? filtroIpress, int anio, int mes)

    {

        var nominalQuery = _context.HisNominalStaging

            .AsNoTracking()

            .Where(n => n.Anio == anio && n.Mes == mes);

        nominalQuery = await HisNominalAlcanceHelper.FiltrarNominalAsync(
            _context, nominalQuery, alcance, filtroMicrored, filtroIpress);



        var nominal = await nominalQuery.Take(MaxFilasMes).ToListAsync();

        if (nominal.Count == 0)

            return new CalidadDataset(new List<CalidadFila>());



        var pacienteIds = nominal.Select(n => n.IdPacienteHis).Distinct().ToList();

        var personalIds = nominal.Select(n => n.IdPersonalHis).Where(id => id > 0).Distinct().ToList();

        var registradorIds = nominal.Select(n => n.IdRegistradorHis).Where(id => id > 0).Distinct().ToList();

        var estEnNominal = nominal.Select(n => n.IdEstablecimiento).Distinct().ToList();



        var pacMap = await CargarPacientesMapAsync(pacienteIds);

        var persMap = await CargarPersonalMapAsync(personalIds);

        var regMap = await CargarRegistradoresMapAsync(registradorIds);

        var estMap = await CargarEstablecimientosMapAsync(estEnNominal);

        var tiposDoc = await _context.TiposDocumento.AsNoTracking()

            .ToDictionaryAsync(t => t.IdTipoDocumento, t => t.AbrevTipoDoc);



        var filas = new List<CalidadFila>(nominal.Count);

        const int filasPorPagina = 5000;

        var trazabilidad = nominal

            .GroupBy(n => n.IdImportacion)

            .SelectMany(g => g.OrderBy(n => n.Id).Select((n, idx) =>

            {

                var filaNum = idx + 1;

                return (n, Pagina: (filaNum - 1) / filasPorPagina + 1, Registro: (filaNum - 1) % filasPorPagina + 1);

            }))

            .ToDictionary(x => x.n.Id, x => (x.Pagina, x.Registro));



        foreach (var n in nominal)

        {

            trazabilidad.TryGetValue(n.Id, out var trz);

            estMap.TryGetValue(n.IdEstablecimiento, out var estInfo);

            pacMap.TryGetValue(n.IdPacienteHis, out var pac);

            persMap.TryGetValue(n.IdPersonalHis, out var pers);

            regMap.TryGetValue(n.IdRegistradorHis, out var reg);

            var tr = CoquitoTrazabilidadHelper.Resolver(
                n.CodigoLote, n.NumeroPagina, n.NumeroRegistro,
                n.IdImportacion, n.IdCorrelativo, trz.Pagina, trz.Registro);

            if (!CoquitoEdadDiagnostico.EsPacientePediatricoAuditable(
                    pac?.FechaNacimiento, n.FechaAtencion, n.EdadReg, n.TipoEdad, n.CondicionGestante))
                continue;

            filas.Add(new CalidadFila

            {

                IdCita = n.IdCita,

                Microred = estInfo?.Microred,

                Establecimiento = estInfo?.Nombre,

                TipoDoc = pac != null && tiposDoc.TryGetValue(pac.IdTipoDocumento, out var td) ? td : null,

                Dni = pac?.NumeroDocumento,

                Paciente = pac == null ? null : TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres),

                FechaNacimiento = pac?.FechaNacimiento ?? DateTime.Today,

                HistoriaClinica = pac?.HistoriaClinica,

                Genero = pac?.Genero,

                EdadReg = n.EdadReg,

                TipoEdad = n.TipoEdad,

                EdadAnio = n.AnioActualPaciente,

                EdadMes = n.MesActualPaciente,

                EdadDia = n.DiaActualPaciente,

                FechaAtencion = n.FechaAtencion,

                Dx = n.CodigoItem,

                Lab = n.ValorLab,

                Tdx = n.TipoDiagnostico,

                IdCorrelativo = n.IdCorrelativo,

                IdImportacion = n.IdImportacion,

                CodigoLote = tr.Lote,
                Pagina = tr.Pagina,
                Registro = tr.Registro,

                CondicionGestante = n.CondicionGestante,

                Peso = n.Peso,

                Talla = n.Talla,

                Hemoglobina = n.Hemoglobina,

                Personal = pers,

                Registrador = reg,

                IdIpress = estInfo?.IdIpress,

                IdMicrored = estInfo?.IdMicrored,

                IdRed = estInfo?.IdRed

            });

        }



        return new CalidadDataset(filas);

    }



    private async Task<HashSet<int>> ObtenerEstablecimientosAlcanceAsync(

        int? idRed, int? idMicrored, int? idIpress)

    {

        if (!idRed.HasValue && !idMicrored.HasValue && !idIpress.HasValue)

            return new HashSet<int>();



        var ipressQuery = _context.IpressList.AsNoTracking().Where(i => i.Activo);

        if (idIpress.HasValue)

            ipressQuery = ipressQuery.Where(i => i.IdIpress == idIpress);

        else if (idMicrored.HasValue)

            ipressQuery = ipressQuery.Where(i => i.IdMicrored == idMicrored);

        else if (idRed.HasValue)

            ipressQuery = ipressQuery.Where(i => i.Microred != null && i.Microred.IdRed == idRed);



        var ipressIds = await ipressQuery.Select(i => i.IdIpress).ToListAsync();

        if (ipressIds.Count == 0)

            return new HashSet<int>();



        var estIds = await _context.HisEstablecimientos.AsNoTracking()

            .Where(e => e.IdIpress != null && ipressIds.Contains(e.IdIpress.Value))

            .Select(e => e.IdEstablecimientoHis)

            .ToListAsync();



        return estIds.ToHashSet();

    }



    private async Task<Dictionary<long, HisPacienteStaging>> CargarPacientesMapAsync(List<long> ids)

    {

        var map = new Dictionary<long, HisPacienteStaging>();

        foreach (var lote in ids.Chunk(1500))

        {

            var rows = await _context.HisPacientesStaging.AsNoTracking()

                .Where(p => lote.Contains(p.IdPacienteHis))

                .ToListAsync();

            foreach (var g in rows.GroupBy(p => p.IdPacienteHis))

                map.TryAdd(g.Key, g.First());

        }

        return map;

    }



    private async Task<Dictionary<long, string>> CargarPersonalMapAsync(List<long> ids)

    {

        var map = new Dictionary<long, string>();

        foreach (var lote in ids.Chunk(1500))

        {

            var rows = await _context.HisPersonalStaging.AsNoTracking()

                .Where(p => lote.Contains(p.IdPersonalHis))

                .ToListAsync();

            foreach (var g in rows.GroupBy(p => p.IdPersonalHis))

            {

                var p = g.First();

                map.TryAdd(g.Key, TextSanitizer.Persona(p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres));

            }

        }

        return map;

    }



    private async Task<Dictionary<long, string>> CargarRegistradoresMapAsync(List<long> ids)

    {

        var map = new Dictionary<long, string>();

        foreach (var lote in ids.Chunk(1500))

        {

            var rows = await _context.HisRegistradoresStaging.AsNoTracking()

                .Where(r => lote.Contains(r.IdRegistradorHis))

                .ToListAsync();

            foreach (var g in rows.GroupBy(r => r.IdRegistradorHis))

            {

                var r = g.First();

                map.TryAdd(g.Key, TextSanitizer.Persona(r.ApellidoPaterno, r.ApellidoMaterno, r.Nombres));

            }

        }

        return map;

    }



    private sealed record EstInfo(string? Nombre, string? Microred, int? IdIpress, int? IdMicrored, int? IdRed);



    private async Task<Dictionary<int, EstInfo>> CargarEstablecimientosMapAsync(List<int> ids)

    {

        var map = new Dictionary<int, EstInfo>();

        foreach (var lote in ids.Chunk(1500))

        {

            var rows = await _context.HisEstablecimientos.AsNoTracking()

                .Where(e => lote.Contains(e.IdEstablecimientoHis))

                .Select(e => new

                {

                    e.IdEstablecimientoHis,

                    e.Nombre,

                    Microred = e.MicroRed ?? e.Ipress!.Microred!.Nombre,

                    e.IdIpress,

                    IdMicrored = e.Ipress != null ? e.Ipress.IdMicrored : (int?)null,

                    IdRed = e.Ipress != null && e.Ipress.Microred != null ? e.Ipress.Microred.IdRed : (int?)null

                })

                .ToListAsync();



            foreach (var e in rows)

                map.TryAdd(e.IdEstablecimientoHis,

                    new EstInfo(
                        TextSanitizer.Entidad(e.Nombre),
                        TextSanitizer.Entidad(e.Microred),
                        e.IdIpress, e.IdMicrored, e.IdRed));

        }

        return map;

    }



    private static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    private static (int? idRed, int? idMicrored, int? idIpress) ResolverFiltros(

        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)

    {

        if (alcance.IdIpress.HasValue)

            return (alcance.IdRed, alcance.IdMicrored, filtroIpress ?? alcance.IdIpress);

        if (alcance.IdMicrored.HasValue)

            return (alcance.IdRed, filtroMicrored ?? alcance.IdMicrored, filtroIpress);

        if (alcance.IdRed.HasValue)

            return (alcance.IdRed, filtroMicrored, filtroIpress);

        return (null, filtroMicrored, filtroIpress);

    }



    private static string? TextoAlcance(HisAlcance alcance, int? filtroMicrored, int? filtroIpress)

    {

        if (filtroIpress.HasValue) return $"IPRESS #{filtroIpress}";

        if (filtroMicrored.HasValue) return $"Microred #{filtroMicrored}";

        if (alcance.IdIpress.HasValue) return "Su IPRESS";

        if (alcance.IdMicrored.HasValue) return "Su microred";

        if (alcance.IdRed.HasValue) return "Su red";

        if (alcance.EsSuperAdmin || alcance.Rol == "Informatica") return "Toda la organización";

        return null;

    }



    private sealed record CalidadCacheEntry(CalidadDataset Dataset, List<CalidadObservacionVm> Observaciones);

}


