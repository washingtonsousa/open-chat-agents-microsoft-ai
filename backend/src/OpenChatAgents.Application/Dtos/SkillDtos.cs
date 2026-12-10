using System.ComponentModel.DataAnnotations;
using Models = OpenChatAgents.Domain.Models;

namespace OpenChatAgents.Application.Dtos;

public class SkillCreate
{
    [Required, StringLength(255, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public string Content { get; set; } = string.Empty;
}

public class SkillUpdate
{
    [StringLength(255, MinimumLength = 1)]
    public string? Name { get; set; }

    public string? Description { get; set; }

    [MinLength(1)]
    public string? Content { get; set; }
}

public class SkillResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsImported { get; set; }
    public string? SourceUrl { get; set; }
    public UserResponse? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public static SkillResponse FromEntity(Models.Skill skill) => new()
    {
        Id = skill.Id,
        Name = skill.Name,
        Description = skill.Description,
        Content = skill.Content,
        IsImported = skill.IsImported,
        SourceUrl = skill.SourceUrl,
        CreatedBy = skill.CreatedByUser is null ? null : UserResponse.FromEntity(skill.CreatedByUser),
        CreatedAt = skill.CreatedAt,
        UpdatedAt = skill.UpdatedAt,
    };
}

public class SkillListResponse
{
    public List<SkillResponse> Skills { get; set; } = [];
    public int Total { get; set; }
}

public class SkillImportRequest
{
    /// <summary>github.com blob URL or raw.githubusercontent.com URL of a SKILL.md.</summary>
    [Required, StringLength(2048, MinimumLength = 1)]
    public string Url { get; set; } = string.Empty;

    /// <summary>Optional name to use instead of the one in the file (e.g. to resolve a name conflict).</summary>
    [StringLength(255, MinimumLength = 1)]
    public string? Name { get; set; }
}

public class SkillImportPreview
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public bool HasBundledFiles { get; set; }
    public string? BundledFilesNotice { get; set; }
    /// <summary>True when a skill with this name already exists, so the user must pick another name.</summary>
    public bool NameConflict { get; set; }
}

public class SkillSourceCreate
{
    [StringLength(255)]
    public string? Name { get; set; }

    [Required, StringLength(2048, MinimumLength = 1)]
    public string RepoUrl { get; set; } = string.Empty;
}

public class SkillSourceResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RepoUrl { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public static SkillSourceResponse FromEntity(Models.SkillSource s) => new()
    {
        Id = s.Id, Name = s.Name, RepoUrl = s.RepoUrl, CreatedAt = s.CreatedAt,
    };
}

public class SkillSourceListResponse
{
    public List<SkillSourceResponse> Sources { get; set; } = [];
    public int Total { get; set; }
}

public class CatalogSkill
{
    public string Folder { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>Raw SKILL.md URL; pass it to the import preview/confirm endpoints.</summary>
    public string Url { get; set; } = string.Empty;
}

public class CatalogResponse
{
    public List<CatalogSkill> Skills { get; set; } = [];
    public int Total { get; set; }
    /// <summary>True when GitHub was unreachable/rate-limited and a cached listing was served.</summary>
    public bool Outdated { get; set; }
}
