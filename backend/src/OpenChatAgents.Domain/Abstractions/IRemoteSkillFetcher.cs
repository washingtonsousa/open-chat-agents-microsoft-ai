namespace OpenChatAgents.Domain.Abstractions;

public enum RemoteFetchError
{
    /// <summary>Host/URL is not allowed; no outbound call was made (or a redirect left the allowlist).</summary>
    Disallowed,
    TooLarge,
    NotFound,
    RateLimited,
    Unavailable,
}

public class RemoteFetchException(RemoteFetchError error, string message) : Exception(message)
{
    public RemoteFetchError Error { get; } = error;
}

/// <summary>A single fetched SKILL.md. <paramref name="HasBundledFiles"/> is true when its folder holds other files.</summary>
public record RemoteSkillFile(string Content, string ResolvedUrl, bool HasBundledFiles);

/// <summary>One skill found in a source repository: its folder, raw file URL and raw SKILL.md text.</summary>
public record RemoteSkillItem(string Folder, string FileUrl, string Content);

public record RemoteSkillListing(IReadOnlyList<RemoteSkillItem> Items, bool Outdated);

/// <summary>
/// Outbound access to remote skill content. The implementation owns every SSRF defense (host
/// allowlist, redirect re-validation, size cap, timeout) so callers never touch HttpClient.
/// </summary>
public interface IRemoteSkillFetcher
{
    /// <summary>Returns true when <paramref name="url"/> is an absolute https URL on an allowed host.</summary>
    bool IsAllowedUrl(string url);

    Task<RemoteSkillFile> FetchSkillFileAsync(string url, CancellationToken ct = default);

    Task<RemoteSkillListing> ListSkillsAsync(string repoUrl, CancellationToken ct = default);
}
