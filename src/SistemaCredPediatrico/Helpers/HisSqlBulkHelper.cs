using System.Data;
using Microsoft.Data.SqlClient;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// Carga masiva a SQL Server (equivalente práctico a BULK INSERT desde la app).
/// </summary>
public static class HisSqlBulkHelper
{
    public static async Task BulkInsertAsync(
        string connectionString,
        string tableName,
        DataTable table,
        IReadOnlyDictionary<string, string>? columnMappings = null,
        int batchSize = 5000,
        CancellationToken cancellationToken = default)
    {
        if (table.Rows.Count == 0) return;

        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        using var bulk = new SqlBulkCopy(conn, SqlBulkCopyOptions.TableLock, null)
        {
            DestinationTableName = tableName,
            BatchSize = batchSize,
            BulkCopyTimeout = 0
        };

        if (columnMappings != null)
        {
            foreach (var kv in columnMappings)
                bulk.ColumnMappings.Add(kv.Key, kv.Value);
        }
        else
        {
            foreach (DataColumn col in table.Columns)
                bulk.ColumnMappings.Add(col.ColumnName, col.ColumnName);
        }

        await bulk.WriteToServerAsync(table, cancellationToken);
    }

    public static async Task FlushTableAsync(
        DataTable table,
        string connectionString,
        string tableName,
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        if (table.Rows.Count == 0) return;
        await BulkInsertAsync(connectionString, tableName, table, batchSize: batchSize, cancellationToken: cancellationToken);
        table.Clear();
    }
}
