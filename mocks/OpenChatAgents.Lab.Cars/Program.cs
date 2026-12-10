using OpenChatAgents.Lab.Common;
using Microsoft.EntityFrameworkCore;
using OpenChatAgents.Lab.Cars;

var builder = WebApplication.CreateBuilder(args);

var dbPath = builder.Configuration["Lab:DbPath"] ?? "data/cars.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
builder.Services.AddDbContextFactory<CarsDb>(o => o.UseSqlite($"Data Source={dbPath}"));

// Sem sessão: a plataforma reconecta a cada turno do chat e nenhuma tool guarda estado.
builder.Services
    .AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithToolsFromAssembly(); // tools estáticas com [McpServerToolType]; WithTools(typeof(...)) não as registrou

builder.Services.AddLabAssetUploader(builder.Configuration); // imagens do seed -> MinIO (lab/), sem derrubar o mock

var app = builder.Build();

await CarSeed.EnsureAsync(app.Services.GetRequiredService<IDbContextFactory<CarsDb>>(), app.Logger);

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapMcp("/mcp");

app.Run();
