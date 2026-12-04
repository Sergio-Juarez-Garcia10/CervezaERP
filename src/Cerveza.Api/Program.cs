using Cerveza.Application;
using Cerveza.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", fecha = DateTimeOffset.UtcNow }));

app.Run();
