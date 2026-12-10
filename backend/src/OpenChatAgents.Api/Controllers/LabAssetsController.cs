using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenChatAgents.Domain.Abstractions;

namespace OpenChatAgents.Api.Controllers;

/// <summary>
/// Imagens públicas do laboratório de mocks (carros e produtos fictícios). Anônima porque <c>&lt;img&gt;</c> não envia o
/// <c>Authorization</c>; só serve objetos sob o prefixo <c>lab/</c> do bucket, com chave validada por regex estrita
/// (sem <c>..</c>, sem barras duplas, só extensões de imagem), para nunca expor <c>kb/</c> nem <c>chat/</c>.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/lab-assets")]
public partial class LabAssetsController(IObjectStore objectStore, ILogger<LabAssetsController> logger) : ControllerBase
{
    private const string Prefix = "lab/";

    // segmentos de [a-z0-9_-], separados por '/', terminando em extensão permitida
    [GeneratedRegex(@"^(?:[a-z0-9][a-z0-9_-]*/)*[a-z0-9][a-z0-9_-]*\.(?:jpg|jpeg|png|webp)$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();

    [HttpGet("{**key}")]
    public async Task<IActionResult> Get(string? key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 200 || !KeyPattern().IsMatch(key))
            return NotFound();

        var contentType = Path.GetExtension(key).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null,
        };
        if (contentType is null) return NotFound();

        Stream stream;
        try
        {
            stream = await objectStore.GetObjectStreamAsync(Prefix + key, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug("Ativo do laboratório indisponível: {Key} ({Message})", key, ex.Message);
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=86400";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(stream, contentType);
    }
}
