using OpenChatAgents.Application.Dtos;
using OpenChatAgents.Application.Exceptions;
using OpenChatAgents.Domain.Abstractions;
using OpenChatAgents.Domain.Repositories;
using Models = OpenChatAgents.Domain.Models;

namespace OpenChatAgents.Application.Services;

public class SkillService(ISkillRepository repo, IRemoteSkillFetcher fetcher)
{
    public async Task<Models.Skill> CreateAsync(SkillCreate payload, Guid createdByUserId)
    {
        var existing = await repo.GetByNameAsync(payload.Name.Trim());
        if (existing is not null)
            throw ApiException.Conflict($"Já existe uma skill com o nome '{payload.Name}'.");

        var skill = new Models.Skill
        {
            Name = payload.Name.Trim(),
            Description = payload.Description,
            Content = payload.Content,
            CreatedByUserId = createdByUserId,
        };

        return await repo.CreateAsync(skill);
    }

    public async Task<Models.Skill> GetAsync(Guid id)
    {
        var skill = await repo.GetByIdAsync(id);
        if (skill is null)
            throw ApiException.NotFound($"Skill {id} não encontrada.");
        return skill;
    }

    public Task<List<Models.Skill>> ListAsync() => repo.ListAllAsync();

    public const int MaxSkillsPerTurn = 3;

    /// <summary>Resolve as skills invocadas num turno: deduplica, limita a 3 e rejeita ids inexistentes.</summary>
    public async Task<List<Models.Skill>> ResolveForTurnAsync(IEnumerable<Guid>? ids)
    {
        var distinct = (ids ?? []).Distinct().ToList();
        if (distinct.Count > MaxSkillsPerTurn)
            throw ApiException.BadRequest($"No máximo {MaxSkillsPerTurn} skills por mensagem.");
        var result = new List<Models.Skill>();
        foreach (var id in distinct)
            result.Add(await GetAsync(id));
        return result;
    }

    public async Task<Models.Skill> UpdateAsync(Guid id, SkillUpdate payload)
    {
        var skill = await GetAsync(id);
        if (payload.Name is not null && payload.Name != skill.Name)
        {
            var existing = await repo.GetByNameAsync(payload.Name);
            if (existing is not null)
                throw ApiException.Conflict($"Já existe uma skill com o nome '{payload.Name}'.");
        }

        var update = new SkillUpdateFields(payload.Name, payload.Description, payload.Content);
        return await repo.UpdateAsync(skill, update);
    }

    /// <summary>Renders a skill as a portable SKILL.md (frontmatter name/description + content body).</summary>
    public async Task<string> ExportAsync(Guid id)
    {
        var skill = await GetAsync(id);
        return SkillMarkdown.Serialize(skill.Name, skill.Description, skill.Content);
    }

    /// <summary>Fetches and parses a remote SKILL.md without persisting anything.</summary>
    public async Task<SkillImportPreview> PreviewImportAsync(string url)
    {
        var (parsed, file) = await FetchAndParseAsync(url);
        var existing = await repo.GetByNameAsync(parsed.Name);
        return new SkillImportPreview
        {
            Name = parsed.Name,
            Description = parsed.Description,
            Content = parsed.Content,
            SourceUrl = file.ResolvedUrl,
            HasBundledFiles = file.HasBundledFiles,
            BundledFilesNotice = file.HasBundledFiles
                ? "A pasta desta skill tem outros arquivos (scripts ou recursos). Só o SKILL.md é importado; esses arquivos não são suportados."
                : null,
            NameConflict = existing is not null,
        };
    }

    /// <summary>Re-fetches the URL (never trusts client-supplied content) and creates the skill as imported.</summary>
    public async Task<Models.Skill> ImportAsync(SkillImportRequest request, Guid createdByUserId)
    {
        var (parsed, file) = await FetchAndParseAsync(request.Url);
        var name = (string.IsNullOrWhiteSpace(request.Name) ? parsed.Name : request.Name).Trim();

        if (await repo.GetByNameAsync(name) is not null)
            throw ApiException.Conflict($"Já existe uma skill com o nome '{name}'. Escolha outro nome para importar.");

        return await repo.CreateAsync(new Models.Skill
        {
            Name = name,
            Description = parsed.Description,
            Content = parsed.Content,
            SourceUrl = file.ResolvedUrl,
            IsImported = true,
            CreatedByUserId = createdByUserId,
        });
    }

    private async Task<(ParsedSkill Parsed, RemoteSkillFile File)> FetchAndParseAsync(string url)
    {
        RemoteSkillFile file;
        try
        {
            file = await fetcher.FetchSkillFileAsync(url.Trim());
        }
        catch (RemoteFetchException ex)
        {
            throw ex.ToApiException();
        }

        try
        {
            return (SkillMarkdown.Parse(file.Content), file);
        }
        catch (FormatException ex)
        {
            throw ApiException.BadRequest(ex.Message);
        }
    }

    public async Task DeleteAsync(Guid id)
    {
        var deleted = await repo.DeleteAsync(id);
        if (!deleted)
            throw ApiException.NotFound($"Skill {id} não encontrada.");
    }
}
