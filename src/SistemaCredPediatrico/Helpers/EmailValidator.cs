using System.Net.Mail;
namespace SistemaCredPediatrico.Helpers;

public static class EmailValidator
{
    public static bool EsValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        email = email.Trim();
        if (email.Length > 256) return false;

        try
        {
            var addr = new MailAddress(email);
            return string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static string Normalizar(string email) => email.Trim().ToLowerInvariant();
}
