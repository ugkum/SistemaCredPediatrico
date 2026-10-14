using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Models.Domain.His;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisCatalogoService : IHisCatalogoService
{
    private readonly string _rutaUpsDefault;
    private readonly string _rutaCpmsDefault;
    private readonly string? _connectionString;
    private readonly bool _usarBulkCopy;
    private readonly int _bulkBatchSize;
    private const int BatchSize = 1000;

    private readonly DatabaseContext _context;

    public HisCatalogoService(DatabaseContext context, IConfiguration configuration)
    {
        _context = context;
        var carpeta = configuration["HisMaestros:CarpetaCsv"] ?? HisMaestrosService.CarpetaDefault;
        _rutaUpsDefault = Path.Combine(carpeta, "MAESTRO_HIS_UPS.csv");
        _rutaCpmsDefault = Path.Combine(carpeta, "MAESTRO_HIS_CIE_CPMS.csv");
        _connectionString = configuration.GetConnectionString("conexion");
        _usarBulkCopy = configuration.GetValue("HisMaestros:UsarBulkCopy", true);
        _bulkBatchSize = configuration.GetValue("HisMaestros:BulkCopyBatchSize", HisCpmsBulkLoader.DefaultBatchSize);
    }

    public async Task<int> CargarUpsAsync(string? rutaArchivo = null)
    {
        rutaArchivo ??= _rutaUpsDefault;
        if (!File.Exists(rutaArchivo)) return 0;

        _context.HisCatalogoUps.RemoveRange(_context.HisCatalogoUps);
        var items = new List<HisCatalogoUps>();
        await using var stream = File.OpenRead(rutaArchivo);
        foreach (var row in HisCsvReader.LeerFilas(stream))
        {
            var id = HisCsvReader.Obtener(row, "Id_Ups");
            if (string.IsNullOrEmpty(id)) continue;
            items.Add(new HisCatalogoUps
            {
                IdUps = id,
                Descripcion = HisCsvReader.Obtener(row, "Descripcion_Ups")
            });
        }
        _context.HisCatalogoUps.AddRange(items);
        await _context.SaveChangesAsync();
        return items.Count;
    }

    public async Task<int> CargarCpmsAsync(string? rutaArchivo = null)
    {
        rutaArchivo ??= _rutaCpmsDefault;
        if (!File.Exists(rutaArchivo)) return await CargarCpmsCredencialesAsync();

        if (await _context.HisCatalogoCpms.AnyAsync()) return await _context.HisCatalogoCpms.CountAsync();

        if (_usarBulkCopy && !string.IsNullOrWhiteSpace(_connectionString))
        {
            await using var bulkStream = File.OpenRead(rutaArchivo);
            return await HisCpmsBulkLoader.CargarAsync(bulkStream, _connectionString, _bulkBatchSize);
        }

        var batch = new List<HisCatalogoCpms>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var total = 0;
        await using var stream = File.OpenRead(rutaArchivo);
        foreach (var row in HisCsvReader.LeerFilas(stream))
        {
            var codigo = HisCsvReader.Obtener(row, "Codigo_Item");
            if (string.IsNullOrEmpty(codigo)) continue;
            codigo = codigo.Length > 20 ? codigo[..20] : codigo;
            if (!vistos.Add(codigo)) continue;

            batch.Add(new HisCatalogoCpms
            {
                CodigoItem = codigo,
                Descripcion = Truncar(HisCsvReader.Obtener(row, "Descripcion_Item"), 300),
                TipoItem = HisCsvReader.Obtener(row, "Fg_Tipo"),
                TipoDescripcion = HisCsvReader.Obtener(row, "Descripcion_Tipo_Item")
            });
            if (batch.Count >= BatchSize)
            {
                _context.HisCatalogoCpms.AddRange(batch);
                await _context.SaveChangesAsync();
                total += batch.Count;
                batch.Clear();
            }
        }
        if (batch.Count > 0)
        {
            _context.HisCatalogoCpms.AddRange(batch);
            await _context.SaveChangesAsync();
            total += batch.Count;
        }
        return total;
    }

    private async Task<int> CargarCpmsCredencialesAsync()
    {
        var credenciales = new Dictionary<string, string>
        {
            ["99381"] = "CRED MENOR DE 1 AÑO",
            ["99381.01"] = "CRED RECIÉN NACIDO",
            ["99382"] = "CRED 1 A 4 AÑOS",
            ["99383"] = "CRED 5 A 11 AÑOS",
            ["85018"] = "DOSAJE DE HEMOGLOBINA",
            ["85018.01"] = "HEMOGLOBINA CON HEMOGLOBINÓMETRO",
            ["99199.17"] = "SUPLEMENTACIÓN CON HIERRO (POLIMALTOSADO)",
            ["99199.26"] = "SULFATO FERROSO + ÁCIDO FÓLICO",
            ["99199.27"] = "VITAMINA A",
            ["99403.01"] = "CONSEJERÍA NUTRICIONAL",
            ["Z006"] = "IMC - ÍNDICE DE MASA CORPORAL",
            ["90585"] = "VACUNA BCG",
            ["90713"] = "VACUNA POLIO IPV",
            ["90722"] = "VACUNA PENTAVALENTE DPT-HVB-HIB",
            ["90670"] = "VACUNA NEUMOCOCO 13V",
            ["90681"] = "VACUNA ROTAVIRUS",
            ["90707"] = "VACUNA MMR",
            ["90657"] = "VACUNA INFLUENZA PEDIÁTRICA",
            ["90744"] = "VACUNA HEPATITIS B PEDIÁTRICA"
        };
        foreach (var kv in credenciales)
        {
            _context.HisCatalogoCpms.Add(new HisCatalogoCpms
            {
                CodigoItem = kv.Key,
                Descripcion = kv.Value,
                TipoItem = kv.Key.StartsWith("99") || kv.Key.StartsWith("85") ? "CP" : "CP"
            });
        }
        await _context.SaveChangesAsync();
        return credenciales.Count;
    }

    public async Task<string> ObtenerDescripcionCpmsAsync(string codigoItem)
    {
        if (string.IsNullOrWhiteSpace(codigoItem)) return "—";
        codigoItem = codigoItem.Trim();
        var item = await _context.HisCatalogoCpms.FindAsync(codigoItem);
        return item?.Descripcion ?? codigoItem;
    }

    public async Task<string> ObtenerDescripcionUpsAsync(string idUps)
    {
        if (string.IsNullOrWhiteSpace(idUps)) return "—";
        var item = await _context.HisCatalogoUps.FindAsync(idUps.Trim());
        return item != null ? $"{idUps} — {item.Descripcion}" : idUps;
    }

    public async Task<(int Ups, int Cpms)> ObtenerConteosAsync() =>
        (await _context.HisCatalogoUps.CountAsync(), await _context.HisCatalogoCpms.CountAsync());

    public async Task<bool> EstaCargadoAsync() =>
        await _context.HisCatalogoUps.AnyAsync();

    private static string Truncar(string s, int max) =>
        s.Length <= max ? s : s[..max];
}
