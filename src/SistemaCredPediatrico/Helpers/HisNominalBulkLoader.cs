using System.Data;

namespace SistemaCredPediatrico.Helpers;

/// <summary>
/// CSV nominal HIS → HisNominalStaging vía SqlBulkCopy (segundos vs minutos con EF).
/// </summary>
public static class HisNominalBulkLoader
{
    public const int DefaultBatchSize = 5000;

    public record ResultadoBulk(long FilasLeidas, long FilasInsertadas, IReadOnlyList<string> Encabezados);

    public static async Task<ResultadoBulk> CargarAsync(
        Stream csv,
        int idImportacion,
        string connectionString,
        int batchSize = DefaultBatchSize,
        CancellationToken cancellationToken = default)
    {
        if (csv.CanSeek) csv.Position = 0;
        var encabezados = HisCsvReader.LeerEncabezados(csv);
        if (csv.CanSeek) csv.Position = 0;

        var table = CrearTablaNominal();
        long leidas = 0;
        long insertadas = 0;

        foreach (var row in HisCsvReader.LeerFilas(csv))
        {
            leidas++;
            var idCita = HisCsvReader.ParseLong(HisCsvReader.ObtenerValor(row, "Id_Cita", "ID_CITA", "IdCita", "IDCITA"));
            if (idCita == 0) continue;

            table.Rows.Add(CrearFilaNominal(table, idImportacion, row));
            insertadas++;

            if (table.Rows.Count >= batchSize)
            {
                await HisSqlBulkHelper.FlushTableAsync(table, connectionString, "HisNominalStaging", batchSize, cancellationToken);
            }
        }

        if (table.Rows.Count > 0)
            await HisSqlBulkHelper.FlushTableAsync(table, connectionString, "HisNominalStaging", batchSize, cancellationToken);

        return new ResultadoBulk(leidas, insertadas, encabezados);
    }

    private static DataTable CrearTablaNominal()
    {
        var dt = new DataTable();
        dt.Columns.Add("IdImportacion", typeof(int));
        dt.Columns.Add("IdCita", typeof(long));
        dt.Columns.Add("Anio", typeof(int));
        dt.Columns.Add("Mes", typeof(int));
        dt.Columns.Add("Dia", typeof(int));
        dt.Columns.Add("FechaAtencion", typeof(DateTime));
        dt.Columns.Add("IdUps", typeof(string));
        dt.Columns.Add("IdEstablecimiento", typeof(int));
        dt.Columns.Add("IdPacienteHis", typeof(long));
        dt.Columns.Add("IdPersonalHis", typeof(long));
        dt.Columns.Add("IdRegistradorHis", typeof(long));
        dt.Columns.Add("EdadReg", typeof(int));
        dt.Columns.Add("TipoEdad", typeof(string));
        dt.Columns.Add("AnioActualPaciente", typeof(int));
        dt.Columns.Add("MesActualPaciente", typeof(int));
        dt.Columns.Add("DiaActualPaciente", typeof(int));
        dt.Columns.Add("CodigoItem", typeof(string));
        dt.Columns.Add("ValorLab", typeof(string));
        dt.Columns.Add("TipoDiagnostico", typeof(string));
        dt.Columns.Add("IdCorrelativo", typeof(int));
        dt.Columns.Add("CodigoLote", typeof(string));
        dt.Columns.Add("NumeroPagina", typeof(int));
        dt.Columns.Add("NumeroRegistro", typeof(int));
        dt.Columns.Add("Peso", typeof(decimal));
        dt.Columns.Add("Talla", typeof(decimal));
        dt.Columns.Add("Hemoglobina", typeof(decimal));
        dt.Columns.Add("PerimetroCefalico", typeof(decimal));
        dt.Columns.Add("PerimetroAbdominal", typeof(decimal));
        dt.Columns.Add("IdDosis", typeof(int));
        dt.Columns.Add("Renipress", typeof(string));
        dt.Columns.Add("FechaResultadoHb", typeof(DateTime));
        dt.Columns.Add("FechaRegistro", typeof(DateTime));
        dt.Columns.Add("CondicionGestante", typeof(string));
        dt.Columns.Add("Procesado", typeof(bool));
        return dt;
    }

    private static object[] CrearFilaNominal(DataTable dt, int idImportacion, Dictionary<string, string> row)
    {
        var tipoEdad = HisCsvReader.Obtener(row, "Tipo_Edad");
        if (string.IsNullOrWhiteSpace(tipoEdad)) tipoEdad = "M";

        return
        [
            idImportacion,
            HisCsvReader.ParseLong(HisCsvReader.ObtenerValor(row, "Id_Cita", "ID_CITA", "IdCita", "IDCITA")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Anio", "Año")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Mes")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Dia", "Día")),
            HisCsvReader.ParseFechaODefault(HisCsvReader.Obtener(row, "Fecha_Atencion"), DateTime.Today),
            Truncar(HisCsvReader.Obtener(row, "Id_Ups"), 20),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Establecimiento")),
            HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Paciente")),
            HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Personal")),
            HisCsvReader.ParseLong(HisCsvReader.Obtener(row, "Id_Registrador")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Edad_Reg")),
            Truncar(tipoEdad, 1),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Anio_Actual_Paciente")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Mes_Actual_Paciente")),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Dia_Actual_Paciente")),
            Truncar(HisCsvReader.Obtener(row, "Codigo_Item"), 20),
            NullStr(HisCsvReader.Obtener(row, "Valor_Lab")),
            NullStr(Truncar(HisCsvReader.Obtener(row, "Tipo_Diagnostico", "Tipo_Dx"), 5)),
            HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_Correlativo")),
            NullStr(Truncar(HisCsvReader.Obtener(row, "Lote", "Num_Lote", "Numero_Lote", "Nro_Lote"), 20)),
            NullInt(ParseOpcional(HisCsvReader.Obtener(row, "Num_Pag", "Num_Pagina", "Pagina", "Numero_Pagina", "Nro_Pagina"))),
            NullInt(ParseOpcional(HisCsvReader.Obtener(row, "Num_Reg", "Num_Registro", "Registro", "Numero_Registro", "Nro_Registro"))),
            NullDec(HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Peso"))),
            NullDec(HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Talla"))),
            NullDec(HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Hemoglobina"))),
            NullDec(HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Perimetro_Cefalico"))),
            NullDec(HisCsvReader.ParseDecimal(HisCsvReader.Obtener(row, "Perimetro_Abdominal"))),
            NullInt(HisCsvReader.ParseInt(HisCsvReader.Obtener(row, "Id_dosis", "Id_Dosis")) is var d and > 0 ? d : null),
            NullStr(HisCsvReader.Obtener(row, "renipress", "Renipress")),
            NullDate(HisCsvReader.ParseFecha(HisCsvReader.Obtener(row, "Fecha_Resultado_Hb"))),
            NullDate(HisCsvReader.ParseFecha(HisCsvReader.Obtener(row, "Fecha_Registro"))),
            NullStr(HisCsvReader.Obtener(row, "condicion_gestante", "Condicion_Gestante")),
            false
        ];
    }

    private static int? ParseOpcional(string? v)
    {
        var n = HisCsvReader.ParseInt(v);
        return n > 0 ? n : null;
    }

    private static string Truncar(string s, int max) =>
        string.IsNullOrEmpty(s) ? string.Empty : s.Length <= max ? s : s[..max];

    private static object NullStr(string? v) => string.IsNullOrEmpty(v) ? DBNull.Value : v;
    private static object NullInt(int? v) => v.HasValue ? v.Value : DBNull.Value;
    private static object NullDec(decimal? v) => v.HasValue ? v.Value : DBNull.Value;
    private static object NullDate(DateTime? v) => v.HasValue ? v.Value : DBNull.Value;
}
