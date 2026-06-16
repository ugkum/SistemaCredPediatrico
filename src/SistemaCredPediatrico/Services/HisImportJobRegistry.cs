using System.Collections.Concurrent;

namespace SistemaCredPediatrico.Services;

/// <summary>Tokens de cancelación para jobs HIS en ejecución.</summary>
public class HisImportJobRegistry
{
    private readonly ConcurrentDictionary<int, CancellationTokenSource> _tokens = new();

    public CancellationToken Vincular(int idImportacion)
    {
        var cts = new CancellationTokenSource();
        _tokens.AddOrUpdate(idImportacion, cts, (_, old) =>
        {
            old.Cancel();
            old.Dispose();
            return cts;
        });
        return cts.Token;
    }

    public void Cancelar(int idImportacion)
    {
        if (_tokens.TryRemove(idImportacion, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    public void Liberar(int idImportacion)
    {
        if (_tokens.TryRemove(idImportacion, out var cts))
            cts.Dispose();
    }
}
