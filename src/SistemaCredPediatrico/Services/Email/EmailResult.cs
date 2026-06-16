namespace SistemaCredPediatrico.Services.Email;

public class EmailResult
{
    public bool Success { get; init; }
    public bool InvalidAddress { get; init; }
    public string? Message { get; init; }

    public static EmailResult Ok() => new() { Success = true };

    public static EmailResult Invalid(string message) =>
        new() { Success = false, InvalidAddress = true, Message = message };

    public static EmailResult Fail(string message) =>
        new() { Success = false, Message = message };
}
