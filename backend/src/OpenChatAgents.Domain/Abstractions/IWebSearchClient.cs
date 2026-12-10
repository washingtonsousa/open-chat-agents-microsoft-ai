namespace OpenChatAgents.Domain.Abstractions;

/// <summary>One raw search hit. Untrusted third-party text; callers must normalize before exposing it.</summary>
public record WebSearchResult(string Title, string Url, string Snippet, string? ImageUrl = null);

/// <summary>The search provider is unreachable, too slow, or answered something unusable.</summary>
public class WebSearchUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Port to a web search provider (SearXNG today). The endpoint comes from settings only, never from a model.</summary>
public interface IWebSearchClient
{
    /// <exception cref="WebSearchUnavailableException">provider down, timeout, or invalid response.</exception>
    Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, CancellationToken cancellationToken = default);
}
