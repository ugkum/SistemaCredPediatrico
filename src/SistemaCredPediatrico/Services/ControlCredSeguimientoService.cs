using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Models.ViewModels;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services.CredCalidad;

namespace SistemaCredPediatrico.Services;

public class ControlCredSeguimientoService : IControlCredSeguimientoService
{
    private const int MaxPacientes = 500;
    private const int MaxNominalPorPaciente = 200;

    private readonly DatabaseContext _context;

    public ControlCredSeguimientoService(DatabaseContext context) => _context = context;

    public ControlCredSeguimientoContextoVm ObtenerContexto(HisAlcance alcance, string? rol)
    {
        var hoy = DateTime.Today;
        var limite5 = LimiteNacimientoCred(hoy);
        return new ControlCredSeguimientoContextoVm
        {
            Rol = rol ?? "",
            AlcanceTexto = HisNominalAlcanceHelper.TextoAlcance(alcance, null, null),
            FnacDesdeDefault = limite5.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FnacHastaDefault = hoy.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            MostrarDetalleEstablecimiento = rol is "Enterprise" or "JefeRed" or "Informatica" or "SuperAdmin",
            Columnas = MapColumnas()
        };
    }

    public async Task<ControlCredSeguimientoPaginaVm> ListarAsync(
        HisAlcance alcance,
        string? busqueda,
        DateTime? fnacDesde,
        DateTime? fnacHasta,
        int pagina,
        int tamano,
        int? filtroMicrored,
        int? filtroIpress,
        bool sinPaginacion = false)
    {
        pagina = Math.Max(1, pagina);
        tamano = sinPaginacion ? MaxPacientes : Math.Clamp(tamano, 10, 50);
        busqueda = busqueda?.Trim();
        var modoBusqueda = !string.IsNullOrWhiteSpace(busqueda) && busqueda.Length >= 2;
        var (desde, hasta) = NormalizarRangoNacimiento(fnacDesde, fnacHasta);

        var (idRed, idMicrored, idIpress) = ResolverFiltros(alcance, filtroMicrored, filtroIpress);

        List<long> pacIdsPagina;
        int total;

        if (modoBusqueda)
        {
            var esDni = busqueda!.All(char.IsDigit);
            var pacIds = await HisStagingLookupHelper.BuscarIdsPacienteAsync(
                _context, esDni ? busqueda : null, esDni ? null : busqueda);
            if (pacIds.Count == 0)
                return Vacio(pagina, tamano, desde, hasta, true);

            var idsOrdenados = await OrdenarPacientesPorNombreAsync(pacIds.ToList());
            total = idsOrdenados.Count;
            pacIdsPagina = sinPaginacion
                ? idsOrdenados
                : idsOrdenados.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        }
        else
        {
            var idsNac = await ObtenerPacientesPorNacimientoAsync(
                alcance, desde, hasta, filtroMicrored, filtroIpress);
            if (idsNac.Count == 0)
                return Vacio(pagina, tamano, desde, hasta, false);

            var idsOrdenados = await OrdenarPacientesPorNombreAsync(idsNac);
            total = idsOrdenados.Count;
            pacIdsPagina = sinPaginacion
                ? idsOrdenados
                : idsOrdenados.Skip((pagina - 1) * tamano).Take(tamano).ToList();
        }

        if (pacIdsPagina.Count == 0)
            return Vacio(pagina, tamano, desde, hasta, modoBusqueda);

        var nominal = await CargarNominalCredPacientesAsync(pacIdsPagina, idRed, idMicrored, idIpress);
        var items = await ConstruirFilasAsync(nominal, pacIdsPagina);
        var totalControles = items.Sum(f => f.ControlesRealizados);

        return new ControlCredSeguimientoPaginaVm
        {
            Total = total,
            Pagina = pagina,
            Tamano = tamano,
            TotalControles = totalControles,
            FnacDesde = desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FnacHasta = hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ModoBusqueda = modoBusqueda,
            Columnas = MapColumnas(),
            Items = items
        };
    }

    private async Task<List<long>> ObtenerPacientesPorNacimientoAsync(
        HisAlcance alcance,
        DateTime fnacDesde,
        DateTime fnacHasta,
        int? filtroMicrored,
        int? filtroIpress)
    {
        var hoy = DateTime.Today;
        var limite5 = LimiteNacimientoCred(hoy);

        var q = _context.HisPacientesStaging.AsNoTracking()
            .Where(p => p.FechaNacimiento >= fnacDesde && p.FechaNacimiento <= fnacHasta)
            .Where(p => p.FechaNacimiento >= limite5);

        if (alcance.UsaWorkspace)
        {
            if (!alcance.IdWorkspace.HasValue) return [];
            q = q.Where(p => p.IdWorkspace == alcance.IdWorkspace);
        }
        else
        {
            q = q.Where(p => p.IdWorkspace == null);

            if (alcance.EsSuperAdmin && !filtroMicrored.HasValue && !filtroIpress.HasValue)
            {
                // Toda la organización
            }
            else
            {
                var (idRed, idMicrored, idIpress) = HisNominalAlcanceHelper.ResolverFiltros(
                    alcance, filtroMicrored, filtroIpress);
                var estIds = await HisNominalAlcanceHelper.ObtenerEstablecimientosAlcanceAsync(
                    _context, idRed, idMicrored, idIpress);
                if (estIds.Count == 0) return [];
                q = q.Where(p => estIds.Contains(p.IdEstablecimiento));
            }
        }

        return await q.Select(p => p.IdPacienteHis).Distinct().ToListAsync();
    }

    private static DateTime LimiteNacimientoCred(DateTime hoy) => hoy.AddYears(-5).AddDays(1);

    private static (DateTime Desde, DateTime Hasta) NormalizarRangoNacimiento(
        DateTime? fnacDesde, DateTime? fnacHasta)
    {
        var hoy = DateTime.Today;
        var limite5 = LimiteNacimientoCred(hoy);
        var desde = fnacDesde?.Date ?? limite5;
        var hasta = fnacHasta?.Date ?? hoy;
        if (hasta > hoy) hasta = hoy;
        if (desde < limite5) desde = limite5;
        if (desde > hasta) desde = hasta;
        return (desde, hasta);
    }

    private async Task<List<long>> OrdenarPacientesPorNombreAsync(List<long> ids)
    {
        var pacMap = await CargarPacientesAsync(ids);
        return ids
            .OrderBy(id =>
            {
                if (!pacMap.TryGetValue(id, out var p) || p == null) return $"zzzz{id}";
                return TextSanitizer.Persona(p.ApellidoPaterno, p.ApellidoMaterno, p.Nombres);
            })
            .ToList();
    }

    private async Task<List<HisNominalStaging>> CargarNominalCredPacientesAsync(
        List<long> pacIds, int? idRed, int? idMicrored, int? idIpress)
    {
        var estIds = await ObtenerEstablecimientosAlcanceAsync(idRed, idMicrored, idIpress);

        var q = _context.HisNominalStaging.AsNoTracking()
            .Where(n => pacIds.Contains(n.IdPacienteHis))
            .Where(n =>
                n.CodigoItem == "99381" || n.CodigoItem == "99381.01" ||
                n.CodigoItem == "99382" || n.CodigoItem == "99383");

        if (TieneAlcanceRestrictivo(idRed, idMicrored, idIpress) && estIds.Count > 0)
            q = q.Where(n => estIds.Contains(n.IdEstablecimiento));

        return await q.OrderBy(n => n.FechaAtencion).Take(MaxPacientes * MaxNominalPorPaciente).ToListAsync();
    }

    private async Task<List<ControlCredFilaVm>> ConstruirFilasAsync(
        List<HisNominalStaging> nominal, List<long> pacIdsOrden)
    {
        var porPaciente = nominal.GroupBy(n => n.IdPacienteHis).ToDictionary(g => g.Key, g => g.ToList());
        var pacMap = await CargarPacientesAsync(pacIdsOrden);
        var estIds = nominal.Select(n => n.IdEstablecimiento)
            .Concat(pacMap.Values.Select(p => p.IdEstablecimiento))
            .Distinct()
            .ToList();
        var estMap = await CargarEstablecimientosAsync(estIds);
        var hoy = DateTime.Today;
        var filas = new List<ControlCredFilaVm>();

        foreach (var pacId in pacIdsOrden)
        {
            if (!porPaciente.TryGetValue(pacId, out var registros))
                registros = [];

            pacMap.TryGetValue(pacId, out var pac);
            var fnac = pac?.FechaNacimiento ?? hoy.AddMonths(-6);
            var (edadAnios, edadMeses, edadDias) = CredGrupoEdadHelper.EdadDesglosada(fnac, hoy);
            var edadMesesTotal = CredGrupoEdadHelper.CalcularEdadMeses(fnac, hoy);

            var ultima = registros.OrderByDescending(x => x.FechaAtencion).FirstOrDefault();
            (string? Nombre, string? Microred) estUlt = default;
            if (ultima != null)
                estMap.TryGetValue(ultima.IdEstablecimiento, out estUlt);
            else if (pac != null)
                estMap.TryGetValue(pac.IdEstablecimiento, out estUlt);

            var nombre = pac == null
                ? $"Paciente HIS {pacId}"
                : TextSanitizer.Persona(pac.ApellidoPaterno, pac.ApellidoMaterno, pac.Nombres);

            var fila = new ControlCredFilaVm
            {
                IdPacienteHis = pacId,
                Dni = pac?.NumeroDocumento,
                HistoriaClinica = pac?.HistoriaClinica,
                NombreCompleto = nombre,
                FechaNacimiento = fnac.ToString("yyyy-MM-dd"),
                Sexo = pac?.Genero,
                EdadAnios = edadAnios,
                EdadMeses = edadMeses,
                EdadDias = edadDias,
                EdadTexto = FormatearEdad(edadMesesTotal, fnac, hoy),
                MicroredActual = estUlt.Microred,
                IpressActual = estUlt.Nombre,
                ControlesEsperados = ControlesEsperadosPorEdad(edadMesesTotal)
            };

            foreach (var col in CoquitoControlCredCatalog.Columnas)
                fila.Celdas[col.Clave] = new ControlCredCeldaVm();

            var porClave = new Dictionary<string, List<HisNominalStaging>>();
            foreach (var n in registros)
            {
                var edadMesesAtencion = EdadMesesAtencion(n, fnac);
                var edadDiasAtencion = EdadDiasAtencion(n, fnac);
                var clave = CoquitoControlCredCatalog.ResolverColumna(
                    n.CodigoItem, n.ValorLab, edadMesesAtencion, edadDiasAtencion);
                if (clave == null || !fila.Celdas.ContainsKey(clave)) continue;

                if (!porClave.TryGetValue(clave, out var lista))
                {
                    lista = [];
                    porClave[clave] = lista;
                }
                lista.Add(n);
            }

            foreach (var (clave, lista) in porClave)
            {
                var principal = lista.OrderByDescending(x => x.FechaAtencion).First();
                estMap.TryGetValue(principal.IdEstablecimiento, out var est);
                var (lote, pagina, registro) = CoquitoTrazabilidadHelper.Resolver(
                    principal.CodigoLote, principal.NumeroPagina, principal.NumeroRegistro,
                    principal.IdImportacion, principal.IdCorrelativo, 0, 0);

                var duplicadosDetalle = lista.Count > 1
                    ? lista.OrderByDescending(x => x.FechaAtencion).Select(n =>
                    {
                        var (l, p, r) = CoquitoTrazabilidadHelper.Resolver(
                            n.CodigoLote, n.NumeroPagina, n.NumeroRegistro,
                            n.IdImportacion, n.IdCorrelativo, 0, 0);
                        return $"{n.FechaAtencion:dd/MM/yy} · {CoquitoTrazabilidadHelper.Formatear(l, p, r)}";
                    }).ToList()
                    : null;

                fila.Celdas[clave] = new ControlCredCeldaVm
                {
                    Realizado = true,
                    Valor = principal.FechaAtencion.ToString("dd/MM/yy", CultureInfo.InvariantCulture),
                    Fecha = principal.FechaAtencion.ToString("yyyy-MM-dd"),
                    Ipress = est.Nombre,
                    Microred = est.Microred,
                    CodigoCred = principal.CodigoItem,
                    CantidadDuplicados = lista.Count,
                    Lote = lote,
                    Pagina = pagina > 0 ? pagina : null,
                    Registro = registro > 0 ? registro : null,
                    Hoja = principal.NumeroPagina,
                    Trazabilidad = CoquitoTrazabilidadHelper.Formatear(lote, pagina, registro),
                    DuplicadosDetalle = duplicadosDetalle
                };
            }

            fila.ControlesRealizados = fila.Celdas.Values.Count(c => c.Realizado);
            filas.Add(fila);
        }

        await EnriquecerDesdeControlesAsync(filas);

        foreach (var fila in filas)
        {
            if (string.IsNullOrEmpty(fila.FechaNacimiento)) continue;
            var fnacMarca = DateTime.Parse(fila.FechaNacimiento, CultureInfo.InvariantCulture);
            fila.ControlesRealizados = fila.Celdas.Values.Count(c => c.Realizado);
            MarcarEstadosCeldas(fila, fnacMarca, hoy);
            ValidarCalidadCeldas(fila, fnacMarca);
        }

        return filas;
    }

    private async Task EnriquecerDesdeControlesAsync(List<ControlCredFilaVm> filas)
    {
        var dnis = filas.Where(f => !string.IsNullOrWhiteSpace(f.Dni)).Select(f => f.Dni!.Trim()).Distinct().ToList();
        if (dnis.Count == 0) return;

        var controles = await _context.ControlIntegrados.AsNoTracking()
            .Include(c => c.Paciente)
            .ThenInclude(p => p!.Ipress)
            .ThenInclude(i => i!.Microred)
            .Where(c => c.Paciente != null && c.Paciente.Dni != null && dnis.Contains(c.Paciente.Dni))
            .Where(c => c.GrupoEdad != null)
            .ToListAsync();

        var porDni = controles
            .Where(c => !string.IsNullOrEmpty(c.Paciente!.Dni))
            .GroupBy(c => c.Paciente!.Dni!)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var fila in filas)
        {
            if (string.IsNullOrWhiteSpace(fila.Dni) || !porDni.TryGetValue(fila.Dni, out var ctrls)) continue;
            var fnac = string.IsNullOrEmpty(fila.FechaNacimiento)
                ? DateTime.Today
                : DateTime.Parse(fila.FechaNacimiento, CultureInfo.InvariantCulture);

            foreach (var c in ctrls.OrderBy(x => x.FechaControl))
            {
                var codigo = MapGrupoACodigo(c.GrupoEdad, c.NumeroControl, fnac, c.FechaControl);
                if (codigo == null) continue;

                var edadMeses = CredGrupoEdadHelper.CalcularEdadMeses(fnac, c.FechaControl);
                var clave = CoquitoControlCredCatalog.ResolverColumna(
                    codigo.Value.codigo, codigo.Value.lab, edadMeses, null);
                if (clave == null || !fila.Celdas.TryGetValue(clave, out var cel) || cel.Realizado) continue;

                var ipress = c.Paciente?.Ipress?.Nombre;
                var micro = c.Paciente?.Ipress?.Microred?.Nombre;

                fila.Celdas[clave] = new ControlCredCeldaVm
                {
                    Realizado = true,
                    Valor = c.FechaControl.ToString("dd/MM/yy", CultureInfo.InvariantCulture),
                    Fecha = c.FechaControl.ToString("yyyy-MM-dd"),
                    Ipress = ipress,
                    Microred = micro,
                    CodigoCred = codigo.Value.codigo
                };
            }

            fila.ControlesRealizados = fila.Celdas.Values.Count(v => v.Realizado);
        }
    }

    private static void MarcarEstadosCeldas(ControlCredFilaVm fila, DateTime fnac, DateTime refDate)
    {
        foreach (var col in CoquitoControlCredCatalog.Columnas)
        {
            if (!fila.Celdas.TryGetValue(col.Clave, out var cel)) continue;

            cel.VentanaTexto = CoquitoControlCredCatalog.FormatearVentana(fnac, col);

            if (cel.Realizado)
            {
                cel.Estado = "realizado";
                continue;
            }

            if (!CoquitoControlCredCatalog.VentanaYaInicio(fnac, refDate, col))
            {
                cel.Estado = "futuro";
                cel.Valor = null;
                cel.FechaEsperada = CoquitoControlCredCatalog.FechaIdealVentana(fnac, col)?
                    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                continue;
            }

            var limite = CoquitoControlCredCatalog.FechaLimiteVentana(fnac, col);
            var ideal = CoquitoControlCredCatalog.FechaIdealVentana(fnac, col);
            cel.FechaEsperada = (ideal ?? limite)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (CoquitoControlCredCatalog.VentanaVencida(fnac, refDate, col))
            {
                cel.Estado = "vencido";
                cel.Valor = (ideal ?? limite)?.ToString("dd/MM/yy", CultureInfo.InvariantCulture);
            }
            else
            {
                cel.Estado = "pendiente";
                cel.Valor = (ideal ?? limite)?.ToString("dd/MM/yy", CultureInfo.InvariantCulture);
            }
        }
    }

    private static void ValidarCalidadCeldas(ControlCredFilaVm fila, DateTime fnac)
    {
        DateTime? fechaAnterior = null;
        string? claveAnterior = null;

        foreach (var col in CoquitoControlCredCatalog.Columnas)
        {
            if (!fila.Celdas.TryGetValue(col.Clave, out var cel) || !cel.Realizado ||
                string.IsNullOrEmpty(cel.Fecha))
                continue;

            var fecha = DateTime.Parse(cel.Fecha, CultureInfo.InvariantCulture);
            var alertas = new List<string>();

            if (!CoquitoControlCredCatalog.FechaEnVentanaCoquito(fnac, fecha, col))
            {
                var ideal = CoquitoControlCredCatalog.FechaIdealVentana(fnac, col);
                alertas.Add(ideal.HasValue
                    ? $"Fuera de ventana COQUITO (debió ~{ideal.Value:dd/MM/yy})"
                    : "Fuera de ventana COQUITO");
            }

            if (fechaAnterior.HasValue && claveAnterior != null)
            {
                var esperado = CoquitoControlCredCatalog.IntervaloEsperadoDias(claveAnterior, col.Clave);
                if (esperado.HasValue)
                {
                    var dias = (fecha.Date - fechaAnterior.Value.Date).Days;
                    var tol = CoquitoControlCredCatalog.ToleranciaIntervaloDias(esperado.Value);
                    if (Math.Abs(dias - esperado.Value) > tol)
                    {
                        alertas.Add(
                            $"Intervalo {dias}d entre controles (esperado ~{esperado}d ±{tol})");
                    }
                }
            }

            if (alertas.Count > 0)
            {
                cel.AlertaFecha = true;
                cel.AlertaFechaTexto = string.Join(" · ", alertas);
            }

            fechaAnterior = fecha;
            claveAnterior = col.Clave;
        }
    }

    public async Task<byte[]> GenerarExcelAsync(
        HisAlcance alcance,
        string? busqueda,
        DateTime? fnacDesde,
        DateTime? fnacHasta,
        int? filtroMicrored,
        int? filtroIpress,
        string? alcanceTexto)
    {
        var data = await ListarAsync(
            alcance, busqueda, fnacDesde, fnacHasta, 1, MaxPacientes, filtroMicrored, filtroIpress, sinPaginacion: true);
        return ControlCredExcelExportHelper.Generar(data, alcanceTexto);
    }

    private static (string codigo, string? lab)? MapGrupoACodigo(
        string grupo, int numeroControl, DateTime fnac, DateTime fechaControl)
    {
        var meses = CredGrupoEdadHelper.CalcularEdadMeses(fnac, fechaControl);
        return grupo switch
        {
            "Recién Nacido" => ("99381.01", numeroControl.ToString(CultureInfo.InvariantCulture)),
            "Menor 1 año" => ("99381", numeroControl.ToString(CultureInfo.InvariantCulture)),
            "1 año" => ("99382", numeroControl.ToString(CultureInfo.InvariantCulture)),
            "2 años" or "3 años" or "4 años" => ("99382", numeroControl >= 2 ? "2" : "1"),
            "5 años" => ("99383", "1"),
            _ when meses < 1 => ("99381.01", numeroControl.ToString(CultureInfo.InvariantCulture)),
            _ when meses < 12 => ("99381", Math.Min(numeroControl, 7).ToString(CultureInfo.InvariantCulture)),
            _ when meses < 24 => ("99382", numeroControl.ToString(CultureInfo.InvariantCulture)),
            _ when meses < 60 => ("99382", numeroControl >= 2 ? "2" : "1"),
            _ => ("99383", "1")
        };
    }

    private static int ControlesEsperadosPorEdad(int edadMeses) => edadMeses switch
    {
        < 1 => 3,
        < 12 => 3 + Math.Min(7, Math.Max(1, edadMeses)),
        < 24 => 10 + Math.Min(4, (edadMeses - 11) / 3 + 1),
        < 60 => 14 + (edadMeses - 23) / 6,
        _ => CoquitoControlCredCatalog.Columnas.Count
    };

    private static int? EdadMesesAtencion(HisNominalStaging n, DateTime fnac)
    {
        if (string.Equals(n.TipoEdad, "M", StringComparison.OrdinalIgnoreCase)) return n.EdadReg;
        if (string.Equals(n.TipoEdad, "A", StringComparison.OrdinalIgnoreCase)) return n.EdadReg * 12;
        return CredGrupoEdadHelper.CalcularEdadMeses(fnac, n.FechaAtencion);
    }

    private static int? EdadDiasAtencion(HisNominalStaging n, DateTime fnac)
    {
        if (string.Equals(n.TipoEdad, "D", StringComparison.OrdinalIgnoreCase)) return n.EdadReg;
        return (int)(n.FechaAtencion.Date - fnac.Date).TotalDays;
    }

    private static List<ControlCredColumnaVm> MapColumnas() =>
        CoquitoControlCredCatalog.Columnas.Select(c => new ControlCredColumnaVm
        {
            Clave = c.Clave,
            Etiqueta = c.Etiqueta,
            Grupo = c.Grupo
        }).ToList();

    private static ControlCredSeguimientoPaginaVm Vacio(
        int pagina, int tamano, DateTime fnacDesde, DateTime fnacHasta, bool modoBusqueda) =>
        new()
        {
            Pagina = pagina,
            Tamano = tamano,
            FnacDesde = fnacDesde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            FnacHasta = fnacHasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ModoBusqueda = modoBusqueda,
            Columnas = MapColumnas()
        };

    private async Task<Dictionary<long, HisPacienteStaging>> CargarPacientesAsync(List<long> ids)
    {
        var map = new Dictionary<long, HisPacienteStaging>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisPacientesStaging.AsNoTracking()
                .Where(p => lote.Contains(p.IdPacienteHis)).ToListAsync();
            foreach (var p in rows) map.TryAdd(p.IdPacienteHis, p);
        }
        return map;
    }

    private async Task<Dictionary<int, (string? Nombre, string? Microred)>> CargarEstablecimientosAsync(List<int> ids)
    {
        var map = new Dictionary<int, (string?, string?)>();
        foreach (var lote in ids.Chunk(500))
        {
            var rows = await _context.HisEstablecimientos.AsNoTracking()
                .Where(e => lote.Contains(e.IdEstablecimientoHis)).ToListAsync();
            foreach (var e in rows)
                map.TryAdd(e.IdEstablecimientoHis, (e.Nombre, e.MicroRed));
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

    private static (int? IdRed, int? IdMicrored, int? IdIpress) ResolverFiltros(
        HisAlcance alcance, int? filtroMicrored, int? filtroIpress)
    {
        if (filtroIpress.HasValue) return (alcance.IdRed, filtroMicrored ?? alcance.IdMicrored, filtroIpress);
        if (filtroMicrored.HasValue) return (alcance.IdRed, filtroMicrored, null);
        return (alcance.IdRed, alcance.IdMicrored, alcance.IdIpress);
    }

    private static bool TieneAlcanceRestrictivo(int? idRed, int? idMicrored, int? idIpress) =>
        idRed.HasValue || idMicrored.HasValue || idIpress.HasValue;

    private static string FormatearEdad(int meses, DateTime fnac, DateTime refDate)
    {
        var dias = (int)(refDate.Date - fnac.Date).TotalDays;
        if (dias < 30) return $"{dias}d";
        if (meses < 12) return $"{meses}M";
        var anios = meses / 12;
        var mRest = meses % 12;
        return mRest == 0 ? $"{anios}a" : $"{anios}a {mRest}M";
    }
}
