using OpenChatAgents.Domain.Models;

namespace OpenChatAgents.Domain.Repositories;

public interface ISkillSourceRepository
{
    Task<SkillSource> CreateAsync(SkillSource source);
    Task<SkillSource?> GetByIdAsync(Guid id);
    Task<SkillSource?> GetByRepoUrlAsync(string repoUrl);
    Task<List<SkillSource>> ListAllAsync();
    Task<bool> DeleteAsync(Guid id);
}
