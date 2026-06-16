using Microsoft.Extensions.Caching.Memory;

namespace SistemaCredPediatrico.Services.Email;

public class VerificationCodeService : IVerificationCodeService
{
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan Expiracion = TimeSpan.FromMinutes(15);

    public VerificationCodeService(IMemoryCache cache) => _cache = cache;

    public string Generar(string userId, string proposito)
    {
        var codigo = Random.Shared.Next(100000, 999999).ToString();
        _cache.Set(Clave(userId, proposito), codigo, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Expiracion,
            Size = 1
        });
        return codigo;
    }

    public bool Validar(string userId, string proposito, string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) return false;
        if (!_cache.TryGetValue(Clave(userId, proposito), out string? guardado)) return false;
        return string.Equals(guardado, codigo.Trim(), StringComparison.Ordinal);
    }

    public void Eliminar(string userId, string proposito) =>
        _cache.Remove(Clave(userId, proposito));

    private static string Clave(string userId, string proposito) =>
        $"cred:otp:{proposito}:{userId}";
}
