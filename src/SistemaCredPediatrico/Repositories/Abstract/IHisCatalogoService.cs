namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisCatalogoService
{
    Task<int> CargarUpsAsync(string? rutaArchivo = null);
    Task<int> CargarCpmsAsync(string? rutaArchivo = null);
    Task<string> ObtenerDescripcionCpmsAsync(string codigoItem);
    Task<string> ObtenerDescripcionUpsAsync(string idUps);
    Task<(int Ups, int Cpms)> ObtenerConteosAsync();
    Task<bool> EstaCargadoAsync();
}
