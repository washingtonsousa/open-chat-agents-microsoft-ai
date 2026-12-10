using OpenChatAgents.Application.Dtos;
using OpenChatAgents.Application.Exceptions;
using OpenChatAgents.Domain.Abstractions;
using OpenChatAgents.Domain.Repositories;
using Models = OpenChatAgents.Domain.Models;

namespace OpenChatAgents.Application.Services;

public class SkillSourceService(ISkillSourceRepository repo, IRemoteSkillFetcher fetcher)
{
    public async Task<Models.SkillSource> CreateAsync(SkillSourceCreate payload, Guid createdByUserId)
    {
        var (repoUrl, repoName) = NormalizeRepoUrl(payload.RepoUrl);

        if (await repo.GetByRepoUrlAsync(repoUrl) is not null)
            throw ApiException.Conflict("Essa fonte já está cadastrada.");

        return await repo.CreateAsync(new Models.SkillSource
        {
            Name = string.IsNullOrWhiteSpace(payload.Name) ? repoName : payload.Name.Trim(),
            RepoUrl = repoUrl,
            CreatedByUserId = createdByUserId,
        });
    }

    public Task<List<Models.SkillSource>> ListAsync() => repo.ListAllAsync();

    public async Task DeleteAsync(Guid id)
    {
        if (!await repo.DeleteAsync(id))
            throw ApiException.NotFound($"Fonte {id} não encontrada.");
    }

    /// <summary>Lists the valid skills of a source; entries without a parseable SKILL.md are skipped.</summary>
    public async Task<CatalogResponse> ListSkillsAsync(Guid sourceId)
    {
        var source = await repo.GetByIdAsync(sourceId)
            ?? throw ApiException.NotFound($"Fonte {sourceId} não encontrada.");

        RemoteSkillListing listing;
        try
        {
            listing = await fetcher.ListSkillsAsync(source.RepoUrl);
        }
        catch (RemoteFetchException ex)
        {
            var api = ex.ToApiException();
            throw new ApiException(api.StatusCode, $"A fonte '{source.Name}' está indisponível: {ex.Message}");
        }

        var skills = new List<CatalogSkill>();
        foreach (var item in listing.Items)
        {
            try
            {
                var parsed = SkillMarkdown.Parse(item.Content);
                skills.Add(new CatalogSkill { Folder = item.Folder, Name = parsed.Name, Description = parsed.Description, Url = item.FileUrl });
            }
            catch (FormatException)
            {
                // invalid SKILL.md: omitted, never fails the whole listing
            }
        }

        return new CatalogResponse { Skills = skills, Total = skills.Count, Outdated = listing.Outdated };
    }

    private (string RepoUrl, string Name) NormalizeRepoUrl(string input)
    {
        var trimmed = input.Trim();
        if (!fetcher.IsAllowedUrl(trimmed)
            || !new Uri(trimmed).Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
            throw ApiException.BadRequest("A fonte deve ser um repositório https://github.com/<dono>/<repo>.");

        var seg = new Uri(trimmed).AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (seg.Length < 2)
            throw ApiException.BadRequest("A fonte deve ser um repositório https://github.com/<dono>/<repo>.");

        var repo = seg[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? seg[1][..^4] : seg[1];
        return ($"https://github.com/{seg[0]}/{repo}", repo);
    }
}
