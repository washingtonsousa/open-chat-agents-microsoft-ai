using System.Text.Json;
using Microsoft.Extensions.Options;
using OpenChatAgents.Domain.Abstractions;
using OpenChatAgents.Domain.Options;

namespace OpenChatAgents.Infrastructure.WebSearch;

/// <summary>SearXNG JSON search. Fixed endpoint from settings, bounded time and size, any failure → WebSearchUnavailableException.</summary>
public class SearxngWebSearchClient : IWebSearchClient
{
    private const int MaxParsedResults = 30;
    private readonly HttpClient _http;
    private readonly WebSearchOptions _options;

    public SearxngWebSearchClient(IOptions<AppOptions> options)
    {
        _options = options.Value.WebSearch;
        // Redirects are not followed: the endpoint is a fixed internal service.
        _http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var url = $"{_options.BaseUrl.TrimEnd('/')}/search?q={Uri.EscapeDataString(query)}&format=json&language={Uri.EscapeDataString(_options.Language)}";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw new WebSearchUnavailableException($"O provedor de busca respondeu {(int)response.StatusCode}.");

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            int read;
            while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
            {
                if (buffer.Length + read > _options.MaxResponseBytes)
                    throw new WebSearchUnavailableException("A resposta do provedor de busca excedeu o tamanho máximo.");
                buffer.Write(chunk, 0, read);
            }

            buffer.Position = 0;
            using var doc = await JsonDocument.ParseAsync(buffer, cancellationToken: timeout.Token);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                throw new WebSearchUnavailableException("Resposta inesperada do provedor de busca.");

            var list = new List<WebSearchResult>();
            foreach (var item in results.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var title = Str(item, "title");
                var link = Str(item, "url");
                if (string.IsNullOrWhiteSpace(link)) continue;
                list.Add(new WebSearchResult(title ?? "", link, Str(item, "content") ?? "", Str(item, "thumbnail") ?? Str(item, "img_src")));
                if (list.Count >= MaxParsedResults) break;
            }
            return list;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new WebSearchUnavailableException("A busca excedeu o tempo limite.");
        }
        catch (HttpRequestException ex)
        {
            throw new WebSearchUnavailableException("Não foi possível alcançar o provedor de busca.", ex);
        }
        catch (JsonException ex)
        {
            throw new WebSearchUnavailableException("O provedor de busca devolveu uma resposta inválida.", ex);
        }
    }

    private static string? Str(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
