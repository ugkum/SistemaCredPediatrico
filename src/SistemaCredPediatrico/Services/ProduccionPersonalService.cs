using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class ProduccionPersonalService : IProduccionPersonalService
{
    private readonly DatabaseContext _context;

    public ProduccionPersonalService(DatabaseContext context) => _context = context;

    public async Task<int> SincronizarDesdeNominalAsync(int? idImportacion = null)
    {
        var query = _context.HisNominalStaging.Where(n => n.IdCorrelativo == 1);
        if (idImportacion.HasValue)
            query = query.Where(n => n.IdImportacion == idImportacion.Value);

        var filas = await query.ToListAsync();
        if (!filas.Any()) return 0;

        var importIds = filas.Select(f => f.IdImportacion).Distinct().ToList();

        var personal = await _context.HisPersonalStaging
            .Where(p => importIds.Contains(p.IdImportacion))
            .ToListAsync();
        var personalDict = personal.ToDictionary(
            p => (p.IdImportacion, p.IdPersonalHis),
            FormatearNombrePersonal);
        var personalPorId = personal
            .GroupBy(p => p.IdPersonalHis)
            .ToDictionary(g => g.Key, g => FormatearNombrePersonal(g.First()));

        var registradores = await _context.HisRegistradoresStaging
            .Where(r => importIds.Contains(r.IdImportacion))
            .ToListAsync();
        var registradorDict = registradores.ToDictionary(
            r => (r.IdImportacion, r.IdRegistradorHis),
            FormatearNombreRegistrador);
        var registradorPorId = registradores
            .GroupBy(r => r.IdRegistradorHis)
            .ToDictionary(g => g.Key, g => FormatearNombreRegistrador(g.First()));

        var pacientesHis = await _context.HisPacientesStaging
            .Where(p => importIds.Contains(p.IdImportacion))
            .ToListAsync();
        var pacienteHisDict = pacientesHis.ToDictionary(p => (p.IdImportacion, p.IdPacienteHis));

        var pacienteMap = await _context.Pacientes
            .Where(p => p.HisIdPaciente != null)
            .ToDictionaryAsync(p => p.HisIdPaciente!.Value);

        var establecimientos = await _context.HisEstablecimientos
            .Include(e => e.Ipress!).ThenInclude(i => i.Microred)
            .ToListAsync();
        var estDict = establecimientos.ToDictionary(e => e.IdEstablecimientoHis);

        var citasExistentes = (await _context.AtencionesProduccion
            .Select(a => a.HisIdCita)
            .ToListAsync()).ToHashSet();

        var nuevas = new List<AtencionProduccion>();
        var cal = CultureInfo.CurrentCulture.Calendar;

        foreach (var row in filas)
        {
            if (citasExistentes.Contains(row.IdCita)) continue;

            pacienteHisDict.TryGetValue((row.IdImportacion, row.IdPacienteHis), out var hp);
            if (!personalDict.TryGetValue((row.IdImportacion, row.IdPersonalHis), out var nombrePersonal))
                personalPorId.TryGetValue(row.IdPersonalHis, out nombrePersonal);
            if (!registradorDict.TryGetValue((row.IdImportacion, row.IdRegistradorHis), out var nombreRegistrador))
                registradorPorId.TryGetValue(row.IdRegistradorHis, out nombreRegistrador);
            estDict.TryGetValue(row.IdEstablecimiento, out var est);

            int? idPaciente = null;
            int idTipoDoc = hp?.IdTipoDocumento ?? 1;
            string sexo = hp?.Genero ?? "M";
            int? idEtnia = hp?.IdEtnia;

            if (pacienteMap.TryGetValue(row.IdPacienteHis, out var pac))
            {
                idPaciente = pac.IdPaciente;
                idTipoDoc = pac.IdTipoDocumento;
                sexo = pac.Sexo ?? sexo;
                idEtnia = pac.IdEtnia ?? idEtnia;
            }

            var ipress = est?.Ipress;
            var semana = cal.GetWeekOfYear(row.FechaAtencion, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

            nuevas.Add(new AtencionProduccion
            {
                HisIdCita = row.IdCita,
                FechaAtencion = row.FechaAtencion,
                FechaRegistro = row.FechaRegistro,
                Anio = row.Anio,
                Mes = row.Mes,
                Dia = row.Dia,
                SemanaAnio = semana,
                IdPersonalHis = row.IdPersonalHis,
                IdRegistradorHis = row.IdRegistradorHis,
                IdPacienteHis = row.IdPacienteHis,
                IdPaciente = idPaciente,
                IdEstablecimientoHis = row.IdEstablecimiento,
                IdIpress = ipress?.IdIpress,
                IdMicrored = ipress?.IdMicrored,
                IdRed = ipress?.Microred?.IdRed,
                Sexo = sexo,
                IdTipoDocumento = idTipoDoc,
                IdEtnia = idEtnia,
                NombrePersonal = string.IsNullOrWhiteSpace(nombrePersonal)
                    ? $"Personal {row.IdPersonalHis}"
                    : nombrePersonal,
                NombreRegistrador = string.IsNullOrWhiteSpace(nombreRegistrador)
                    ? $"Registrador {row.IdRegistradorHis}"
                    : nombreRegistrador,
                NombreIpress = TextSanitizer.Entidad(ipress?.Nombre ?? est?.Nombre ?? $"EESS {row.IdEstablecimiento}"),
                NombreMicrored = TextSanitizer.Entidad(ipress?.Microred?.Nombre ?? est?.MicroRed)
            });

            citasExistentes.Add(row.IdCita);
        }

        if (nuevas.Count > 0)
        {
            _context.AtencionesProduccion.AddRange(nuevas);
            await _context.SaveChangesAsync();
        }

        await RellenarRegistradoresPendientesAsync();
        await RepararTextosCorruptosAsync();
        return nuevas.Count;
    }

    public async Task<ProduccionPersonalViewModel> ObtenerDashboardAsync(
        DateTime desde, DateTime hasta, string granularidad,
        int? idIpress, int? idMicrored, int? idRed, string vistaRol,
        string tipo = "personal", string rol = "")
    {
        if (!await _context.AtencionesProduccion.AnyAsync())
            await SincronizarDesdeNominalAsync();

        await RepararTextosCorruptosAsync();

        tipo = tipo == "registrador" ? "registrador" : "personal";
        var esRegistrador = tipo == "registrador";

        var hastaFin = hasta.Date.AddDays(1).AddTicks(-1);
        var q = _context.AtencionesProduccion.AsQueryable();

        if (idIpress.HasValue) q = q.Where(a => a.IdIpress == idIpress);
        else if (idMicrored.HasValue) q = q.Where(a => a.IdMicrored == idMicrored);
        else if (idRed.HasValue) q = q.Where(a => a.IdRed == idRed);

        var todas = await q.ToListAsync();
        var cal = CultureInfo.CurrentCulture.Calendar;

        DateTime FechaClave(AtencionProduccion a) =>
            esRegistrador ? (a.FechaRegistro ?? a.FechaAtencion) : a.FechaAtencion;

        var lista = todas
            .Where(a => FechaClave(a) >= desde.Date && FechaClave(a) <= hastaFin)
            .ToList();

        foreach (var a in lista)
            SanitizarAtencion(a);

        var mesAntInicio = new DateTime(desde.Year, desde.Month, 1).AddMonths(-1);
        var mesAntFin = mesAntInicio.AddMonths(1).AddTicks(-1);
        var totalMesAnterior = todas.Count(a =>
            FechaClave(a) >= mesAntInicio && FechaClave(a) <= mesAntFin);

        var total = lista.Count;
        long ActorId(AtencionProduccion a) => esRegistrador ? a.IdRegistradorHis : a.IdPersonalHis;
        string ActorNombre(AtencionProduccion a) => esRegistrador
            ? (string.IsNullOrWhiteSpace(a.NombreRegistrador)
                ? $"Registrador {a.IdRegistradorHis}"
                : TextSanitizer.Limpiar(a.NombreRegistrador))
            : (string.IsNullOrWhiteSpace(a.NombrePersonal)
                ? $"Personal {a.IdPersonalHis}"
                : TextSanitizer.Limpiar(a.NombrePersonal));

        if (esRegistrador)
            await ActualizarNombresRegistradorPendientesAsync(lista);
        else
            await ActualizarNombresPersonalPendientesAsync(lista, await CargarNombresPersonalAsync(
                lista.Select(a => a.IdPersonalHis).Distinct().ToList()));

        var tiposDoc = await _context.TiposDocumento.ToDictionaryAsync(t => t.IdTipoDocumento, t => t.AbrevTipoDoc ?? t.DescripcionTipoDocumento);
        var etniasRows = await _context.HisCatalogoItems
            .Where(c => c.Categoria == "ETNIA")
            .ToListAsync();
        var etnias = etniasRows
            .GroupBy(c => c.Codigo)
            .ToDictionary(g => g.Key, g => g.First().Descripcion);

        var vm = new ProduccionPersonalViewModel
        {
            Tipo = tipo,
            Rol = rol,
            TotalAtenciones = total,
            TotalActores = lista.Select(ActorId).Distinct().Count(),
            TotalPacientes = lista.Select(a => a.IdPacienteHis).Distinct().Count(),
            TotalMesAnterior = totalMesAnterior,
            Desde = desde.Date,
            Hasta = hasta.Date,
            Granularidad = granularidad,
            VistaRol = vistaRol,
            PeriodoTexto = $"{desde:dd/MM/yyyy} — {hasta:dd/MM/yyyy}"
        };

        vm.SerieTemporal = granularidad switch
        {
            "mes" => lista.GroupBy(a => new { FechaClave(a).Year, FechaClave(a).Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new ProduccionSerieVm
                {
                    Clave = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Etiqueta = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy", new CultureInfo("es-PE")),
                    Total = g.Count()
                }).ToList(),
            "semana" => lista.GroupBy(a =>
                {
                    var f = FechaClave(a);
                    return new
                    {
                        f.Year,
                        SemanaAnio = cal.GetWeekOfYear(f, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday)
                    };
                })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.SemanaAnio)
                .Select(g => new ProduccionSerieVm
                {
                    Clave = $"{g.Key.Year}-S{g.Key.SemanaAnio:D2}",
                    Etiqueta = $"Sem {g.Key.SemanaAnio}",
                    Total = g.Count()
                }).ToList(),
            "turno" when esRegistrador => ProduccionTurnoHelper.TurnosSimple
                .Select(t => new ProduccionSerieVm
                {
                    Clave = t.Clave,
                    Etiqueta = t.Etiqueta,
                    Total = lista.Count(a => ProduccionTurnoHelper.ClasificarSimple(a.FechaRegistro) == t.Clave)
                }).ToList(),
            _ => lista.GroupBy(a => FechaClave(a).Date)
                .OrderBy(g => g.Key)
                .Select(g => new ProduccionSerieVm
                {
                    Clave = g.Key.ToString("yyyy-MM-dd"),
                    Etiqueta = g.Key.ToString("dd/MM"),
                    Total = g.Count()
                }).ToList()
        };

        vm.PorSexo = Agrupar(lista, total, a => a.Sexo, s => s == "F" ? "Femenino" : "Masculino");
        vm.PorTipoDocumento = Agrupar(lista, total, a => a.IdTipoDocumento.ToString(),
            k => tiposDoc.TryGetValue(int.Parse(k), out var t) ? t : k);
        vm.PorEtnia = Agrupar(lista, total,
            a => (a.IdEtnia ?? 0).ToString(),
            k => k == "0" ? "Sin registro" : (etnias.TryGetValue(k, out var e) ? e : $"Etnia {k}"));

        if (esRegistrador)
        {
            vm.PorTurno = ProduccionTurnoHelper.Turnos
                .Select(t =>
                {
                    var cnt = lista.Count(a => ProduccionTurnoHelper.Clasificar(a.FechaRegistro) == t.Clave);
                    return new ProduccionAgrupacionVm
                    {
                        Clave = t.Clave,
                        Etiqueta = t.Etiqueta,
                        Total = cnt,
                        Porcentaje = total > 0 ? Math.Round((decimal)cnt / total * 100, 1) : 0
                    };
                })
                .Concat(lista.Any(a => a.FechaRegistro == null)
                    ?
                    [
                        new ProduccionAgrupacionVm
                        {
                            Clave = "sin_hora",
                            Etiqueta = "Sin hora registro",
                            Total = lista.Count(a => a.FechaRegistro == null),
                            Porcentaje = total > 0 ? Math.Round((decimal)lista.Count(a => a.FechaRegistro == null) / total * 100, 1) : 0
                        }
                    ]
                    : [])
                .OrderByDescending(x => x.Total)
                .ToList();

            vm.PorTurnoSimple = ProduccionTurnoHelper.TurnosSimple
                .Select(t =>
                {
                    var cnt = lista.Count(a => ProduccionTurnoHelper.ClasificarSimple(a.FechaRegistro) == t.Clave);
                    return new ProduccionAgrupacionVm
                    {
                        Clave = t.Clave,
                        Etiqueta = t.Etiqueta,
                        Total = cnt,
                        Porcentaje = total > 0 ? Math.Round((decimal)cnt / total * 100, 1) : 0
                    };
                })
                .OrderByDescending(x => x.Total)
                .ToList();

            vm.PorDiaSemana = Enumerable.Range(0, 7)
                .Select(dow =>
                {
                    var cnt = lista.Count(a => (int)FechaClave(a).DayOfWeek == dow);
                    return new ProduccionAgrupacionVm
                    {
                        Clave = dow.ToString(),
                        Etiqueta = ProduccionTurnoHelper.DiaSemanaLabel((DayOfWeek)dow),
                        Total = cnt,
                        Porcentaje = total > 0 ? Math.Round((decimal)cnt / total * 100, 1) : 0
                    };
                })
                .Where(x => x.Total > 0)
                .OrderByDescending(x => x.Total)
                .ToList();

            vm.MatrizActorDia = ConstruirMatrizActorDia(lista, ActorNombre, ActorId, FechaClave, desde, hasta);
            vm.MatrizActorIpress = ConstruirMatrizActorIpress(lista, ActorNombre, ActorId, a => a.NombreIpress ?? "—");
        }

        if (vistaRol is "microred" or "red" or "informatica")
        {
            vm.PorIpress = Agrupar(lista, total,
                a => (a.IdIpress ?? 0).ToString(),
                k => lista.FirstOrDefault(x => (x.IdIpress ?? 0).ToString() == k)?.NombreIpress ?? k)
                .OrderByDescending(x => x.Total).Take(15).ToList();

            if (vistaRol is "red" or "informatica")
            {
                vm.PorMicrored = Agrupar(lista, total,
                    a => (a.IdMicrored ?? 0).ToString(),
                    k => lista.FirstOrDefault(x => (x.IdMicrored ?? 0).ToString() == k)?.NombreMicrored ?? k)
                    .OrderByDescending(x => x.Total).ToList();
            }
        }

        vm.PorActor = Agrupar(lista, total,
            a => ActorId(a).ToString(),
            k => long.TryParse(k, out var id) && lista.FirstOrDefault(x => ActorId(x) == id) is { } a
                ? ActorNombre(a)
                : k)
            .OrderByDescending(x => x.Total).Take(12).ToList();

        vm.TopActores = lista
            .GroupBy(a => new { ActorId = ActorId(a), a.NombreIpress })
            .Select(g =>
            {
                var first = g.First();
                return new ProduccionDetalleVm
                {
                    Actor = ActorNombre(first),
                    Ipress = g.Key.NombreIpress ?? "—",
                    Atenciones = g.Count(),
                    Pacientes = g.Select(x => x.IdPacienteHis).Distinct().Count()
                };
            })
            .OrderByDescending(x => x.Atenciones)
            .Take(20)
            .ToList();

        return vm;
    }

    private static string FormatearNombrePersonal(HisPersonalStaging p) =>
        TextSanitizer.Persona(p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres);

    private static string FormatearNombreRegistrador(HisRegistradorStaging r) =>
        TextSanitizer.Persona(r.ApellidoPaterno, r.ApellidoMaterno, r.Nombres);

    private static void SanitizarAtencion(AtencionProduccion a)
    {
        a.NombrePersonal = TextSanitizer.Limpiar(a.NombrePersonal);
        a.NombreRegistrador = TextSanitizer.Limpiar(a.NombreRegistrador);
        a.NombreIpress = TextSanitizer.Entidad(a.NombreIpress);
        a.NombreMicrored = TextSanitizer.Entidad(a.NombreMicrored);
    }

    private async Task RepararTextosCorruptosAsync()
    {
        var lote = await _context.AtencionesProduccion
            .Where(a =>
                (a.NombrePersonal ?? "").Contains("Ã") || (a.NombrePersonal ?? "").Contains("Â")
                || (a.NombreRegistrador ?? "").Contains("Ã") || (a.NombreRegistrador ?? "").Contains("Â")
                || (a.NombreIpress ?? "").Contains("Ã") || (a.NombreIpress ?? "").Contains("Â")
                || (a.NombreMicrored ?? "").Contains("Ã") || (a.NombreMicrored ?? "").Contains("Â"))
            .Take(10000)
            .ToListAsync();

        if (lote.Count == 0) return;

        foreach (var a in lote)
            SanitizarAtencion(a);

        await _context.SaveChangesAsync();
    }

    private static bool EsNombrePlaceholder(string? nombre, string prefijo) =>
        string.IsNullOrWhiteSpace(nombre) || nombre.StartsWith(prefijo, StringComparison.Ordinal);

    private async Task<Dictionary<long, string>> CargarNombresPersonalAsync(List<long> ids)
    {
        var map = new Dictionary<long, string>();
        if (ids.Count == 0) return map;

        foreach (var lote in ids.Distinct().Chunk(1500))
        {
            var rows = await _context.HisPersonalStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPersonalHis))
                .ToListAsync();

            foreach (var g in rows.GroupBy(p => p.IdPersonalHis))
                map.TryAdd(g.Key, FormatearNombrePersonal(g.First()));
        }

        return map;
    }

    private async Task<Dictionary<long, string>> CargarNombresRegistradorAsync(List<long> ids)
    {
        var map = new Dictionary<long, string>();
        if (ids.Count == 0) return map;

        foreach (var lote in ids.Distinct().Chunk(1500))
        {
            var rows = await _context.HisRegistradoresStaging.AsNoTracking()
                .Where(r => lote.Contains(r.IdRegistradorHis))
                .ToListAsync();

            foreach (var g in rows.GroupBy(r => r.IdRegistradorHis))
                map.TryAdd(g.Key, FormatearNombreRegistrador(g.First()));
        }

        return map;
    }

    private Task ActualizarNombresPersonalPendientesAsync(
        List<AtencionProduccion> lista, Dictionary<long, string> nombresPersonal)
    {
        var pendientes = lista
            .Where(a => EsNombrePlaceholder(a.NombrePersonal, "Personal ")
                        && nombresPersonal.TryGetValue(a.IdPersonalHis, out var n) && !string.IsNullOrWhiteSpace(n))
            .GroupBy(a => a.IdPersonalHis)
            .ToList();

        if (pendientes.Count == 0) return Task.CompletedTask;

        foreach (var g in pendientes)
        {
            if (!nombresPersonal.TryGetValue(g.Key, out var nombre) || string.IsNullOrWhiteSpace(nombre))
                continue;
            foreach (var row in g)
                row.NombrePersonal = nombre;
        }

        return Task.CompletedTask;
    }

    private async Task ActualizarNombresRegistradorPendientesAsync(List<AtencionProduccion> lista)
    {
        var ids = lista.Select(a => a.IdRegistradorHis).Distinct().ToList();
        var nombres = await CargarNombresRegistradorAsync(ids);
        foreach (var row in lista)
        {
            if (nombres.TryGetValue(row.IdRegistradorHis, out var nombre) && !string.IsNullOrWhiteSpace(nombre))
                row.NombreRegistrador = nombre;
        }
    }

    private async Task RellenarRegistradoresPendientesAsync()
    {
        var sinRegistro = await _context.AtencionesProduccion
            .Where(a => a.FechaRegistro == null || a.NombreRegistrador == null || a.NombreRegistrador.StartsWith("Registrador "))
            .Select(a => a.HisIdCita)
            .Take(5000)
            .ToListAsync();

        if (sinRegistro.Count == 0) return;

        var nominal = await _context.HisNominalStaging
            .Where(n => n.IdCorrelativo == 1 && sinRegistro.Contains(n.IdCita))
            .ToListAsync();

        if (nominal.Count == 0) return;

        var importIds = nominal.Select(n => n.IdImportacion).Distinct().ToList();
        var registradores = await _context.HisRegistradoresStaging
            .Where(r => importIds.Contains(r.IdImportacion))
            .ToListAsync();
        var regDict = registradores.ToDictionary(r => (r.IdImportacion, r.IdRegistradorHis), FormatearNombreRegistrador);
        var regPorId = registradores.GroupBy(r => r.IdRegistradorHis)
            .ToDictionary(g => g.Key, g => FormatearNombreRegistrador(g.First()));

        var atenciones = await _context.AtencionesProduccion
            .Where(a => sinRegistro.Contains(a.HisIdCita))
            .ToListAsync();

        var nomDict = nominal.ToDictionary(n => n.IdCita);
        var dirty = false;

        foreach (var a in atenciones)
        {
            if (!nomDict.TryGetValue(a.HisIdCita, out var n)) continue;
            if (a.FechaRegistro == null && n.FechaRegistro != null)
            {
                a.FechaRegistro = n.FechaRegistro;
                dirty = true;
            }
            if (a.IdRegistradorHis == 0)
            {
                a.IdRegistradorHis = n.IdRegistradorHis;
                dirty = true;
            }
            if (EsNombrePlaceholder(a.NombreRegistrador, "Registrador "))
            {
                if (!regDict.TryGetValue((n.IdImportacion, n.IdRegistradorHis), out var nombre))
                    regPorId.TryGetValue(n.IdRegistradorHis, out nombre);
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    a.NombreRegistrador = nombre;
                    dirty = true;
                }
            }
        }

        if (dirty)
            await _context.SaveChangesAsync();
    }

    private static ProduccionMatrizVm ConstruirMatrizActorDia(
        List<AtencionProduccion> lista,
        Func<AtencionProduccion, string> actorNombre,
        Func<AtencionProduccion, long> actorId,
        Func<AtencionProduccion, DateTime> fechaClave,
        DateTime desde,
        DateTime hasta)
    {
        var fechas = new List<DateTime>();
        for (var d = desde.Date; d <= hasta.Date; d = d.AddDays(1))
            fechas.Add(d);

        var mismoMes = desde.Year == hasta.Year && desde.Month == hasta.Month;
        var columnas = fechas
            .Select(f => mismoMes ? f.Day.ToString() : f.ToString("dd/MM"))
            .ToList();

        var filas = lista
            .GroupBy(actorId)
            .Select(g =>
            {
                var first = g.First();
                var porFecha = g.GroupBy(a => fechaClave(a).Date).ToDictionary(x => x.Key, x => x.Count());
                return new ProduccionMatrizFilaVm
                {
                    Actor = actorNombre(first),
                    Total = g.Count(),
                    Valores = fechas.Select(f => porFecha.TryGetValue(f, out var n) ? n : 0).ToList()
                };
            })
            .OrderByDescending(f => f.Total)
            .Take(15)
            .ToList();

        return new ProduccionMatrizVm { Columnas = columnas, Filas = filas };
    }

    private static ProduccionMatrizVm ConstruirMatrizActorIpress(
        List<AtencionProduccion> lista,
        Func<AtencionProduccion, string> actorNombre,
        Func<AtencionProduccion, long> actorId,
        Func<AtencionProduccion, string> ipressLabel)
    {
        var topIpress = lista
            .GroupBy(a => ipressLabel(a))
            .OrderByDescending(g => g.Count())
            .Take(12)
            .Select(g => g.Key)
            .ToList();

        var filas = lista
            .GroupBy(actorId)
            .Select(g =>
            {
                var first = g.First();
                var porIpress = g.GroupBy(ipressLabel).ToDictionary(x => x.Key, x => x.Count());
                return new ProduccionMatrizFilaVm
                {
                    Actor = actorNombre(first),
                    Total = g.Count(),
                    Valores = topIpress.Select(ip => porIpress.TryGetValue(ip, out var n) ? n : 0).ToList()
                };
            })
            .OrderByDescending(f => f.Total)
            .Take(15)
            .ToList();

        return new ProduccionMatrizVm { Columnas = topIpress, Filas = filas };
    }

    private static List<ProduccionAgrupacionVm> Agrupar<TKey>(
        List<AtencionProduccion> lista, int total,
        Func<AtencionProduccion, TKey> keySelector,
        Func<string, string> labelSelector) where TKey : notnull
    {
        return lista.GroupBy(keySelector)
            .Select(g =>
            {
                var clave = g.Key?.ToString() ?? "";
                var cnt = g.Count();
                return new ProduccionAgrupacionVm
                {
                    Clave = clave,
                    Etiqueta = labelSelector(clave),
                    Total = cnt,
                    Porcentaje = total > 0 ? Math.Round((decimal)cnt / total * 100, 1) : 0
                };
            })
            .OrderByDescending(x => x.Total)
            .ToList();
    }
}
