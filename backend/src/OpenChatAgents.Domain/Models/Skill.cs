namespace OpenChatAgents.Domain.Models;

public class Skill
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string Description { get; set; } = string.Empty;
    public required string Content { get; set; }
    /// <summary>Where an imported skill came from (raw GitHub URL); null for skills created locally.</summary>
    public string? SourceUrl { get; set; }
    /// <summary>True when the content came from a third party; drives the provenance badge and the agent-save warning.</summary>
    public bool IsImported { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User? CreatedByUser { get; set; }
    public ICollection<AgentSkill> AgentLinks { get; set; } = [];
}
