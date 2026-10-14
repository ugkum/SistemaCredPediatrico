using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

public class HisImportJobRequest
{
    public int IdImportacion { get; set; }
    public string? RutaPacientes { get; set; }
    public string? RutaPersonal { get; set; }
    public string? RutaRegistradores { get; set; }
    public string? RutaNominal { get; set; }
    public List<string> RutasNominal { get; set; } = new();
    public int? IdIpressDefault { get; set; }
    public int? IdRed { get; set; }
    public int? IdMicrored { get; set; }
    public int? IdWorkspace { get; set; }
    public string? Rol { get; set; }
    public string? Usuario { get; set; }
    public string? TipoCarga { get; set; }
    public bool ProcesarNominalDespues { get; set; }
    public List<string> ColaNominal { get; set; } = new();
    public CancellationToken CancellationToken { get; set; }
}

public class HisImportBackgroundRunner
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly HisImportJobRegistry _registry;
    private readonly ILogger<HisImportBackgroundRunner> _logger;

    public HisImportBackgroundRunner(
        IServiceScopeFactory scopeFactory,
        HisImportJobRegistry registry,
        ILogger<HisImportBackgroundRunner> logger)
    {
        _scopeFactory = scopeFactory;
        _registry = registry;
        _logger = logger;
    }

    public void Ejecutar(HisImportJobRequest request)
    {
        request.CancellationToken = _registry.Vincular(request.IdImportacion);
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<IHisImportService>();
                switch (request.TipoCarga)
                {
                    case "MaestroPaciente":
                    case "MaestroPersonal":
                    case "MaestroRegistrador":
                        await svc.EjecutarCargaMaestroAsync(request, request.TipoCarga);
                        break;
                    case "Nominal":
                        if (request.ColaNominal.Count > 0)
                            await svc.EjecutarColaNominalAsync(request, request.ColaNominal);
                        else
                            await svc.EjecutarCargaNominalAsync(request, request.ProcesarNominalDespues);
                        break;
                    case "SincronizarCred":
                        await svc.EjecutarSincronizacionCredAsync(request);
                        break;
                    default:
                        await svc.EjecutarImportacionCompletaAsync(request);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Importación HIS #{Id} cancelada.", request.IdImportacion);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en importación HIS #{Id}", request.IdImportacion);
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<IHisImportService>();
                    var imp = await svc.ObtenerImportacionAsync(request.IdImportacion);
                    if (imp != null)
                    {
                        imp.Estado = "Error";
                        imp.MensajeError = MensajeCompleto(ex);
                        imp.FechaFin = DateTime.Now;
                        imp.FaseActual = "Error";
                        await svc.ActualizarEstadoAsync(imp);
                    }
                }
                catch { /* ignore secondary failure */ }
            }
            finally
            {
                _registry.Liberar(request.IdImportacion);
            }
        });
    }

    private static string MensajeCompleto(Exception ex)
    {
        var msg = ex.Message;
        var inner = ex.InnerException;
        while (inner != null)
        {
            msg += " → " + inner.Message;
            inner = inner.InnerException;
        }
        return msg;
    }
}
