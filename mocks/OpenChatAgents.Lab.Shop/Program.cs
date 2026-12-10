using OpenChatAgents.Lab.Common;
using Microsoft.EntityFrameworkCore;
using OpenChatAgents.Lab.Shop;

var builder = WebApplication.CreateBuilder(args);

var dbPath = builder.Configuration["Lab:DbPath"] ?? "data/shop.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
builder.Services.AddDbContextFactory<ShopDb>(o => o.UseSqlite($"Data Source={dbPath}"));

// Sem sessão: a plataforma reconecta a cada turno do chat e nenhuma tool guarda estado.
builder.Services
    .AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithToolsFromAssembly(); // tools estáticas com [McpServerToolType]

builder.Services.AddLabAssetUploader(builder.Configuration); // imagens do seed -> MinIO (lab/), sem derrubar o mock

var app = builder.Build();

await ProductSeed.EnsureAsync(app.Services.GetRequiredService<IDbContextFactory<ShopDb>>(), app.Logger);

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapMcp("/mcp");

app.Run();
