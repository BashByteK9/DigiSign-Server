using System.Text;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Components;
using Digisign.Server.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Radzen;

var builder = WebApplication.CreateBuilder(args);

// Enum values serialize as their names (e.g. "Valid", "NotActivated") rather than raw ints -
// the device API's whole point is returning "clear machine-readable status codes."
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

// --- Data ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// --- CQRS: custom mediator (Send only, no pipeline behaviors) ---
builder.Services.AddCustomMediator(typeof(Program).Assembly);

// --- Auth: two schemes - Cookie for the human portal (Admin/CustomerUser),
// JWT Bearer only for the DigiSign desktop client's license API. Selected
// per-endpoint via named policies, never via "default scheme" resolution. ---
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddSingleton<JwtTokenGenerator>();

// --- Partner API: the DigiSign desktop client's /license-status/ check, authenticated with a
// static X-Api-Key instead of the JWT/cookie schemes above (the client never obtains a JWT). ---
builder.Services.Configure<PartnerApiOptions>(builder.Configuration.GetSection("PartnerApi"));
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
                 ?? throw new InvalidOperationException("Jwt configuration section is missing.");

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/access-denied";
        options.Cookie.Name = "Digisign.Portal";
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // becomes effectively "always" in prod once ForwardedHeaders sets scheme=https
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme).RequireRole("Admin"))
    .AddPolicy("CustomerUser", p => p.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme).RequireRole("CustomerUser"))
    .AddPolicy("PortalUser", p => p.AddAuthenticationSchemes(CookieAuthenticationDefaults.AuthenticationScheme).RequireAuthenticatedUser())
    .AddPolicy("DeviceClient", p => p.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireClaim("scope", "device"));

// --- Blazor Server + Radzen ---
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRadzenComponents();
builder.Services.AddAntiforgery();

builder.Services.AddHostedService<Digisign.Server.HostedServices.LicenseExpiryHostedService>();

// --- Remote-deployment hardening ---
// The app is expected to sit behind a reverse proxy (nginx/Caddy/IIS) terminating TLS.
// Clearing KnownNetworks/KnownProxies trusts X-Forwarded-* from any upstream - safe only
// because Kestrel itself is never exposed directly to the internet in that topology.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Persist Data Protection keys (used by the auth cookie + antiforgery tokens) to a mounted
// volume so they survive container restarts/redeploys - without this, every restart
// invalidates all existing sessions and in-flight form submissions.
var dataProtectionKeysPath = builder.Configuration["DataProtectionKeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
        .SetApplicationName("Digisign.Server");
}

// --- Dev-only Swagger over the JWT device API, for manual verification ---
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
}

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Applied in every environment (not just Development) - a fresh remote deployment has
// nothing else that would create the schema, so this must run unconditionally at startup.
// The seeder is likewise environment-agnostic (gated on Seed:AdminEmail/AdminPassword being
// configured, and idempotent) so a fresh remote deployment always has one usable Admin login.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DataSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapEndpoints(typeof(Program).Assembly);

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program
{
}
