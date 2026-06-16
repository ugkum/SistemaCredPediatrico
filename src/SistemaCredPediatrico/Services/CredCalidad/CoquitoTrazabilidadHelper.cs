namespace SistemaCredPediatrico.Services.CredCalidad;

/// <summary>Formato SYMAD / Redes peruanas: Lot - Pag - Reg (ej. E05 - 1 - 23).</summary>
public static class CoquitoTrazabilidadHelper
{
    public static string Formatear(string? codigoLote, int pagina, int registro)
    {
        var lote = string.IsNullOrWhiteSpace(codigoLote) ? "—" : codigoLote.Trim();
        if (pagina <= 0 && registro <= 0) return lote;
        if (pagina <= 0) return $"{lote} - {registro}";
        if (registro <= 0) return $"{lote} - {pagina}";
        return $"{lote} - {pagina} - {registro}";
    }

    public static (string? Lote, int Pagina, int Registro) Resolver(
        string? codigoLote, int? numeroPagina, int? numeroRegistro,
        int idImportacion, int idCorrelativo, int paginaCalc, int registroCalc) =>
    (
        !string.IsNullOrWhiteSpace(codigoLote) ? codigoLote.Trim()
            : idImportacion > 0 ? idImportacion.ToString() : null,
        numeroPagina ?? paginaCalc,
        numeroRegistro ?? (registroCalc > 0 ? registroCalc : idCorrelativo)
    );
}
