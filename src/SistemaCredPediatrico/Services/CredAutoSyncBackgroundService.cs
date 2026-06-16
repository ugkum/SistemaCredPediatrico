using Microsoft.Extensions.Options;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

/// <summary>
/// Motor en segundo plano: sincroniza staging HIS y mantiene alertas materializadas al día.
/// El usuario nunca espera — igual que un CDN que refresca contenido antes de que lo pidas.
/// </summary>
public class CredAutoSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CredAutoSyncBackgroundService> _logger;
    private readonly CredSyncOptions _options;

    public CredAutoSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<CredSyncOptions> options,
        ILogger<CredAutoSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Habilitado)
        {
            _logger.LogInformation("CredAutoSync: deshabilitado en configuración.");
            return;
        }

        if (_options.RetardoInicioMinutos > 0)
            await Task.Delay(TimeSpan.FromMinutes(_options.RetardoInicioMinutos), stoppingToken);

        _logger.LogInformation(
            "CredAutoSync: activo cada {Min} min (staging + materialización).",
            _options.IntervaloMinutos);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await EjecutarCicloAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "CredAutoSync: error en ciclo — se reintenta en {Min} min.", _options.IntervaloMinutos);
            }

            await Task.Delay(TimeSpan.FromMinutes(_options.IntervaloMinutos), stoppingToken);
        }
    }

    private async Task EjecutarCicloAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var import = scope.ServiceProvider.GetRequiredService<IHisImportService>();
        var materializado = scope.ServiceProvider.GetRequiredService<ICredMaterializadoService>();

        var sincronizado = await import.IntentarSincronizacionAutomaticaAsync(ct);
        if (sincronizado)
            _logger.LogInformation("CredAutoSync: staging HIS sincronizado a CRED.");

        var materializados = await materializado.RefrescarMaterializacionPendienteAsync(_options.MaterializarLote, ct);
        if (materializados > 0)
            _logger.LogDebug("CredAutoSync: materializados {N} pacientes.", materializados);
    }
}
