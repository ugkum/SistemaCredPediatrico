using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SistemaCredPediatrico.Services.Culqi;

public class CulqiApiClient
{
    private readonly HttpClient _http;

    public CulqiApiClient(HttpClient http)
    {
        _http = http;
        if (_http.BaseAddress == null)
            _http.BaseAddress = new Uri("https://api.culqi.com/v2/");
    }

    public async Task<CulqiChargeResponse> CrearCargoAsync(string secretKey, CulqiChargeBody body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "charges");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        req.Content = new StringContent(JsonSerializer.Serialize(body, JsonOpts), Encoding.UTF8, "application/json");

        var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtraerError(json) ?? $"Culqi cargo falló ({(int)res.StatusCode}).");

        return JsonSerializer.Deserialize<CulqiChargeResponse>(json, JsonOpts)
            ?? throw new InvalidOperationException("Respuesta Culqi inválida.");
    }

    public async Task<CulqiOrderResponse> CrearOrdenAsync(string secretKey, CulqiOrderBody body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "orders");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
        req.Content = new StringContent(JsonSerializer.Serialize(body, JsonOpts), Encoding.UTF8, "application/json");

        var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtraerError(json) ?? $"Culqi orden falló ({(int)res.StatusCode}).");

        return JsonSerializer.Deserialize<CulqiOrderResponse>(json, JsonOpts)
            ?? throw new InvalidOperationException("Respuesta Culqi inválida.");
    }

    public async Task<CulqiOrderResponse> ConsultarOrdenAsync(string secretKey, string orderId)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"orders/{orderId}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException(ExtraerError(json) ?? "No se pudo consultar la orden Culqi.");

        return JsonSerializer.Deserialize<CulqiOrderResponse>(json, JsonOpts)
            ?? throw new InvalidOperationException("Respuesta Culqi inválida.");
    }

    private static string? ExtraerError(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("user_message", out var um))
                return um.GetString();
            if (doc.RootElement.TryGetProperty("merchant_message", out var mm))
                return mm.GetString();
        }
        catch { /* ignore */ }
        return null;
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

public class CulqiChargeBody
{
    public int Amount { get; set; }
    public string CurrencyCode { get; set; } = "PEN";
    public string Email { get; set; } = "";
    public string SourceId { get; set; } = "";
    public string? Description { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

public class CulqiOrderBody
{
    public int Amount { get; set; }
    public string CurrencyCode { get; set; } = "PEN";
    public string Description { get; set; } = "";
    public string OrderNumber { get; set; } = "";
    public CulqiClientDetails ClientDetails { get; set; } = new();
    public int ExpirationDate { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
}

public class CulqiClientDetails
{
    public string Email { get; set; } = "";
}

public class CulqiChargeResponse
{
    public string? Id { get; set; }
    public string? Object { get; set; }
    public int Amount { get; set; }
    public CulqiOutcome? Outcome { get; set; }
}

public class CulqiOutcome
{
    public string? Type { get; set; }
    public string? UserMessage { get; set; }
    public string? MerchantMessage { get; set; }
}

public class CulqiOrderResponse
{
    public string? Id { get; set; }
    public string? State { get; set; }
    public int Amount { get; set; }
    public string? CurrencyCode { get; set; }
}

public class CulqiIniciarPagoVm
{
    public string PublicKey { get; set; } = "";
    public int AmountCentimos { get; set; }
    public decimal Monto { get; set; }
    public int Meses { get; set; }
    public string? OrderId { get; set; }
    public string Modo { get; set; } = "token";
    public string Titulo { get; set; } = "UGKUM INNOVA";
    public string? EmailSugerido { get; set; }
}

public class CulqiCargoRequest
{
    public string TokenId { get; set; } = "";
    public int Meses { get; set; } = 1;
    public string? Email { get; set; }
}

public class CulqiOrdenConfirmarRequest
{
    public string OrderId { get; set; } = "";
    public int Meses { get; set; } = 1;
}
