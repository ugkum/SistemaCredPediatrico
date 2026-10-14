namespace SistemaCredPediatrico.Respositories.Abstract;

public interface IHisOrganizacionMaestroService
{
    Task<(int Redes, int Microredes, int Ipress)> SincronizarEstructuraDesdeMaestroAsync(int batchSize = 500);
    Task<List<string>> ListarDisasAsync();
    Task<List<string>> ListarRedesHisAsync(string? disa);
    Task<List<string>> ListarMicroredesHisAsync(string? disa, string? red);
    Task<List<(int IdEstablecimientoHis, string Nombre, string? Renipress)>> ListarEstablecimientosHisAsync(
        string? disa, string? red, string? microRed);
    Task<(int? IdRed, int? IdMicrored, int? IdIpress)> AsegurarYResolverAsync(
        string? disa, string? red, string? microRed, int? idEstablecimientoHis);
}
