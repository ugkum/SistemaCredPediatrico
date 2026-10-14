using System.Data;

namespace SistemaCredPediatrico.Helpers;

/// <summary>MAESTRO_HIS_CIE_CPMS.csv → HisCatalogoCpms vía SqlBulkCopy.</summary>
public static class HisCpmsBulkLoader
{
    public const int DefaultBatchSize = 5000;

    public static async Task<int> CargarAsync(
        Stream csv,
        string connectionString,
        int batchSize = DefaultBatchSize,
        CancellationToken cancellationToken = default)
    {
        var table = CrearTabla();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var total = 0;

        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            var codigo = HisCsvReader.Obtener(row, "Codigo_Item");
            if (string.IsNullOrEmpty(codigo)) continue;
            codigo = codigo.Length > 20 ? codigo[..20] : codigo;
            if (!vistos.Add(codigo)) continue;

            table.Rows.Add(
                codigo,
                Truncar(HisCsvReader.Obtener(row, "Descripcion_Item"), 300),
                NullStr(HisCsvReader.Obtener(row, "Fg_Tipo")),
                NullStr(HisCsvReader.Obtener(row, "Descripcion_Tipo_Item")));

            if (table.Rows.Count >= batchSize)
            {
                total += table.Rows.Count;
                await HisSqlBulkHelper.FlushTableAsync(table, connectionString, "HisCatalogoCpms", batchSize, cancellationToken);
            }
        }

        if (table.Rows.Count > 0)
        {
            total += table.Rows.Count;
            await HisSqlBulkHelper.FlushTableAsync(table, connectionString, "HisCatalogoCpms", batchSize, cancellationToken);
        }

        return total;
    }

    private static DataTable CrearTabla()
    {
        var dt = new DataTable();
        dt.Columns.Add("CodigoItem", typeof(string));
        dt.Columns.Add("Descripcion", typeof(string));
        dt.Columns.Add("TipoItem", typeof(string));
        dt.Columns.Add("TipoDescripcion", typeof(string));
        return dt;
    }

    private static string Truncar(string s, int max) =>
        string.IsNullOrEmpty(s) ? string.Empty : s.Length <= max ? s : s[..max];

    private static object NullStr(string? v) => string.IsNullOrEmpty(v) ? DBNull.Value : v;
}
