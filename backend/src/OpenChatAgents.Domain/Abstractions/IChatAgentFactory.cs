using Microsoft.Extensions.AI;
using OpenChatAgents.Domain.Models;

namespace OpenChatAgents.Domain.Abstractions;

public interface IChatAgentFactory
{
    IAsyncEnumerable<ChatResponseUpdate> StreamAsync(Agent agent, IEnumerable<ChatMessage> messages, Guid userId);
}
