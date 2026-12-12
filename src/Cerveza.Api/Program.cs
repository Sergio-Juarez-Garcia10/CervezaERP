using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Cerveza.Api.Infraestructura;
using Cerveza.Api.Seguridad;
using Cerveza.Application;
using Cerveza.Application.Abstracciones;
using Cerveza.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// ----- Detrás de un proxy (Caddy): la API no está expuesta a internet, solo el proxy llega a ella -----
// Así la IP real del cliente (bitácora, límite de intentos) y el esquema https vienen de las cabeceras del proxy.
builder.Services.Configure<ForwardedHeadersOptions>(opciones =>
{
    opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    opciones.KnownIPNetworks.Clear();
    opciones.KnownProxies.Clear();
});

// ----- Llaves de la cookie de sesión: en un servidor deben guardarse en disco, o las sesiones se pierden al reiniciar -----
var rutaLlaves = builder.Configuration["DataProtection:Ruta"];
if (!string.IsNullOrWhiteSpace(rutaLlaves))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("CervezaERP")
        .PersistKeysToFileSystem(new DirectoryInfo(rutaLlaves));
}

// ----- Límite de intentos de inicio de sesión por IP (además del bloqueo por cuenta) -----
builder.Services.AddRateLimiter(opciones =>
{
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opciones.AddPolicy("login", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ----- Autenticación: cookie de sesión (HttpOnly, el JavaScript no puede leerla) -----
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddScoped<ValidadorSesion>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = "cerveza.sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SameSite = SameSiteMode.Strict;
        // En desarrollo (http) la cookie viaja sin cifrar el canal; en un servidor exige HTTPS.
        opciones.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        opciones.ExpireTimeSpan = TimeSpan.FromHours(12);
        opciones.SlidingExpiration = true;
        opciones.EventsType = typeof(ValidadorSesion);
    });

// Todo requiere sesión, salvo lo marcado con [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Los enums viajan como texto ("Efectivo", "Dueno") en lugar de números.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AddOpenApi();

var app = builder.Build();

// Si la zona horaria del negocio está mal configurada, que falle al arrancar y no al abrir un reporte.
app.Services.GetRequiredService<IRelojNegocio>();

app.UseForwardedHeaders();
app.UseExceptionHandler();

// Cabeceras de seguridad. (HSTS lo agrega el proxy, que es quien habla HTTPS.)
app.Use(async (contexto, siguiente) =>
{
    var cabeceras = contexto.Response.Headers;
    cabeceras["X-Content-Type-Options"] = "nosniff";
    cabeceras["X-Frame-Options"] = "DENY";
    cabeceras["Referrer-Policy"] = "no-referrer";
    cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    cabeceras["Content-Security-Policy"] =
        "default-src 'self'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    // Las respuestas de la API traen datos del negocio: que ningún navegador ni proxy las guarde.
    if (contexto.Request.Path.StartsWithSegments("/api"))
        cabeceras.CacheControl = "no-store";

    await siguiente();
});

// La aplicación web (carpeta wwwroot, que el Dockerfile llena con el frontend compilado).
var archivos = new StaticFileOptions
{
    OnPrepareResponse = respuesta =>
    {
        // Los archivos de /assets llevan un código en el nombre (cambian con cada versión): se pueden guardar un año.
        // index.html no, para que cada versión nueva se vea de inmediato.
        respuesta.Context.Response.Headers.CacheControl =
            respuesta.Context.Request.Path.StartsWithSegments("/assets")
                ? "public,max-age=31536000,immutable"
                : "no-cache";
    }
};
app.UseDefaultFiles();
app.UseStaticFiles(archivos);

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", fecha = DateTimeOffset.UtcNow })).AllowAnonymous();
app.MapControllers();

// Cualquier ruta de la aplicación web (/vender, /gastos...) abre la misma página; las de /api siguen siendo de la API.
// Solo rutas SIN punto: así los archivos (assets/index-xxxx.js, .css) los sigue sirviendo UseStaticFiles
// (que no atiende peticiones que ya tienen un endpoint asignado).
app.MapFallbackToFile("/{**ruta:regex(^(?!api/)[^.]*$)}", "index.html", archivos).AllowAnonymous();

await app.InicializarUsuarioInicialAsync();

app.Run();
