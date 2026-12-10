namespace OpenChatAgents.Domain.Models;

/// <summary>An admin-registered GitHub repository that users can browse and import skills from.</summary>
public class SkillSource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string RepoUrl { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User? CreatedByUser { get; set; }
}
