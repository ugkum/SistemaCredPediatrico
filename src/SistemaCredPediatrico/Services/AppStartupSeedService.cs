using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Respositories.Abstract;

namespace SistemaCredPediatrico.Services;

/// <summary>
/// Inicialización ligera al arrancar: roles, admin y materialización por lotes (no bloquea Kestrel).
/// </summary>
public class AppStartupSeedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppStartupSeedService> _logger;
    private readonly IHostEnvironment _env;

    public AppStartupSeedService(
        IServiceScopeFactory scopeFactory,
        ILogger<AppStartupSeedService> logger,
        IHostEnvironment env)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _env = env;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                await using var scope = _scopeFactory.CreateAsyncScope();
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

                string[] roles = { "SuperAdmin", "Informatica", "Enterprise", "JefeRed", "JefeMicrored", "Enfermero", "Tecnico", "ConsultaUgel", "Profesional" };
                foreach (var rol in roles)
                {
                    if (!await roleManager.RoleExistsAsync(rol))
                        await roleManager.CreateAsync(new IdentityRole(rol));
                }

                const string adminEmail = "admin@ugkum.innova";
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var emailSeed = Environment.GetEnvironmentVariable("SEED_ADMIN_EMAIL")
                    ?? config["Seed:AdminEmail"]
                    ?? adminEmail;
                var passwordSeed = Environment.GetEnvironmentVariable("SEED_ADMIN_PASSWORD")
                    ?? config["Seed:AdminPassword"];

                if (await userManager.FindByEmailAsync(emailSeed) == null)
                {
                    if (string.IsNullOrWhiteSpace(passwordSeed))
                    {
                        _logger.LogWarning(
                            "Admin inicial no creado: configure SEED_ADMIN_PASSWORD (App Service) o Seed:AdminPassword en secrets locales.");
                    }
                    else
                    {
                        var admin = new ApplicationUser
                        {
                            UserName = emailSeed,
                            Email = emailSeed,
                            Nombre = "SuperAdmin",
                            EmailConfirmed = true
                        };
                        var result = await userManager.CreateAsync(admin, passwordSeed);
                        if (result.Succeeded)
                            await userManager.AddToRoleAsync(admin, "SuperAdmin");
                        else
                            _logger.LogWarning("No se pudo crear admin inicial: {Errores}",
                                string.Join("; ", result.Errors.Select(e => e.Description)));
                    }
                }

                if (!await db.CredAlertasPaciente.AnyAsync(cancellationToken))
                {
                    var materializado = scope.ServiceProvider.GetRequiredService<ICredMaterializadoService>();
                    if (_env.IsDevelopment())
                        await materializado.RefrescarTodosAsync();
                    else
                        await materializado.RefrescarMaterializacionPendienteAsync(250, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inicialización en segundo plano incompleta (roles/admin/materialización).");
            }
        }, cancellationToken);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
