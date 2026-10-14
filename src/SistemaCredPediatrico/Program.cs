using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SistemaCredPediatrico.Helpers;
using SistemaCredPediatrico.Models.Domain;
using SistemaCredPediatrico.Services.Email;
using SistemaCredPediatrico.Services.Security;
using SistemaCredPediatrico.Respositories.Abstract;
using SistemaCredPediatrico.Services;
using SistemaCredPediatrico.Services.Interfaces;
var builder = WebApplication.CreateBuilder(args);

// Azure App Service Linux: escuchar en el puerto que asigna la plataforma
var azurePort = Environment.GetEnvironmentVariable("PORT")
    ?? Environment.GetEnvironmentVariable("WEBSITES_PORT");
if (!string.IsNullOrWhiteSpace(azurePort))
    builder.WebHost.UseUrls($"http://0.0.0.0:{azurePort}");

builder.Configuration.AddJsonFile(
    $"appsettings.{builder.Environment.EnvironmentName}.local.json",
    optional: true,
    reloadOnChange: true);

// Codificaciones ANSI (Windows-1252) para tramas CSV HIS/MINSA
CsvEncodingHelper.RegisterCodePages();
CsvEncodingHelper.Modo = builder.Configuration["HisImport:CsvEncoding"] ?? "auto";

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<GoogleAuthOptions>(builder.Configuration.GetSection(GoogleAuthOptions.SectionName));
builder.Services.Configure<SistemaCredPediatrico.Services.Saas.SaasPagoOptions>(
    builder.Configuration.GetSection(SistemaCredPediatrico.Services.Saas.SaasPagoOptions.SectionName));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddSingleton<IVerificationCodeService, VerificationCodeService>();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
    options.User.RequireUniqueEmail = true;
});

// ── MVC ───────────────────────────────────────────────
builder.Services.AddControllersWithViews()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        o.JsonSerializerOptions.ReadCommentHandling = JsonCommentHandling.Skip;
    });

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 300L * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 300L * 1024 * 1024);

// ── Base de datos ─────────────────────────────────────
builder.Services.AddDbContext<DatabaseContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("conexion"));
});

// ── Identity ──────────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<DatabaseContext>()
    .AddDefaultTokenProviders();

var googleAuth = builder.Configuration.GetSection(GoogleAuthOptions.SectionName).Get<GoogleAuthOptions>() ?? new GoogleAuthOptions();
var googleBuilder = builder.Services.AddAuthentication();
if (googleAuth.EstaConfigurado)
{
    // OpenID Connect: lee email/nombre del id_token (evita llamada extra a userinfo que suele bloquearse en redes institucionales).
    googleBuilder.AddOpenIdConnect("Google", options =>
    {
        options.Authority = "https://accounts.google.com";
        options.ClientId = googleAuth.ClientId;
        options.ClientSecret = googleAuth.ClientSecret;
        options.CallbackPath = "/signin-google";
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.BackchannelTimeout = TimeSpan.FromSeconds(120);
        options.BackchannelHttpHandler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(30),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            UseProxy = true,
            Proxy = WebRequest.DefaultWebProxy
        };
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ["https://accounts.google.com", "accounts.google.com"]
        };
        options.Events = new OpenIdConnectEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.Identity is System.Security.Claims.ClaimsIdentity identity)
                {
                    CopiarClaimSiFalta(identity, "email", System.Security.Claims.ClaimTypes.Email);
                    CopiarClaimSiFalta(identity, "given_name", System.Security.Claims.ClaimTypes.GivenName);
                    CopiarClaimSiFalta(identity, "name", System.Security.Claims.ClaimTypes.Name);
                }
                return Task.CompletedTask;
            },
            OnRemoteFailure = context =>
            {
                var esTimeout = context.Failure is TaskCanceledException or TimeoutException
                    || context.Failure?.InnerException is TaskCanceledException or TimeoutException
                    || context.Failure?.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) == true;
                var q = esTimeout ? "google_timeout" : "google";
                context.Response.Redirect($"/Account/Login?error={q}");
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.PermitLimit = 15;
        limiter.QueueLimit = 0;
    });
});

// ── Cookie ← AQUÍ antes del Build ────────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Name = ".CredUgkin.Auth";
    if (!builder.Environment.IsDevelopment())
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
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
builder.Services.AddScoped<IRedLicenciaService, RedLicenciaService>();
builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IRedPagoService, RedPagoService>();
builder.Services.AddScoped<ISaasConfiguracionService, SaasConfiguracionService>();
builder.Services.AddHttpClient<SistemaCredPediatrico.Services.Culqi.CulqiApiClient>();
builder.Services.AddScoped<IEstadisticaService, EstadisticaService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<IProduccionPersonalService, ProduccionPersonalService>();
builder.Services.AddScoped<IHisImportService, HisImportService>();
builder.Services.AddScoped<IHisCatalogoService, HisCatalogoService>();
builder.Services.AddScoped<IHisConfigService, HisConfigService>();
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
builder.Services.AddScoped<ICredSeguimientoModuloService, SistemaCredPediatrico.Services.CredSeguimientoModuloService>();
builder.Services.AddScoped<IArchivoPlanoExportService, ArchivoPlanoExportService>();
builder.Services.AddScoped<IConsultaAtencionesService, ConsultaAtencionesService>();
builder.Services.AddScoped<IControlCredSeguimientoService, ControlCredSeguimientoService>();
builder.Services.Configure<CredSyncOptions>(builder.Configuration.GetSection(CredSyncOptions.SectionName));
builder.Services.AddMemoryCache(o => o.SizeLimit = 64);
builder.Services.AddHostedService<CredAutoSyncBackgroundService>();
builder.Services.AddSingleton<HisImportJobRegistry>();
builder.Services.AddSingleton<HisImportBackgroundRunner>();
builder.Services.AddSingleton<HisMaestrosBackgroundRunner>();
builder.Services.AddSingleton<HisOrganizacionSyncRunner>();
builder.Services.AddHostedService<AppStartupSeedService>();

// ── BUILD ← todo lo de arriba va antes de aquí ───────
var app = builder.Build();

// Azure App Service (proxy inverso)
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

// ── Middleware ────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<SistemaCredPediatrico.Middleware.SecurityHeadersMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseMiddleware<JsonUtf8CharsetMiddleware>();
app.UseAuthentication(); // ← primero auth
app.UseAuthorization();  // ← luego authorization
app.UseMiddleware<SistemaCredPediatrico.Middleware.RedLicenciaMiddleware>();

app.MapGet("/health", () => Results.Ok(new { ok = true, ts = DateTime.UtcNow }));
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

var conexion = app.Configuration.GetConnectionString("conexion");
if (string.IsNullOrWhiteSpace(conexion))
    Console.WriteLine("ERROR AZURE: falta connection string 'conexion' en App Service → Cadenas de conexión.");
else
    Console.WriteLine("OK: connection string 'conexion' presente.");

// Migraciones antes de aceptar tráfico (tablas SaaS, etc.)
try
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
    await db.Database.MigrateAsync();
    Console.WriteLine("OK: migraciones EF aplicadas.");
}
catch (Exception ex)
{
    Console.WriteLine($"ADVERTENCIA migraciones: {ex.Message}");
    Console.WriteLine("Revise SQL Azure: firewall 'Allow Azure services' y cadena 'conexion'.");
}

static void CopiarClaimSiFalta(System.Security.Claims.ClaimsIdentity identity, string origen, string destino)
{
    if (identity.HasClaim(c => c.Type == destino)) return;
    var claim = identity.FindFirst(origen);
    if (claim != null)
        identity.AddClaim(new System.Security.Claims.Claim(destino, claim.Value));
}

app.Run();
