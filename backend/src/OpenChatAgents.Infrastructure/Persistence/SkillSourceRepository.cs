using Microsoft.EntityFrameworkCore;
using OpenChatAgents.Domain.Models;
using OpenChatAgents.Domain.Repositories;
using OpenChatAgents.Infrastructure.Data;

namespace OpenChatAgents.Infrastructure.Persistence;

public class SkillSourceRepository(AppDbContext db) : ISkillSourceRepository
{
    public async Task<SkillSource> CreateAsync(SkillSource source)
    {
        db.SkillSources.Add(source);
        await db.SaveChangesAsync();
        return (await GetByIdAsync(source.Id))!;
    }

    public Task<SkillSource?> GetByIdAsync(Guid id) =>
        db.SkillSources.Include(s => s.CreatedByUser).FirstOrDefaultAsync(s => s.Id == id);

    public Task<SkillSource?> GetByRepoUrlAsync(string repoUrl) =>
        db.SkillSources.FirstOrDefaultAsync(s => s.RepoUrl == repoUrl);

    public Task<List<SkillSource>> ListAllAsync() =>
        db.SkillSources.Include(s => s.CreatedByUser).OrderBy(s => s.Name).ToListAsync();

    public async Task<bool> DeleteAsync(Guid id)
    {
        var source = await db.SkillSources.FirstOrDefaultAsync(s => s.Id == id);
        if (source is null) return false;
        db.SkillSources.Remove(source);
        await db.SaveChangesAsync();
        return true;
    }
}
