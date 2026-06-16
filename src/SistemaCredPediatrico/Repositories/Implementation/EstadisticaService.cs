using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Services.Interfaces;

namespace SistemaCredPediatrico.Services;

public class EstadisticaService : IEstadisticaService
{
    private static readonly string[] SeveridadesAnemia = { "Leve", "Moderada", "Severa" };
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(3);

    private readonly DatabaseContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;

    public EstadisticaService(
        DatabaseContext context,
        UserManager<ApplicationUser> userManager,
        IMemoryCache cache)
    {
        _context = context;
        _userManager = userManager;
        _cache = cache;
    }

    public Task<DashboardSuperAdminViewModel> ObtenerDashboardSuperAdminAsync() =>
        _cache.GetOrCreateAsync("dash-sa", async e =>
        {
            e.AbsoluteExpirationRelativeToNow = CacheTtl;
            e.Size = 1;
            return await CargarSuperAdminAsync();
        })!;

    public Task<DashboardJefeRedViewModel> ObtenerDashboardJefeRedAsync(
        int idRed, int? filtroMicro = null, int? filtroIpress = null)
    {
        var key = $"dash-red:{idRed}:{filtroMicro}:{filtroIpress}";
        return _cache.GetOrCreateAsync(key, async e =>
        {
            e.AbsoluteExpirationRelativeToNow = CacheTtl;
            e.Size = 1;
            return await CargarJefeRedAsync(idRed, filtroMicro, filtroIpress);
        })!;
    }

    public Task<DashboardJefeMicroredViewModel> ObtenerDashboardJefeMicroredAsync(
        int idMicrored, int? filtroIpress = null)
    {
        var key = $"dash-micro:{idMicrored}:{filtroIpress}";
        return _cache.GetOrCreateAsync(key, async e =>
        {
            e.AbsoluteExpirationRelativeToNow = CacheTtl;
            e.Size = 1;
            return await CargarJefeMicroredAsync(idMicrored, filtroIpress);
        })!;
    }

    public Task<DashboardEnfermeroViewModel> ObtenerDashboardEnfermeroAsync(int idIpress)
    {
        var key = $"dash-ipress:{idIpress}";
        return _cache.GetOrCreateAsync(key, async e =>
        {
            e.AbsoluteExpirationRelativeToNow = CacheTtl;
            e.Size = 1;
            return await CargarEnfermeroAsync(idIpress);
        })!;
    }

    public async Task<CredDashboardApiVm> ObtenerDashboardApiAsync(
        ApplicationUser user, string rol, int? filtroMicro, int? filtroIpress)
    {
        return rol switch
        {
            "SuperAdmin" => await MapearSuperAdminApiAsync(await ObtenerDashboardSuperAdminAsync()),
            "JefeRed" => await MapearJefeRedApiAsync(
                await ObtenerDashboardJefeRedAsync(user.IdRed ?? 0, filtroMicro, filtroIpress),
                user.IdRed ?? 0, filtroMicro, filtroIpress),
            "JefeMicrored" => await MapearJefeMicroredApiAsync(
                await ObtenerDashboardJefeMicroredAsync(user.IdMicrored ?? 0, filtroIpress),
                user.IdMicrored ?? 0, filtroIpress),
            _ => await MapearEnfermeroApiAsync(
                await ObtenerDashboardEnfermeroAsync(user.IdIpress ?? 0), rol)
        };
    }

    private async Task<DashboardSuperAdminViewModel> CargarSuperAdminAsync()
    {
        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var vm = new DashboardSuperAdminViewModel
        {
            TotalRedes = await _context.Redes.CountAsync(r => r.Activo),
            TotalMicroredes = await _context.Microredes.CountAsync(m => m.Red != null && m.Red.Activo),
            TotalIpress = await _context.IpressList.CountAsync(i => i.Activo),
            TotalPacientes = await _context.Pacientes.CountAsync(),
            TotalUsuarios = await _userManager.Users.CountAsync(),
            TotalControlesEsteMes = await _context.ControlIntegrados.CountAsync(
                c => c.FechaControl >= inicioMes && c.Realizado)
        };

        var pacPorRed = await (
            from p in _context.Pacientes.AsNoTracking()
            join i in _context.IpressList on p.IdIpress equals i.IdIpress
            join m in _context.Microredes on i.IdMicrored equals m.IdMicrored
            join r in _context.Redes on m.IdRed equals r.IdRed
            where r.Activo
            group p by new { r.IdRed, r.Nombre, r.Region } into g
            select new { g.Key.IdRed, g.Key.Nombre, g.Key.Region, Total = g.Count() }
        ).ToListAsync();

        var ctrlPorRed = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes on c.IdPaciente equals p.IdPaciente
            join i in _context.IpressList on p.IdIpress equals i.IdIpress
            join m in _context.Microredes on i.IdMicrored equals m.IdMicrored
            where c.FechaControl >= inicioMes
            group c by m.IdRed into g
            select new { IdRed = g.Key, Total = g.Count() }
        ).ToDictionaryAsync(x => x.IdRed, x => x.Total);

        var anemiaPorRed = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes on c.IdPaciente equals p.IdPaciente
            join i in _context.IpressList on p.IdIpress equals i.IdIpress
            join m in _context.Microredes on i.IdMicrored equals m.IdMicrored
            where SeveridadesAnemia.Contains(c.SeveridadAnemia!)
            group c by m.IdRed into g
            select new { IdRed = g.Key, Total = g.Select(x => x.IdPaciente).Distinct().Count() }
        ).ToListAsync();

        var anemiaDict = anemiaPorRed.ToDictionary(x => x.IdRed, x => x.Total);

        foreach (var r in pacPorRed)
        {
            vm.EstadisticasPorRed.Add(new EstadisticaRed
            {
                IdRed = r.IdRed,
                NombreRed = r.Nombre,
                Region = r.Region ?? "",
                TotalPacientes = r.Total,
                ControlesEsteMes = ctrlPorRed.GetValueOrDefault(r.IdRed),
                PacientesConAnemia = anemiaDict.GetValueOrDefault(r.IdRed)
            });
        }

        var cultura = new CultureInfo("es-PE");
        for (var i = 5; i >= 0; i--)
        {
            var mes = hoy.AddMonths(-i);
            var inicio = new DateTime(mes.Year, mes.Month, 1);
            var fin = inicio.AddMonths(1);
            vm.TendenciaMensual.Add(new TendenciaMes
            {
                Mes = mes.ToString("MMM", cultura),
                Controles = await _context.ControlIntegrados.CountAsync(
                    c => c.FechaControl >= inicio && c.FechaControl < fin),
                PacientesNuevos = await _context.Pacientes.CountAsync(
                    p => p.FechaRegistro >= inicio && p.FechaRegistro < fin)
            });
        }

        return vm;
    }

    private async Task<DashboardJefeRedViewModel> CargarJefeRedAsync(
        int idRed, int? filtroMicro, int? filtroIpress)
    {
        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var alcance = new AlcanceFiltro(idRed, filtroMicro, filtroIpress);

        var nombreRed = TextSanitizer.Entidad(await _context.Redes.AsNoTracking()
            .Where(r => r.IdRed == idRed)
            .Select(r => r.Nombre)
            .FirstOrDefaultAsync() ?? "");

        var ipressIds = await ObtenerIpressIdsAsync(alcance);

        var vm = new DashboardJefeRedViewModel
        {
            NombreRed = nombreRed,
            FiltroMicroredId = filtroMicro,
            FiltroIpressId = filtroIpress,
            TotalPacientes = await ContarPacientesAsync(ipressIds),
            ControlesEsteMes = await ContarControlesMesAsync(ipressIds, inicioMes),
            PacientesConAnemia = await ContarAnemiaAsync(ipressIds)
        };

        var filas = await ObtenerStatsIpressAsync(ipressIds, inicioMes);
        foreach (var grupo in filas.GroupBy(f => new { f.IdMicrored, f.NombreMicrored }))
        {
            var stat = new EstadisticaMicrored
            {
                IdMicrored = grupo.Key.IdMicrored,
                NombreMicrored = grupo.Key.NombreMicrored,
                TotalIpress = grupo.Count(),
                TotalPacientes = grupo.Sum(x => x.Pacientes),
                ControlesEsteMes = grupo.Sum(x => x.ControlesMes),
                PacientesConAnemia = grupo.Sum(x => x.Anemia)
            };
            stat.PorIpress.AddRange(grupo.Select(x => new EstadisticaIpress
            {
                IdIpress = x.IdIpress,
                NombreIpress = x.NombreIpress,
                TotalPacientes = x.Pacientes,
                ControlesEsteMes = x.ControlesMes,
                PacientesConAnemia = x.Anemia
            }));
            vm.PorMicrored.Add(stat);
        }

        vm.Alertas = await ObtenerAlertasAlcanceAsync(alcance, hoy, 25);
        vm.ControlesVencidos = vm.Alertas.Count(a => a.DiasVencido > 0);
        return vm;
    }

    private async Task<DashboardJefeMicroredViewModel> CargarJefeMicroredAsync(
        int idMicrored, int? filtroIpress)
    {
        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var alcance = new AlcanceFiltro(null, idMicrored, filtroIpress);

        var nombre = TextSanitizer.Entidad(await _context.Microredes.AsNoTracking()
            .Where(m => m.IdMicrored == idMicrored)
            .Select(m => m.Nombre)
            .FirstOrDefaultAsync() ?? "");

        var ipressIds = await ObtenerIpressIdsAsync(alcance);

        var vm = new DashboardJefeMicroredViewModel
        {
            NombreMicrored = nombre,
            FiltroIpressId = filtroIpress,
            TotalPacientes = await ContarPacientesAsync(ipressIds),
            ControlesEsteMes = await ContarControlesMesAsync(ipressIds, inicioMes),
            PacientesConAnemia = await ContarAnemiaAsync(ipressIds)
        };

        var filas = await ObtenerStatsIpressAsync(ipressIds, inicioMes);
        vm.PorIpress = filas.Select(x => new EstadisticaIpress
        {
            IdIpress = x.IdIpress,
            NombreIpress = x.NombreIpress,
            TotalPacientes = x.Pacientes,
            ControlesEsteMes = x.ControlesMes,
            PacientesConAnemia = x.Anemia
        }).ToList();

        var personal = await _userManager.Users.AsNoTracking()
            .Where(u => u.IdMicrored == idMicrored)
            .Select(u => new { u.NombreCompleto, u.IdIpress, IpressNombre = u.Ipress != null ? u.Ipress.Nombre : "—" })
            .ToListAsync();

        foreach (var u in personal)
        {
            vm.PorPersonal.Add(new EstadisticaPersonal
            {
                NombrePersonal = u.NombreCompleto,
                NombreIpress = u.IpressNombre,
                PacientesACargo = u.IdIpress.HasValue
                    ? await _context.Pacientes.CountAsync(p => p.IdIpress == u.IdIpress)
                    : 0
            });
        }

        vm.Alertas = await ObtenerAlertasAlcanceAsync(alcance, hoy, 25);
        vm.ControlesVencidos = vm.Alertas.Count(a => a.DiasVencido > 0);
        return vm;
    }

    private async Task<DashboardEnfermeroViewModel> CargarEnfermeroAsync(int idIpress)
    {
        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var alcance = new AlcanceFiltro(null, null, idIpress);

        var nombreIpress = await _context.IpressList.AsNoTracking()
            .Where(i => i.IdIpress == idIpress)
            .Select(i => i.Nombre)
            .FirstOrDefaultAsync() ?? "";

        var pacientes = await _context.Pacientes.AsNoTracking()
            .Where(p => p.IdIpress == idIpress)
            .Select(p => new { p.IdPaciente, p.Sexo, p.FechaNacimiento, p.Nombres, p.Apellidos, p.Dni })
            .ToListAsync();

        var ipressIds = new List<int> { idIpress };

        var vm = new DashboardEnfermeroViewModel
        {
            NombreIpress = nombreIpress,
            TotalPacientes = pacientes.Count,
            ControlesEsteMes = await ContarControlesMesAsync(ipressIds, inicioMes, soloRealizados: true),
            PacientesConAnemia = await ContarAnemiaAsync(ipressIds)
        };

        vm.PorSexo["Masculino"] = pacientes.Count(p => p.Sexo == "M");
        vm.PorSexo["Femenino"] = pacientes.Count(p => p.Sexo == "F");

        foreach (var p in pacientes)
        {
            var meses = (int)(hoy - p.FechaNacimiento).TotalDays / 30;
            var grupo = meses switch
            {
                < 1 => "Recién nacido",
                < 12 => "< 1 año",
                < 24 => "1 año",
                < 36 => "2 años",
                < 48 => "3 años",
                < 60 => "4 años",
                _ => "5+ años"
            };
            vm.PorGrupoEdad.TryAdd(grupo, 0);
            vm.PorGrupoEdad[grupo]++;
        }

        var ids = pacientes.Select(p => p.IdPaciente).ToList();
        var ctrlLigero = await _context.ControlIntegrados.AsNoTracking()
            .Where(c => ids.Contains(c.IdPaciente))
            .Select(c => new { c.IdPaciente, c.SeveridadAnemia, c.FechaControl })
            .ToListAsync();

        foreach (var c in ctrlLigero.GroupBy(x => x.IdPaciente).Select(g => g.OrderByDescending(x => x.FechaControl).First()))
        {
            var sev = c.SeveridadAnemia ?? "Sin evaluación";
            vm.PorEstadoAnemia.TryAdd(sev, 0);
            vm.PorEstadoAnemia[sev]++;
        }

        for (var i = 3; i >= 0; i--)
        {
            var inicio = hoy.AddDays(-((i + 1) * 7));
            var fin = hoy.AddDays(-(i * 7));
            var label = $"Sem {4 - i}";
            vm.TendenciaSemanal[label] = await _context.ControlIntegrados.CountAsync(
                c => ids.Contains(c.IdPaciente) && c.FechaControl >= inicio && c.FechaControl < fin);
        }

        for (var i = 5; i >= 0; i--)
        {
            var refMes = hoy.AddMonths(-i);
            var ini = new DateTime(refMes.Year, refMes.Month, 1);
            var fin = ini.AddMonths(1);
            vm.TendenciaMensual.Add(new TendenciaMes
            {
                Mes = refMes.ToString("MMM yy", CultureInfo.GetCultureInfo("es-PE")),
                Controles = await _context.ControlIntegrados.CountAsync(
                    c => ids.Contains(c.IdPaciente) && c.FechaControl >= ini && c.FechaControl < fin)
            });
        }

        vm.ControlesRecientes = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes.AsNoTracking() on c.IdPaciente equals p.IdPaciente
            where p.IdIpress == idIpress && c.FechaControl >= inicioMes
            orderby c.FechaControl descending
            select new ControlRecienteItem
            {
                IdPaciente = p.IdPaciente,
                NombreCompleto = (p.Nombres + " " + p.Apellidos).Trim(),
                Dni = p.Dni ?? "",
                FechaControl = c.FechaControl,
                GrupoEdad = c.GrupoEdad,
                NumeroControl = c.NumeroControl
            }
        ).Take(20).ToListAsync();

        var alertas = await ObtenerAlertasAlcanceAsync(alcance, hoy, 40);
        vm.ControlesVencidosLista = alertas.Where(a => a.DiasVencido > 0).Take(20).ToList();
        vm.ControlesProximosLista = alertas.Where(a => a.DiasRestantes.HasValue).Take(20).ToList();
        vm.ControlesVencidos = vm.ControlesVencidosLista.Count;
        vm.ControlesHoy = alertas.Count(a => a.DiasRestantes == 0);
        vm.ControlesProximos7Dias = vm.ControlesProximosLista.Count;

        vm.AnemiaActivaLista = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes on c.IdPaciente equals p.IdPaciente
            where p.IdIpress == idIpress && SeveridadesAnemia.Contains(c.SeveridadAnemia!)
            orderby c.FechaControl descending
            select new AlertaItem
            {
                IdPaciente = p.IdPaciente,
                NombreCompleto = $"{p.Nombres} {p.Apellidos}",
                Dni = p.Dni ?? "",
                Detalle = $"{c.DiagnosticoAnemia ?? c.SeveridadAnemia} — Hb {c.HemoglobinaAjustada ?? c.Hemoglobina} g/dL",
                Badge = c.SeveridadAnemia == "Severa" ? "danger" : c.SeveridadAnemia == "Moderada" ? "warning" : "info",
                Fecha = c.FechaControl
            }
        ).Take(20).ToListAsync();

        return vm;
    }

    private async Task<List<int>> ObtenerIpressIdsAsync(AlcanceFiltro a)
    {
        if (a.IdIpress.HasValue)
            return new List<int> { a.IdIpress.Value };

        var q = _context.IpressList.AsNoTracking().Where(i => i.Activo);
        if (a.IdMicrored.HasValue)
            q = q.Where(i => i.IdMicrored == a.IdMicrored);
        else if (a.IdRed.HasValue)
        {
            var microIds = _context.Microredes.AsNoTracking()
                .Where(m => m.IdRed == a.IdRed)
                .Select(m => m.IdMicrored);
            q = q.Where(i => microIds.Contains(i.IdMicrored));
        }

        return await q.Select(i => i.IdIpress).ToListAsync();
    }

    private Task<int> ContarPacientesAsync(List<int> ipressIds)
    {
        if (ipressIds.Count == 0) return Task.FromResult(0);
        return _context.Pacientes.AsNoTracking()
            .CountAsync(p => p.IdIpress != null && ipressIds.Contains(p.IdIpress.Value));
    }

    private Task<int> ContarControlesMesAsync(List<int> ipressIds, DateTime inicioMes, bool soloRealizados = false)
    {
        if (ipressIds.Count == 0) return Task.FromResult(0);
        var q = from c in _context.ControlIntegrados.AsNoTracking()
                join p in _context.Pacientes.AsNoTracking() on c.IdPaciente equals p.IdPaciente
                where p.IdIpress != null
                      && ipressIds.Contains(p.IdIpress.Value)
                      && c.FechaControl >= inicioMes
                select c;
        if (soloRealizados)
            q = q.Where(c => c.Realizado);
        return q.CountAsync();
    }

    private Task<int> ContarAnemiaAsync(List<int> ipressIds)
    {
        if (ipressIds.Count == 0) return Task.FromResult(0);
        return (from c in _context.ControlIntegrados.AsNoTracking()
                join p in _context.Pacientes.AsNoTracking() on c.IdPaciente equals p.IdPaciente
                where p.IdIpress != null
                      && ipressIds.Contains(p.IdIpress.Value)
                      && SeveridadesAnemia.Contains(c.SeveridadAnemia!)
                select c.IdPaciente).Distinct().CountAsync();
    }

    private async Task<List<IpressStatRow>> ObtenerStatsIpressAsync(List<int> ipressIds, DateTime inicioMes)
    {
        if (ipressIds.Count == 0) return new();

        var filas = await (
            from p in _context.Pacientes.AsNoTracking()
            join i in _context.IpressList on p.IdIpress equals i.IdIpress
            join m in _context.Microredes on i.IdMicrored equals m.IdMicrored
            where p.IdIpress != null && ipressIds.Contains(p.IdIpress.Value)
            group p by new { m.IdMicrored, MicroredNombre = m.Nombre, i.IdIpress, IpressNombre = i.Nombre } into g
            select new IpressStatRow
            {
                IdMicrored = g.Key.IdMicrored,
                NombreMicrored = g.Key.MicroredNombre,
                IdIpress = g.Key.IdIpress,
                NombreIpress = g.Key.IpressNombre,
                Pacientes = g.Count()
            }).ToListAsync();

        var ctrlMap = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes.AsNoTracking() on c.IdPaciente equals p.IdPaciente
            where p.IdIpress != null && ipressIds.Contains(p.IdIpress.Value) && c.FechaControl >= inicioMes
            group c by p.IdIpress into g
            select new { IdIpress = g.Key!.Value, Total = g.Count() }
        ).ToDictionaryAsync(x => x.IdIpress, x => x.Total);

        var anMap = await (
            from c in _context.ControlIntegrados.AsNoTracking()
            join p in _context.Pacientes.AsNoTracking() on c.IdPaciente equals p.IdPaciente
            where p.IdIpress != null
                  && ipressIds.Contains(p.IdIpress.Value)
                  && SeveridadesAnemia.Contains(c.SeveridadAnemia!)
            group c by p.IdIpress into g
            select new { IdIpress = g.Key!.Value, Total = g.Select(x => x.IdPaciente).Distinct().Count() }
        ).ToDictionaryAsync(x => x.IdIpress, x => x.Total);

        foreach (var f in filas)
        {
            f.ControlesMes = ctrlMap.GetValueOrDefault(f.IdIpress);
            f.Anemia = anMap.GetValueOrDefault(f.IdIpress);
        }

        return filas
            .Select(f => new IpressStatRow
            {
                IdMicrored = f.IdMicrored,
                NombreMicrored = TextSanitizer.Entidad(f.NombreMicrored),
                IdIpress = f.IdIpress,
                NombreIpress = TextSanitizer.Entidad(f.NombreIpress),
                Pacientes = f.Pacientes,
                ControlesMes = f.ControlesMes,
                Anemia = f.Anemia
            })
            .OrderBy(f => f.NombreMicrored).ThenBy(f => f.NombreIpress).ToList();
    }

    private async Task<List<AlertaItem>> ObtenerAlertasAlcanceAsync(
        AlcanceFiltro a, DateTime hoy, int limite)
    {
        var q = _context.CredAlertasPaciente.AsNoTracking().Where(x => !x.Realizado);
        if (a.IdIpress.HasValue) q = q.Where(x => x.IdIpress == a.IdIpress);
        else if (a.IdMicrored.HasValue) q = q.Where(x => x.IdMicrored == a.IdMicrored);
        else if (a.IdRed.HasValue) q = q.Where(x => x.IdRed == a.IdRed);
        else return new();

        var limiteProximos = hoy.AddDays(7);
        var pendientes = await q
            .OrderBy(x => x.FechaProgramada)
            .Take(400)
            .Select(x => new
            {
                x.IdPaciente,
                x.FechaProgramada,
                x.GrupoEdad,
                x.NumeroControl,
                Nombres = x.Paciente != null ? x.Paciente.Nombres : "",
                Apellidos = x.Paciente != null ? x.Paciente.Apellidos : "",
                Dni = x.Paciente != null ? x.Paciente.Dni : ""
            })
            .ToListAsync();

        var alertas = new List<AlertaItem>();
        foreach (var grupo in pendientes.GroupBy(x => x.IdPaciente))
        {
            var pac = grupo.First();
            var nombre = $"{pac.Nombres} {pac.Apellidos}".Trim();

            var vencido = grupo.FirstOrDefault(x => x.FechaProgramada < hoy);
            if (vencido != null)
            {
                alertas.Add(new AlertaItem
                {
                    IdPaciente = grupo.Key,
                    NombreCompleto = nombre,
                    Dni = pac.Dni ?? "",
                    Detalle = $"{vencido.GrupoEdad} — Control {vencido.NumeroControl}",
                    Badge = "danger",
                    Fecha = vencido.FechaProgramada,
                    DiasVencido = (int)(hoy - vencido.FechaProgramada).TotalDays
                });
            }

            var proximo = grupo.FirstOrDefault(x =>
                x.FechaProgramada >= hoy && x.FechaProgramada <= limiteProximos);
            if (proximo != null)
            {
                alertas.Add(new AlertaItem
                {
                    IdPaciente = grupo.Key,
                    NombreCompleto = nombre,
                    Dni = pac.Dni ?? "",
                    Detalle = $"{proximo.GrupoEdad} — Control {proximo.NumeroControl}",
                    Badge = proximo.FechaProgramada == hoy ? "danger" : "warning",
                    Fecha = proximo.FechaProgramada,
                    DiasRestantes = (int)(proximo.FechaProgramada - hoy).TotalDays
                });
            }

            if (alertas.Count >= limite) break;
        }

        return alertas.OrderBy(x => x.Fecha).Take(limite).ToList();
    }

    private static Task<CredDashboardApiVm> MapearSuperAdminApiAsync(DashboardSuperAdminViewModel m) => Task.FromResult(new CredDashboardApiVm
    {
        Rol = "SuperAdmin",
        Titulo = "Panel nacional",
        Subtitulo = AppBranding.Empresa,
        Metricas =
        [
            new() { Label = "Redes", Valor = m.TotalRedes, Tono = "blue" },
            new() { Label = "Microredes", Valor = m.TotalMicroredes, Tono = "slate" },
            new() { Label = "IPRESS", Valor = m.TotalIpress, Tono = "slate" },
            new() { Label = "Pacientes", Valor = m.TotalPacientes, Tono = "blue" },
            new() { Label = "Ctrl. mes", Valor = m.TotalControlesEsteMes, Tono = "green" },
            new() { Label = "Usuarios", Valor = m.TotalUsuarios, Tono = "slate" }
        ],
        TendenciaMensual = m.TendenciaMensual.Select(t => new DashboardGraficoPuntoVm
        {
            Label = t.Mes,
            Valor = t.Controles,
            Valor2 = t.PacientesNuevos
        }).ToList(),
        PorRed = m.EstadisticasPorRed.Select(r => new DashboardGraficoPuntoVm
        {
            Label = r.NombreRed,
            Valor = r.ControlesEsteMes,
            Valor2 = r.TotalPacientes
        }).ToList()
    });

    private async Task<CredDashboardApiVm> MapearJefeRedApiAsync(
        DashboardJefeRedViewModel m, int idRed, int? filtroMicro, int? filtroIpress)
    {
        var micros = await _context.Microredes.AsNoTracking()
            .Where(x => x.IdRed == idRed)
            .Select(x => new DashboardOpcionVm { Id = x.IdMicrored, Nombre = x.Nombre })
            .ToListAsync();

        var ipress = filtroMicro.HasValue
            ? await _context.IpressList.AsNoTracking()
                .Where(x => x.IdMicrored == filtroMicro)
                .Select(x => new DashboardOpcionVm { Id = x.IdIpress, Nombre = x.Nombre })
                .ToListAsync()
            : new List<DashboardOpcionVm>();

        return new CredDashboardApiVm
        {
            Rol = "JefeRed",
            Titulo = "Panel de red",
            Subtitulo = m.NombreRed,
            Metricas = MetricasComunes(m.TotalPacientes, m.ControlesEsteMes, m.ControlesVencidos, m.PacientesConAnemia),
            Tabla = TablaDesdeMicrored(m.PorMicrored),
            Vencidos = m.Alertas.Where(a => a.DiasVencido > 0).Select(MapAlerta).ToList(),
            Proximos = m.Alertas.Where(a => a.DiasRestantes.HasValue).Select(MapAlerta).ToList(),
            Filtros = new DashboardFiltrosVm
            {
                MicroredId = filtroMicro,
                IpressId = filtroIpress,
                Microredes = micros,
                Ipress = ipress
            },
            Acciones =
            [
                new() { Label = "Indicadores HIS", Url = "/Importacion/Dashboard", Tono = "ghost" },
                new() { Label = "Calidad datos", Url = "/CalidadDatos", Tono = "ghost" }
            ]
        };
    }

    private async Task<CredDashboardApiVm> MapearJefeMicroredApiAsync(
        DashboardJefeMicroredViewModel m, int idMicrored, int? filtroIpress)
    {
        var ipress = await _context.IpressList.AsNoTracking()
            .Where(x => x.IdMicrored == idMicrored)
            .Select(x => new DashboardOpcionVm { Id = x.IdIpress, Nombre = x.Nombre })
            .ToListAsync();

        return new CredDashboardApiVm
        {
            Rol = "JefeMicrored",
            Titulo = "Panel microred",
            Subtitulo = m.NombreMicrored,
            Metricas = MetricasComunes(m.TotalPacientes, m.ControlesEsteMes, m.ControlesVencidos, m.PacientesConAnemia),
            Tabla = m.PorIpress.Select(ip => new DashboardTablaFilaVm
            {
                Nombre = ip.NombreIpress,
                Pacientes = ip.TotalPacientes,
                ControlesMes = ip.ControlesEsteMes,
                Alertas = ip.PacientesConAnemia,
                Nivel = 0
            }).ToList(),
            Vencidos = m.Alertas.Where(a => a.DiasVencido > 0).Select(MapAlerta).ToList(),
            Proximos = m.Alertas.Where(a => a.DiasRestantes.HasValue).Select(MapAlerta).ToList(),
            Filtros = new DashboardFiltrosVm { IpressId = filtroIpress, Ipress = ipress }
        };
    }

    private static Task<CredDashboardApiVm> MapearEnfermeroApiAsync(DashboardEnfermeroViewModel m, string rol)
    {
        return Task.FromResult(new CredDashboardApiVm
        {
            Rol = rol,
            Titulo = "Panel de trabajo",
            Subtitulo = m.NombreIpress,
            Metricas =
            [
                new() { Label = "Pacientes", Valor = m.TotalPacientes, Tono = "blue" },
                new() { Label = "Ctrl. mes", Valor = m.ControlesEsteMes, Tono = "green" },
                new() { Label = "Vencidos", Valor = m.ControlesVencidos, Tono = "red" },
                new() { Label = "Anemia", Valor = m.PacientesConAnemia, Tono = "amber" },
                new() { Label = "Hoy", Valor = m.ControlesHoy, Tono = "green" },
                new() { Label = "Próx. 7d", Valor = m.ControlesProximos7Dias, Tono = "amber" }
            ],
            Tabla = m.PorGrupoEdad
                .OrderBy(kv => kv.Key)
                .Select(kv => new DashboardTablaFilaVm
                {
                    Nombre = kv.Key,
                    Pacientes = kv.Value,
                    ControlesMes = 0,
                    Alertas = 0
                }).ToList(),
            TendenciaMensual = m.TendenciaMensual.Select(t => new DashboardGraficoPuntoVm
            {
                Label = t.Mes,
                Valor = t.Controles
            }).ToList(),
            DistribucionEdad = m.PorGrupoEdad.Select(kv => new DashboardGraficoPuntoVm { Label = kv.Key, Valor = kv.Value }).ToList(),
            DistribucionSexo = m.PorSexo.Select(kv => new DashboardGraficoPuntoVm { Label = kv.Key, Valor = kv.Value }).ToList(),
            TendenciaSemanal = m.TendenciaSemanal.Select(kv => new DashboardGraficoPuntoVm { Label = kv.Key, Valor = kv.Value }).ToList(),
            Vencidos = m.ControlesVencidosLista.Select(MapAlerta).ToList(),
            Proximos = m.ControlesProximosLista.Select(MapAlerta).ToList(),
            Anemia = m.AnemiaActivaLista.Select(MapAlerta).ToList(),
            ControlesRecientes = m.ControlesRecientes.Select(c => new DashboardControlRecienteVm
            {
                IdPaciente = c.IdPaciente,
                Nombre = c.NombreCompleto,
                Dni = c.Dni,
                Fecha = c.FechaControl.ToString("dd/MM/yy"),
                Grupo = c.GrupoEdad,
                NumeroControl = c.NumeroControl
            }).ToList(),
            Acciones =
            [
                new() { Label = "Registro CRED", Url = "/Paciente", Tono = "primary" },
                new() { Label = "Nuevo paciente", Url = "/Paciente/Crear", Tono = "ghost" },
                new() { Label = "Calendario", Url = "/Calendario", Tono = "ghost" },
                new() { Label = "Inmunizaciones", Url = "/Inmunizaciones", Tono = "ghost" }
            ]
        });
    }

    private static List<DashboardMetricaVm> MetricasComunes(
        int pacientes, int controles, int vencidos, int anemia) =>
    [
        new() { Label = "Pacientes", Valor = pacientes, Tono = "blue" },
        new() { Label = "Ctrl. mes", Valor = controles, Tono = "green" },
        new() { Label = "Vencidos", Valor = vencidos, Tono = "red" },
        new() { Label = "Anemia", Valor = anemia, Tono = "amber" }
    ];

    private static List<DashboardTablaFilaVm> TablaDesdeMicrored(List<EstadisticaMicrored> micros)
    {
        var filas = new List<DashboardTablaFilaVm>();
        foreach (var m in micros)
        {
            filas.Add(new DashboardTablaFilaVm
            {
                Nombre = m.NombreMicrored,
                Pacientes = m.TotalPacientes,
                ControlesMes = m.ControlesEsteMes,
                Alertas = m.ControlesVencidos,
                EsGrupo = true,
                Nivel = 0
            });
            filas.AddRange(m.PorIpress.Select(ip => new DashboardTablaFilaVm
            {
                Nombre = ip.NombreIpress,
                Pacientes = ip.TotalPacientes,
                ControlesMes = ip.ControlesEsteMes,
                Alertas = ip.PacientesConAnemia,
                Nivel = 1
            }));
        }
        return filas;
    }

    private static DashboardAlertaVm MapAlerta(AlertaItem a) => new()
    {
        IdPaciente = a.IdPaciente,
        Nombre = a.NombreCompleto,
        Dni = a.Dni,
        Detalle = a.Detalle,
        Badge = a.Badge == "danger" ? "danger" : a.Badge == "warning" ? "warn" : "info",
        Fecha = a.Fecha?.ToString("dd/MM/yyyy"),
        Dias = a.DiasVencido ?? a.DiasRestantes
    };

    private sealed record AlcanceFiltro(int? IdRed, int? IdMicrored, int? IdIpress);

    private sealed class IpressStatRow
    {
        public int IdMicrored { get; init; }
        public string NombreMicrored { get; init; } = "";
        public int IdIpress { get; init; }
        public string NombreIpress { get; init; } = "";
        public int Pacientes { get; set; }
        public int ControlesMes { get; set; }
        public int Anemia { get; set; }
    }
}
