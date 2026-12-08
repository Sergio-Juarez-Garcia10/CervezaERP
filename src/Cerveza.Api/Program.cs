using System.Text.Json.Serialization;
using Cerveza.Api.Infraestructura;
using Cerveza.Api.Seguridad;
using Cerveza.Application;
using Cerveza.Application.Abstracciones;
using Cerveza.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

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

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", fecha = DateTimeOffset.UtcNow })).AllowAnonymous();
app.MapControllers();

await app.InicializarUsuarioInicialAsync();

app.Run();
