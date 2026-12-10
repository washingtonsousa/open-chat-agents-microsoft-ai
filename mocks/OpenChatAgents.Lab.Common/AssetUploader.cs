using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Minio;
using Minio.DataModel.Args;
using Minio.Exceptions;

namespace OpenChatAgents.Lab.Common;

/// <summary>Opções de envio (seção <c>Lab:Minio</c>); o bucket é o mesmo da plataforma e o prefixo fixo é <c>lab/</c>.</summary>
public class AssetUploadOptions
{
    public string Endpoint { get; set; } = "";
    public string AccessKey { get; set; } = "minioadmin";
    public string SecretKey { get; set; } = "minioadmin";
    public string Bucket { get; set; } = "kb-documents";
    public bool UseSsl { get; set; }
    public string AssetsDir { get; set; } = "assets";
    public int RetryDelaySeconds { get; set; } = 30;
    public bool Enabled => !string.IsNullOrWhiteSpace(Endpoint);
}

/// <summary>
/// Envia as imagens do seed ao MinIO sob <c>lab/&lt;chave&gt;</c> na partida: idempotente (não reenvia o que já existe) e tolerante a falhas
/// (nunca derruba o mock; faz uma segunda tentativa em segundo plano).
/// </summary>
public sealed class AssetUploader(AssetUploadOptions options, ILogger<AssetUploader> logger) : BackgroundService
{
    public const string Prefix = "lab/";

    /// <summary>Todas as chaves (relativas à pasta de ativos, com '/') de arquivos de imagem.</summary>
    public static IReadOnlyList<string> ListKeys(string assetsDir)
    {
        if (!Directory.Exists(assetsDir)) return Array.Empty<string>();
        var root = Path.GetFullPath(assetsDir);
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(f => ContentTypeFor(f) is not null)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .OrderBy(k => k, StringComparer.Ordinal).ToList();
    }

    public static string? ContentTypeFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => null,
    };

    /// <summary>Devolve (enviados, jáExistiam). Lança se o MinIO estiver inacessível.</summary>
    public async Task<(int Uploaded, int Existing)> UploadMissingAsync(CancellationToken ct)
    {
        var client = new MinioClient().WithEndpoint(options.Endpoint).WithCredentials(options.AccessKey, options.SecretKey)
            .WithSSL(options.UseSsl).Build();
        if (!await client.BucketExistsAsync(new BucketExistsArgs().WithBucket(options.Bucket), ct))
            await client.MakeBucketAsync(new MakeBucketArgs().WithBucket(options.Bucket), ct);

        int uploaded = 0, existing = 0;
        foreach (var key in ListKeys(options.AssetsDir))
        {
            ct.ThrowIfCancellationRequested();
            var objectKey = Prefix + key;
            try
            {
                await client.StatObjectAsync(new StatObjectArgs().WithBucket(options.Bucket).WithObject(objectKey), ct);
                existing++;
                continue;
            }
            catch (ObjectNotFoundException) { }

            var file = Path.Combine(options.AssetsDir, key);
            await using var stream = File.OpenRead(file);
            await client.PutObjectAsync(new PutObjectArgs().WithBucket(options.Bucket).WithObject(objectKey)
                .WithStreamData(stream).WithObjectSize(stream.Length).WithContentType(ContentTypeFor(file)!), ct);
            uploaded++;
        }
        return (uploaded, existing);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("Envio de imagens desativado (Lab:Minio:Endpoint vazio)");
            return;
        }
        for (var attempt = 1; attempt <= 2 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                var (uploaded, existing) = await UploadMissingAsync(stoppingToken);
                logger.LogInformation("Imagens em {Bucket}/{Prefix}: {Uploaded} enviadas, {Existing} já existiam", options.Bucket, Prefix, uploaded, existing);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogWarning("Envio de imagens falhou (tentativa {Attempt}/2): {Message}", attempt, ex.Message);
                if (attempt == 1)
                    try { await Task.Delay(TimeSpan.FromSeconds(options.RetryDelaySeconds), stoppingToken); } catch (OperationCanceledException) { return; }
            }
        }
    }
}

public static class AssetUploaderExtensions
{
    /// <summary>Registra o envio em segundo plano; lê <c>Lab:Minio:*</c> e <c>Lab:AssetsDir</c>.</summary>
    public static IServiceCollection AddLabAssetUploader(this IServiceCollection services, IConfiguration configuration)
    {
        var o = new AssetUploadOptions();
        configuration.GetSection("Lab:Minio").Bind(o);
        o.AssetsDir = configuration["Lab:AssetsDir"] ?? Path.Combine(AppContext.BaseDirectory, "assets");
        services.AddSingleton(o);
        services.AddHostedService<AssetUploader>();
        return services;
    }
}
