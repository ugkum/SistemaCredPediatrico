namespace SistemaCredPediatrico.Services.Security;

public class GoogleAuthOptions
{
    public const string SectionName = "Authentication:Google";

    public bool Habilitado { get; set; }
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    public bool EstaConfigurado =>
        Habilitado &&
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret);
}
