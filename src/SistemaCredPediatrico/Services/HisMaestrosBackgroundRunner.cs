using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisMaestrosBackgroundRunner
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HisMaestrosBackgroundRunner> _logger;

    public HisMaestrosBackgroundRunner(
        IServiceScopeFactory scopeFactory,
        ILogger<HisMaestrosBackgroundRunner> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public void Ejecutar(int idCarga, string? carpeta = null)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<IHisMaestrosService>();
                await svc.EjecutarCargaAsync(idCarga, carpeta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en carga de maestros HIS #{Id}", idCarga);
            }
        });
    }
}
