using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenChatAgents.Application.Exceptions;
using OpenChatAgents.Application.Services;
using OpenChatAgents.Domain.Abstractions;
using OpenChatAgents.Domain.Options;
using OpenChatAgents.Domain.Repositories;
using OpenChatAgents.Domain.VectorStore;
using OpenChatAgents.Infrastructure.Agents;
using OpenChatAgents.Infrastructure.BuiltInTools;
using OpenChatAgents.Infrastructure.Data;
using OpenChatAgents.Infrastructure.Mcp;
using OpenChatAgents.Infrastructure.Persistence;
using OpenChatAgents.Infrastructure.Security;
using OpenChatAgents.Infrastructure.Skills;
using OpenChatAgents.Infrastructure.WebSearch;
using OpenChatAgents.Infrastructure.Storage;
using OpenChatAgents.Infrastructure.Telemetry;
using OpenChatAgents.Infrastructure.VectorStore;
using Weaviate.Client.DependencyInjection;
using Weaviate.Client.VectorData.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));
var appOptions = builder.Configuration.GetSection(AppOptions.SectionName).Get<AppOptions>() ?? new AppOptions();

builder.AddOpenChatAgentsTelemetry("OpenChatAgents.Api", includeAspNetCore: true);

var jsonSerializerOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower,
};
builder.Services.AddSingleton(jsonSerializerOptions);

builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    o.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHttpClient();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Auth
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = appOptions.Jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = appOptions.Jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(appOptions.Jwt.Secret)),
        };
    });
builder.Services.AddAuthorization();

// Weaviate (vector store)
builder.Services.AddWeaviate(options =>
{
    options.RestEndpoint = appOptions.Weaviate.RestEndpoint;
    options.RestPort = (ushort)appOptions.Weaviate.RestPort;
    options.GrpcEndpoint = appOptions.Weaviate.GrpcEndpoint;
    options.GrpcPort = (ushort)appOptions.Weaviate.GrpcPort;
    options.UseSsl = appOptions.Weaviate.UseSsl;
});
builder.Services.AddWeaviateVectorStore();

// Repositories (Infrastructure implementa as interfaces definidas no Domain)
builder.Services.AddScoped<IAgentRepository, AgentRepository>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IKnowledgeBaseRepository, KnowledgeBaseRepository>();
builder.Services.AddScoped<IKbDocumentRepository, KbDocumentRepository>();
builder.Services.AddScoped<IMcpServerRepository, McpServerRepository>();
builder.Services.AddScoped<IConsumerApplicationRepository, ConsumerApplicationRepository>();
builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<ISkillSourceRepository, SkillSourceRepository>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IRemoteSkillFetcher, GitHubSkillFetcher>();

// Application services (casos de uso)
builder.Services.AddScoped<AgentService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<KnowledgeBaseService>();
builder.Services.AddScoped<KbRetrievalService>();
builder.Services.AddScoped<McpServerService>();
builder.Services.AddScoped<ConsumerApplicationService>();
builder.Services.AddScoped<SkillService>();
builder.Services.AddScoped<SkillSourceService>();

// Infrastructure (implementações concretas das portas do Domain)
// IChatAgentFactory/IMcpToolFactory são Scoped (não Singleton) porque, transitivamente, dependem
// de IBuiltInToolProvider implementações Scoped (ex.: SkillCreatorToolProvider -> ISkillRepository
// -> AppDbContext) — um Singleton capturaria esse DbContext pra sempre, o que é um bug sério de DI.
builder.Services.AddScoped<IChatAgentFactory, ChatAgentFactory>();
builder.Services.AddScoped<IMcpToolFactory, McpToolFactory>();
builder.Services.AddSingleton<IEmbeddingClientFactory, EmbeddingClientFactory>();
builder.Services.AddSingleton<BedrockModelCatalog>();
builder.Services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
builder.Services.AddSingleton<IObjectStore, MinioObjectStore>();
builder.Services.AddSingleton<IKbVectorStore, KbVectorStore>();
builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();

// Ferramentas embutidas (rodam nativas no mesmo processo, mas aparecem como "servidor MCP" na UI)
builder.Services.AddSingleton<IBuiltInToolProvider, FilesystemToolProvider>();
builder.Services.AddSingleton<IBuiltInToolProvider, DateTimeToolProvider>();
builder.Services.AddSingleton<IBuiltInToolProvider, GenerativeUiToolProvider>();
builder.Services.AddSingleton<IBuiltInToolProvider, WebSearchToolProvider>();
builder.Services.AddSingleton<IWebSearchClient, SearxngWebSearchClient>();
builder.Services.AddScoped<IBuiltInToolProvider, SkillCreatorToolProvider>();

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/keys"))
    .SetApplicationName("OpenChatAgents");

// Domain services puros
builder.Services.AddSingleton<OpenChatAgents.Domain.Services.ModerationService>();

var corsOrigins = builder.Configuration
    .GetSection($"{AppOptions.SectionName}:CorsOrigins")
    .Get<string[]>() ?? ["http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

var app = builder.Build();

// A busca web usa um endereço fixo de configuração; um valor inválido deve falhar já na partida,
// e não no primeiro chat que carregar a ferramenta.
var webSearchUrl = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AppOptions>>().Value.WebSearch.BaseUrl;
if (!Uri.TryCreate(webSearchUrl, UriKind.Absolute, out var webSearchUri) || webSearchUri.Scheme is not ("http" or "https"))
    throw new InvalidOperationException($"AppSettings:WebSearch:BaseUrl inválido: '{webSearchUrl}' (use uma URL http/https).");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var userService = scope.ServiceProvider.GetRequiredService<UserService>();
    await userService.EnsureDefaultAdminAsync();

    var mcpServerService = scope.ServiceProvider.GetRequiredService<McpServerService>();
    await mcpServerService.EnsureBuiltInServersAsync();
}

app.UseCors();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var exception = feature?.Error;

        var (statusCode, detail) = exception switch
        {
            ApiException apiEx => ((int)apiEx.StatusCode, apiEx.Detail),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno do servidor."),
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { detail }, jsonSerializerOptions);
    });
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
