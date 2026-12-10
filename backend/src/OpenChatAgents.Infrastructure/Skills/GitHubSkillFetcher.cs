using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenChatAgents.Domain.Abstractions;
using OpenChatAgents.Domain.Options;

namespace OpenChatAgents.Infrastructure.Skills;

/// <summary>
/// The single outbound path for remote skills. Only github.com / raw.githubusercontent.com are ever
/// contacted for content (api.github.com for listings), redirects are followed by hand and every hop
/// is re-checked against the allowlist, size is capped while streaming and each call has a timeout.
/// </summary>
public class GitHubSkillFetcher : IRemoteSkillFetcher, IDisposable
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "github.com", "raw.githubusercontent.com",
    };

    private const int MaxRedirects = 3;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan StaleRetention = TimeSpan.FromHours(24);

    private readonly HttpClient _http;
    private readonly SkillSourcesOptions _options;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GitHubSkillFetcher> _logger;

    public GitHubSkillFetcher(IOptions<AppOptions> options, IMemoryCache cache, ILogger<GitHubSkillFetcher> logger)
        // AllowAutoRedirect=false: redirects are handled manually so each hop can be validated.
        : this(options, cache, logger, new SocketsHttpHandler { AllowAutoRedirect = false })
    {
    }

    /// <summary>Test seam: lets a check inject a fake handler (it must not auto-follow redirects).</summary>
    internal GitHubSkillFetcher(IOptions<AppOptions> options, IMemoryCache cache, ILogger<GitHubSkillFetcher> logger, HttpMessageHandler handler)
    {
        _options = options.Value.SkillSources;
        _cache = cache;
        _logger = logger;
        _http = new HttpClient(handler) { Timeout = RequestTimeout };
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("OpenChatAgents", "1.0"));
    }

    public bool IsAllowedUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.IsNullOrEmpty(uri.UserInfo)
        && AllowedHosts.Contains(uri.Host);

    // ---- single file ---------------------------------------------------------------------

    public async Task<RemoteSkillFile> FetchSkillFileAsync(string url, CancellationToken ct = default)
    {
        var rawUrl = NormalizeToRaw(url);
        var content = await GetTextAsync(rawUrl, ct);
        var bundled = await HasBundledFilesAsync(rawUrl, ct);
        return new RemoteSkillFile(content, rawUrl, bundled);
    }

    /// <summary>Turns a github.com blob URL into its raw.githubusercontent.com equivalent; validates the allowlist.</summary>
    internal string NormalizeToRaw(string url)
    {
        if (!IsAllowedUrl(url))
            throw new RemoteFetchException(RemoteFetchError.Disallowed,
                "Só são aceitas URLs https de github.com ou raw.githubusercontent.com.");

        var uri = new Uri(url);
        if (uri.Host.Equals("raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase))
            return uri.GetLeftPart(UriPartial.Path);

        // https://github.com/{owner}/{repo}/blob/{ref}/{path...}
        var seg = uri.AbsolutePath.Trim('/').Split('/');
        if (seg.Length < 5 || seg[2] != "blob")
            throw new RemoteFetchException(RemoteFetchError.Disallowed,
                "A URL deve apontar para um arquivo (https://github.com/<dono>/<repo>/blob/<branch>/<caminho>/SKILL.md).");

        return $"https://raw.githubusercontent.com/{seg[0]}/{seg[1]}/{string.Join('/', seg[3..])}";
    }

    private async Task<string> GetTextAsync(string url, CancellationToken ct)
    {
        var current = url;
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            if (!IsAllowedUrl(current))
                throw new RemoteFetchException(RemoteFetchError.Disallowed, "O destino do redirecionamento não é permitido.");

            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            using var response = await SendAsync(request, ct);

            if ((int)response.StatusCode is >= 300 and < 400)
            {
                var location = response.Headers.Location;
                if (location is null)
                    throw new RemoteFetchException(RemoteFetchError.Unavailable, "Redirecionamento inválido.");
                current = new Uri(new Uri(current), location).ToString();
                continue;
            }

            ThrowForStatus(response);
            return await ReadLimitedAsync(response, ct);
        }

        throw new RemoteFetchException(RemoteFetchError.Disallowed, "Redirecionamentos demais.");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            return await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Falha ao buscar {Url}", request.RequestUri);
            throw new RemoteFetchException(RemoteFetchError.Unavailable, "Não foi possível acessar o GitHub.");
        }
    }

    private static void ThrowForStatus(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;

        var rateLimited = response.StatusCode == HttpStatusCode.TooManyRequests
            || (response.StatusCode == HttpStatusCode.Forbidden
                && response.Headers.TryGetValues("X-RateLimit-Remaining", out var v) && v.FirstOrDefault() == "0");
        if (rateLimited)
            throw new RemoteFetchException(RemoteFetchError.RateLimited,
                "Limite de requisições do GitHub atingido. Configure AppSettings:SkillSources:GitHubToken para aumentá-lo.");

        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new RemoteFetchException(RemoteFetchError.NotFound, "Arquivo ou repositório não encontrado (ou não é público).");

        throw new RemoteFetchException(RemoteFetchError.Unavailable, $"O GitHub respondeu {(int)response.StatusCode}.");
    }

    private async Task<string> ReadLimitedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var limit = _options.MaxFileBytes;
        if (response.Content.Headers.ContentLength is { } declared && declared > limit)
            throw new RemoteFetchException(RemoteFetchError.TooLarge, $"O arquivo excede o limite de {limit / 1024} KB.");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > limit)
                throw new RemoteFetchException(RemoteFetchError.TooLarge, $"O arquivo excede o limite de {limit / 1024} KB.");
        }
        return new UTF8Encoding(false, false).GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>Best effort: true when the SKILL.md's folder contains other files. Never fails the import.</summary>
    private async Task<bool> HasBundledFilesAsync(string rawUrl, CancellationToken ct)
    {
        try
        {
            // https://raw.githubusercontent.com/{owner}/{repo}/{ref}/{dir...}/SKILL.md
            var seg = new Uri(rawUrl).AbsolutePath.Trim('/').Split('/');
            if (seg.Length < 4) return false;
            var dir = string.Join('/', seg[3..^1]);
            var json = await GetApiJsonAsync($"repos/{seg[0]}/{seg[1]}/contents/{dir}?ref={Uri.EscapeDataString(seg[2])}", ct);
            return json.ValueKind == JsonValueKind.Array
                && json.EnumerateArray().Any(e => !string.Equals(e.GetProperty("name").GetString(), seg[^1], StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is RemoteFetchException or JsonException or KeyNotFoundException)
        {
            return false;
        }
    }

    // ---- source listing ------------------------------------------------------------------

    public async Task<RemoteSkillListing> ListSkillsAsync(string repoUrl, CancellationToken ct = default)
    {
        var (owner, repo) = ParseRepo(repoUrl);
        var key = $"skill-source:{owner}/{repo}".ToLowerInvariant();

        if (_cache.TryGetValue<CachedListing>(key, out var cached) && cached!.FetchedAt > DateTimeOffset.UtcNow.AddMinutes(-_options.CacheMinutes))
            return new RemoteSkillListing(cached.Items, false);

        try
        {
            var items = await BuildListingAsync(owner, repo, ct);
            _cache.Set(key, new CachedListing(items, DateTimeOffset.UtcNow), StaleRetention);
            return new RemoteSkillListing(items, false);
        }
        catch (RemoteFetchException ex) when (ex.Error is RemoteFetchError.RateLimited or RemoteFetchError.Unavailable && cached is not null)
        {
            _logger.LogWarning(ex, "Servindo listagem em cache (possivelmente desatualizada) de {Repo}", repoUrl);
            return new RemoteSkillListing(cached.Items, true);
        }
    }

    private async Task<IReadOnlyList<RemoteSkillItem>> BuildListingAsync(string owner, string repo, CancellationToken ct)
    {
        var root = await ListDirsAsync(owner, repo, "", ct);
        var baseDir = root.Contains("skills", StringComparer.OrdinalIgnoreCase) ? root.First(d => d.Equals("skills", StringComparison.OrdinalIgnoreCase)) : null;
        var candidates = baseDir is null
            ? root.ToList()
            : (await ListDirsAsync(owner, repo, baseDir, ct)).Select(d => $"{baseDir}/{d}").ToList();

        var results = new List<RemoteSkillItem>();
        using var gate = new SemaphoreSlim(4);
        var tasks = candidates.Take(_options.MaxSkillsPerSource).Select(async dir =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var fileUrl = $"https://raw.githubusercontent.com/{owner}/{repo}/HEAD/{dir}/SKILL.md";
                try { return new RemoteSkillItem(dir.Split('/')[^1], fileUrl, await GetTextAsync(fileUrl, ct)); }
                catch (RemoteFetchException ex) when (ex.Error is RemoteFetchError.NotFound or RemoteFetchError.TooLarge) { return null; }
            }
            finally { gate.Release(); }
        });

        foreach (var item in await Task.WhenAll(tasks))
            if (item is not null) results.Add(item);
        return results.OrderBy(r => r.Folder, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<List<string>> ListDirsAsync(string owner, string repo, string path, CancellationToken ct)
    {
        var json = await GetApiJsonAsync($"repos/{owner}/{repo}/contents/{path}", ct);
        if (json.ValueKind != JsonValueKind.Array) return [];
        return json.EnumerateArray()
            .Where(e => e.GetProperty("type").GetString() == "dir")
            .Select(e => e.GetProperty("name").GetString()!)
            .Where(n => !n.StartsWith('.'))
            .ToList();
    }

    private async Task<JsonElement> GetApiJsonAsync(string relativePath, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/{relativePath}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        // The token is only ever attached to api.github.com requests built here.
        if (!string.IsNullOrWhiteSpace(_options.GitHubToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.GitHubToken);

        using var response = await SendAsync(request, ct);
        ThrowForStatus(response);
        var text = await ReadLimitedAsync(response, ct);
        using var doc = JsonDocument.Parse(text);
        return doc.RootElement.Clone();
    }

    internal static (string Owner, string Repo) ParseRepo(string repoUrl)
    {
        if (!Uri.TryCreate(repoUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
            throw new RemoteFetchException(RemoteFetchError.Disallowed, "A fonte deve ser um repositório https://github.com/<dono>/<repo>.");

        var seg = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (seg.Length < 2)
            throw new RemoteFetchException(RemoteFetchError.Disallowed, "A fonte deve ser um repositório https://github.com/<dono>/<repo>.");

        return (seg[0], seg[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? seg[1][..^4] : seg[1]);
    }

    private sealed record CachedListing(IReadOnlyList<RemoteSkillItem> Items, DateTimeOffset FetchedAt);

    public void Dispose() => _http.Dispose();
}
