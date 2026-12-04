using Cerveza.Api.Infraestructura;
using Cerveza.Application;
using Cerveza.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorExcepciones>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", fecha = DateTimeOffset.UtcNow }));
app.MapControllers();

app.Run();
