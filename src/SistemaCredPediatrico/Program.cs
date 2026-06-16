using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Email;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;
using SistemaCredPediatrico.Services.Interfaces;
using SistemaCredPediatrico.Services.IndicadoresMaterno;
using SistemaCredPediatrico.Services.IndicadoresBucal;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile(
    $"appsettings.{builder.Environment.EnvironmentName}.local.json",
    optional: true,
    reloadOnChange: true);

// Codificaciones ANSI (Windows-1252) para tramas CSV HIS/MINSA
CsvEncodingHelper.RegisterCodePages();
CsvEncodingHelper.Modo = builder.Configuration["HisImport:CsvEncoding"] ?? "auto";

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddSingleton<IVerificationCodeService, VerificationCodeService>();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
});

// ── MVC ───────────────────────────────────────────────
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        o.JsonSerializerOptions.ReadCommentHandling = JsonCommentHandling.Skip;
    });

// ── Base de datos ─────────────────────────────────────
builder.Services.AddDbContext<DatabaseContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("conexion"));
});

// ── Identity ──────────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<DatabaseContext>()
    .AddDefaultTokenProviders();

// ── Cookie ← AQUÍ antes del Build ────────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// ── Servicios propios ─────────────────────────────────
builder.Services.AddScoped<IPacienteService, PacienteService>();
builder.Services.AddScoped<ITipoDocumentoService, TipoDocumentoService>();
builder.Services.AddScoped<IControlIntegradoService, ControlIntegradoService>();
builder.Services.AddScoped<IOrganizacionService, OrganizacionService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IEstadisticaService, EstadisticaService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<IProduccionPersonalService, ProduccionPersonalService>();
builder.Services.AddScoped<IHisImportService, HisImportService>();
builder.Services.AddScoped<IHisCatalogoService, HisCatalogoService>();
builder.Services.AddScoped<IHisConfigService, HisConfigService>();
builder.Services.AddScoped<IHisDashboardService, HisDashboardService>();
builder.Services.AddScoped<IHisMaestrosService, HisMaestrosService>();
builder.Services.AddScoped<IHisGestionService, HisGestionService>();
builder.Services.AddScoped<IHisOrganizacionMaestroService, HisOrganizacionMaestroService>();
builder.Services.AddScoped<ICredRegistroDiarioService, CredRegistroDiarioService>();
builder.Services.AddScoped<ICredMaterializadoService, CredMaterializadoService>();
builder.Services.AddScoped<ICredCalidadDatosService, SistemaCredPediatrico.Services.CredCalidad.CredCalidadDatosService>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedPadronImportService, SistemaCredPediatrico.Services.Fed.FedPadronImportService>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedSi02Service, SistemaCredPediatrico.Services.Fed.FedSi02Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedMc03Service, SistemaCredPediatrico.Services.Fed.FedMc03Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedMc02Service, SistemaCredPediatrico.Services.Fed.FedMc02Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedMc01Service, SistemaCredPediatrico.Services.Fed.FedMc01Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedSi01Service, SistemaCredPediatrico.Services.Fed.FedSi01Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedSi03Service, SistemaCredPediatrico.Services.Fed.FedSi03Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedVi01Service, SistemaCredPediatrico.Services.Fed.FedVi01Service>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedQuintilCatalogoService, SistemaCredPediatrico.Services.Fed.FedQuintilCatalogoService>();
builder.Services.AddScoped<SistemaCredPediatrico.Services.Fed.IFedPadronHisCompareService, SistemaCredPediatrico.Services.Fed.FedPadronHisCompareService>();
builder.Services.AddScoped<IIndicadoresMaternoService, IndicadoresMaternoService>();
builder.Services.AddScoped<IIndicadoresBucalService, IndicadoresBucalService>();
builder.Services.AddScoped<IIndicadoresBucalMetaService, IndicadoresBucalMetaService>();
builder.Services.AddScoped<ICredSeguimientoModuloService, SistemaCredPediatrico.Services.CredSeguimientoModuloService>();
builder.Services.AddScoped<IArchivoPlanoExportService, ArchivoPlanoExportService>();
builder.Services.Configure<CredSyncOptions>(builder.Configuration.GetSection(CredSyncOptions.SectionName));
builder.Services.AddMemoryCache(o => o.SizeLimit = 64);
builder.Services.AddHostedService<CredAutoSyncBackgroundService>();
builder.Services.AddSingleton<HisImportJobRegistry>();
builder.Services.AddSingleton<HisImportBackgroundRunner>();
builder.Services.AddSingleton<HisMaestrosBackgroundRunner>();

// ── BUILD ← todo lo de arriba va antes de aquí ───────
var app = builder.Build();

// ── Middleware ────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseMiddleware<JsonUtf8CharsetMiddleware>();
app.UseAuthentication(); // ← primero auth
app.UseAuthorization();  // ← luego authorization

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");




try
{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

    await db.Database.MigrateAsync();

    if (!await db.CredAlertasPaciente.AnyAsync())
    {
        var materializado = scope.ServiceProvider.GetRequiredService<ICredMaterializadoService>();
        await materializado.RefrescarTodosAsync();
    }

    string[] roles = { "SuperAdmin", "Informatica", "JefeRed", "JefeMicrored", "Enfermero", "Tecnico" };
    foreach (var rol in roles)
        if (!await roleManager.RoleExistsAsync(rol))
            await roleManager.CreateAsync(new IdentityRole(rol));

    const string adminEmail = "admin@ugkum.innova";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            Nombre = "SuperAdmin",
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(admin, "Admin@12345");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "SuperAdmin");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"ADVERTENCIA: No se pudo inicializar roles/admin: {ex.Message}");
    Console.WriteLine("Verifique que SQL Server esté encendido y la BD SistemaCredPediatrico exista.");
}

app.Run();
