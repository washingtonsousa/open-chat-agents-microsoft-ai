using Microsoft.EntityFrameworkCore;
using OpenChatAgents.Domain.Models;
using OpenChatAgents.Domain.Repositories;
using OpenChatAgents.Infrastructure.Data;

namespace OpenChatAgents.Infrastructure.Persistence;

public class SessionRepository(AppDbContext db) : ISessionRepository
{
    public async Task<Session> CreateAsync(string title, Guid? agentId)
    {
        var session = new Session { Title = title, AgentId = agentId };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return (await GetByIdAsync(session.Id))!;
    }

    public Task<Session?> GetByIdAsync(Guid id) =>
        db.Sessions
            .Include(s => s.Agent).ThenInclude(a => a!.KnowledgeBaseLinks).ThenInclude(l => l.KnowledgeBase)
            .Include(s => s.Agent).ThenInclude(a => a!.McpServerLinks).ThenInclude(l => l.McpServer)
            .Include(s => s.Agent).ThenInclude(a => a!.SkillLinks).ThenInclude(l => l.Skill)
            .Include(s => s.Agent).ThenInclude(a => a!.SubAgentLinks).ThenInclude(l => l.SubAgent).ThenInclude(sa => sa!.McpServerLinks).ThenInclude(l => l.McpServer)
            .Include(s => s.Agent).ThenInclude(a => a!.SubAgentLinks).ThenInclude(l => l.SubAgent).ThenInclude(sa => sa!.SkillLinks).ThenInclude(l => l.Skill)
            .Include(s => s.Messages)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == id);

    public Task<List<Session>> ListAllAsync() =>
        db.Sessions
            .Include(s => s.Agent)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync();

    public async Task<bool> DeleteAsync(Guid id)
    {
        var session = await db.Sessions.FirstOrDefaultAsync(s => s.Id == id);
        if (session is null) return false;
        db.Sessions.Remove(session);
        await db.SaveChangesAsync();
        return true;
    }
}
