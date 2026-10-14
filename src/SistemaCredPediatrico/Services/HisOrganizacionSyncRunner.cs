using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisOrganizacionSyncEstado
{
    public bool EnProceso { get; set; }
    public bool Completado { get; set; }
    public string? Error { get; set; }
    public string? Mensaje { get; set; }
    public int Redes { get; set; }
    public int Microredes { get; set; }
    public int Ipress { get; set; }
}

public class HisOrganizacionSyncRunner
{
    private const int BatchSize = 500;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HisOrganizacionSyncRunner> _logger;
    private readonly object _lock = new();
    public HisOrganizacionSyncEstado Estado { get; } = new();

    public HisOrganizacionSyncRunner(
        IServiceScopeFactory scopeFactory,
        ILogger<HisOrganizacionSyncRunner> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public HisOrganizacionSyncEstado ObtenerEstado()
    {
        lock (_lock)
        {
            return new HisOrganizacionSyncEstado
            {
                EnProceso = Estado.EnProceso,
                Completado = Estado.Completado,
                Error = Estado.Error,
                Mensaje = Estado.Mensaje,
                Redes = Estado.Redes,
                Microredes = Estado.Microredes,
                Ipress = Estado.Ipress
            };
        }
    }

    public bool Ejecutar()
    {
        lock (_lock)
        {
            if (Estado.EnProceso) return false;
            Estado.EnProceso = true;
            Estado.Completado = false;
            Estado.Error = null;
            Estado.Mensaje = null;
            Estado.Redes = 0;
            Estado.Microredes = 0;
            Estado.Ipress = 0;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<IHisOrganizacionMaestroService>();
                var (redes, micros, ipress) = await svc.SincronizarEstructuraDesdeMaestroAsync(BatchSize);

                lock (_lock)
                {
                    Estado.Redes = redes;
                    Estado.Microredes = micros;
                    Estado.Ipress = ipress;
                    Estado.Mensaje =
                        $"Estructura sincronizada: {redes} redes, {micros} microredes, {ipress} IPRESS.";
                    Estado.Completado = true;
                    Estado.EnProceso = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sincronizando organización desde maestros HIS");
                lock (_lock)
                {
                    Estado.Error = ex.Message;
                    Estado.Completado = true;
                    Estado.EnProceso = false;
                }
            }
        });

        return true;
    }
}
