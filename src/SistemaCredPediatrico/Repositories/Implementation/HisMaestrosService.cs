using System.Text;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisMaestrosService : IHisMaestrosService
{
    public const string CarpetaDefault = @"c:\HISMINSA\MaestrosHisCsv";
    private const int BatchSize = 1000;

    private readonly DatabaseContext _context;
    private readonly IHisCatalogoService _catalogoService;
    private readonly string _carpetaCsv;

    public HisMaestrosService(
        DatabaseContext context,
        IHisCatalogoService catalogoService,
        IConfiguration configuration)
    {
        _context = context;
        _catalogoService = catalogoService;
        _carpetaCsv = configuration["HisMaestros:CarpetaCsv"] ?? CarpetaDefault;
    }

    public string CarpetaCsv => _carpetaCsv;

    public async Task<bool> EstanCargadosAsync() =>
        await _context.HisEstablecimientos.AnyAsync() &&
        await _catalogoService.EstaCargadoAsync();

    public async Task<HisMaestrosCarga?> ObtenerUltimaCargaAsync() =>
        await _context.HisMaestrosCargas.OrderByDescending(c => c.FechaCarga).FirstOrDefaultAsync();

    public async Task<HisMaestrosCarga?> ObtenerCargaAsync(int id) =>
        await _context.HisMaestrosCargas.FindAsync(id);

    public async Task<HisMaestrosCarga?> ObtenerCargaActivaAsync() =>
        await _context.HisMaestrosCargas
            .Where(c => c.Estado == "En proceso")
            .OrderByDescending(c => c.FechaCarga)
            .FirstOrDefaultAsync();

    public async Task<bool> CancelarCargaActivaAsync(string? motivo = null)
    {
        var activa = await ObtenerCargaActivaAsync();
        if (activa == null) return false;

        activa.Estado = "Error";
        activa.FaseActual = "Cancelado";
        activa.MensajeError = motivo ?? "Cancelado por el usuario";
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<HisMaestrosCarga> IniciarCargaAsync(string? usuario = null)
    {
        var registro = new HisMaestrosCarga
        {
            Usuario = usuario,
            Estado = "En proceso",
            FaseActual = "Iniciando carga...",
            ProgresoPorcentaje = 0
        };
        _context.HisMaestrosCargas.Add(registro);
        await _context.SaveChangesAsync();
        return registro;
    }

    public async Task EjecutarCargaAsync(int idCarga, string? carpeta = null)
    {
        var registro = await _context.HisMaestrosCargas.FindAsync(idCarga)
            ?? throw new InvalidOperationException($"Carga de maestros #{idCarga} no encontrada.");
        carpeta ??= _carpetaCsv;
        var log = new StringBuilder();

        try
        {
            await ActualizarFaseAsync(registro, "Cargando UPS...", 10);
            registro.Ups = await _catalogoService.CargarUpsAsync(Path.Combine(carpeta, "MAESTRO_HIS_UPS.csv"));
            log.AppendLine($"UPS: {registro.Ups}");

            await ActualizarFaseAsync(registro, "Cargando CPMS/CIE (puede tardar)...", 30);
            registro.Cpms = await CargarCpmsForzadoAsync(Path.Combine(carpeta, "MAESTRO_HIS_CIE_CPMS.csv"));
            log.AppendLine($"CPMS/CIE: {registro.Cpms}");

            await ActualizarFaseAsync(registro, "Cargando establecimientos IPRESS...", 55);
            registro.Establecimientos = await CargarEstablecimientosAsync(Path.Combine(carpeta, "MAESTRO_HIS_ESTABLECIMIENTO.csv"));
            log.AppendLine($"Establecimientos: {registro.Establecimientos}");

            await ActualizarFaseAsync(registro, "Cargando catálogos auxiliares...", 85);
            var catalogos = 0;
            catalogos += await CargarCatalogoSimpleAsync("TIPO_DOC", Path.Combine(carpeta, "MAESTRO_HIS_TIPO_DOC.csv"),
                "Id_Tipo_Documento", "Descripcion_Tipo_Documento", extra: "Abrev_Tipo_Doc");
            catalogos += await CargarCatalogoSimpleAsync("ETNIA", Path.Combine(carpeta, "MAESTRO_HIS_ETNIA.csv"),
                "Id_Etnia", "Descripcion_Etnia");
            catalogos += await CargarCatalogoSimpleAsync("PAIS", Path.Combine(carpeta, "MAESTRO_HIS_PAIS.csv"),
                "Id_Pais", "Descripcion_Pais");
            catalogos += await CargarCatalogoSimpleAsync("PROFESION", Path.Combine(carpeta, "MAESTRO_HIS_PROFESION.csv"),
                "Id_Profesion", "Descripcion_Profesion", extra: "Id_Colegio");
            catalogos += await CargarCatalogoSimpleAsync("COLEGIO", Path.Combine(carpeta, "MAESTRO_HIS_COLEGIO.csv"),
                "Id_Colegio", "Descripcion_Colegio");
            catalogos += await CargarCatalogoSimpleAsync("FINANCIADOR", Path.Combine(carpeta, "MAESTRO_HIS_FINANCIADOR.csv"),
                "Id_Financiador", "Descripcion_Financiador");
            catalogos += await CargarCatalogoSimpleAsync("CONDICION_CONTRATO", Path.Combine(carpeta, "MAESTRO_HIS_CONDICION_CONTRATO.csv"),
                "Id_Condicion", "Descripcion_Condicion");
            catalogos += await CargarCatalogoSimpleAsync("OTRA_CONDICION", Path.Combine(carpeta, "MAESTRO_HIS_OTRA_CONDICION.csv"),
                "Id_Otra_Condicion", "Descripcion_Otra_Condicion");
            catalogos += await CargarCatalogoSimpleAsync("ACTIVIDAD_HIS", Path.Combine(carpeta, "MAESTRO_HIS_ACTIVIDAD_HIS.csv"),
                "Id_Actividad_His", "Descripcion_Actividad_His", estado: "Fg_Estado");

            registro.Catalogos = catalogos;
            log.AppendLine($"Catálogos auxiliares: {catalogos}");

            registro.Estado = "Completado";
            registro.FaseActual = "Carga completada";
            registro.ProgresoPorcentaje = 100;
            registro.Detalle = log.ToString();
        }
        catch (Exception ex)
        {
            registro.Estado = "Error";
            registro.FaseActual = "Error en la carga";
            registro.MensajeError = ObtenerMensajeCompleto(ex);
            registro.Detalle = log.AppendLine(ex.ToString()).ToString();
        }

        await _context.SaveChangesAsync();
    }

    private async Task ActualizarFaseAsync(HisMaestrosCarga registro, string fase, int progreso)
    {
        registro.FaseActual = fase;
        registro.ProgresoPorcentaje = progreso;
        await _context.SaveChangesAsync();
    }

    public async Task<string> ObtenerDescripcionCatalogoAsync(string categoria, string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return "—";
        codigo = codigo.Trim();
        var item = await _context.HisCatalogoItems
            .FirstOrDefaultAsync(c => c.Categoria == categoria && c.Codigo == codigo);
        return item?.Descripcion ?? codigo;
    }

    public async Task<HisMaestrosCarga> CargarTodosAsync(string? carpeta = null, string? usuario = null)
    {
        var registro = await IniciarCargaAsync(usuario);
        await EjecutarCargaAsync(registro.Id, carpeta);
        return (await _context.HisMaestrosCargas.FindAsync(registro.Id))!;
    }

    private async Task<int> CargarCpmsForzadoAsync(string ruta)
    {
        if (!File.Exists(ruta)) return await _catalogoService.CargarCpmsAsync();
        await _context.HisCatalogoCpms.ExecuteDeleteAsync();
        return await _catalogoService.CargarCpmsAsync(ruta);
    }

    private async Task<int> CargarEstablecimientosAsync(string ruta)
    {
        if (!File.Exists(ruta)) return 0;

        var batch = new List<HisEstablecimiento>();
        await using var stream = File.OpenRead(ruta);
        foreach (var row in HisCsvReader.LeerFilas(stream))
        {
            var id = HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Establecimiento"));
            if (id == 0) continue;

            var codigoUnico = HisCsvReader.Obtener(row, "Codigo_Unico");
            var renipress = NormalizarRenipress(codigoUnico);

            batch.Add(new HisEstablecimiento
            {
                IdEstablecimientoHis = id,
                Nombre = Truncar(HisCsvReader.Obtener(row, "Nombre_Establecimiento"), 300),
                Ubigeo = Truncar(HisCsvReader.Obtener(row, "Ubigueo_Establecimiento", "Ubigeo_Establecimiento"), 6),
                Disa = Truncar(HisCsvReader.Obtener(row, "Disa"), 50),
                Red = Truncar(HisCsvReader.Obtener(row, "Red"), 100),
                MicroRed = Truncar(HisCsvReader.Obtener(row, "MicroRed", "Microred"), 100),
                CodigoUnico = Truncar(codigoUnico, 20),
                CodigoRenipress = renipress,
                Departamento = Truncar(HisCsvReader.Obtener(row, "Departamento"), 50),
                Provincia = Truncar(HisCsvReader.Obtener(row, "Provincia"), 50),
                Distrito = Truncar(HisCsvReader.Obtener(row, "Distrito"), 50),
                Categoria = Truncar(HisCsvReader.Obtener(row, "Categoria_Establecimiento"), 80)
            });

            if (batch.Count >= BatchSize)
            {
                await UpsertEstablecimientosAsync(batch);
                batch.Clear();
            }
        }
        if (batch.Count > 0) await UpsertEstablecimientosAsync(batch);

        return await _context.HisEstablecimientos.CountAsync();
    }

    private async Task UpsertEstablecimientosAsync(List<HisEstablecimiento> batch)
    {
        var ids = batch.Select(b => b.IdEstablecimientoHis).ToList();
        var existentes = await _context.HisEstablecimientos
            .Where(e => ids.Contains(e.IdEstablecimientoHis))
            .ToDictionaryAsync(e => e.IdEstablecimientoHis);

        foreach (var item in batch)
        {
            if (existentes.TryGetValue(item.IdEstablecimientoHis, out var est))
            {
                est.Nombre = item.Nombre;
                est.Ubigeo = item.Ubigeo;
                est.Disa = item.Disa;
                est.Red = item.Red;
                est.MicroRed = item.MicroRed;
                est.CodigoUnico = item.CodigoUnico;
                if (string.IsNullOrEmpty(est.CodigoRenipress))
                    est.CodigoRenipress = item.CodigoRenipress;
                est.Departamento = item.Departamento;
                est.Provincia = item.Provincia;
                est.Distrito = item.Distrito;
                est.Categoria = item.Categoria;
            }
            else
            {
                _context.HisEstablecimientos.Add(item);
            }
        }
        await _context.SaveChangesAsync();
    }

    private async Task<int> CargarCatalogoSimpleAsync(
        string categoria, string ruta, string colCodigo, string colDescripcion,
        string? extra = null, string? estado = null)
    {
        if (!File.Exists(ruta)) return 0;

        _context.HisCatalogoItems.RemoveRange(
            _context.HisCatalogoItems.Where(c => c.Categoria == categoria));

        var items = new List<HisCatalogoItem>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var stream = File.OpenRead(ruta);
        foreach (var row in HisCsvReader.LeerFilas(stream))
        {
            var codigo = HisCsvReader.Obtener(row, colCodigo);
            if (string.IsNullOrEmpty(codigo)) continue;
            codigo = Truncar(codigo, 30);
            if (!vistos.Add(codigo)) continue;
            items.Add(new HisCatalogoItem
            {
                Categoria = categoria,
                Codigo = codigo,
                Descripcion = Truncar(HisCsvReader.Obtener(row, colDescripcion), 300),
                Descripcion2 = extra != null ? Truncar(HisCsvReader.Obtener(row, extra), 150) : null,
                Estado = estado != null ? HisCsvReader.Obtener(row, estado) : null
            });
        }
        _context.HisCatalogoItems.AddRange(items);
        await _context.SaveChangesAsync();
        return items.Count;
    }

    private static string? NormalizarRenipress(string codigoUnico)
    {
        if (string.IsNullOrWhiteSpace(codigoUnico)) return null;
        var limpio = codigoUnico.Trim().TrimStart('0');
        return string.IsNullOrEmpty(limpio) ? codigoUnico.Trim() : limpio;
    }

    private static string Truncar(string s, int max) =>
        string.IsNullOrEmpty(s) ? string.Empty : s.Length <= max ? s : s[..max];

    private static string ObtenerMensajeCompleto(Exception ex)
    {
        var msg = ex.Message;
        var inner = ex.InnerException;
        while (inner != null)
        {
            msg += " → " + inner.Message;
            inner = inner.InnerException;
        }
        return msg;
    }
}
