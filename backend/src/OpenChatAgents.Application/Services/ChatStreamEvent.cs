using Microsoft.Extensions.AI;
using OpenChatAgents.Application.Dtos;

namespace OpenChatAgents.Application.Services;

public abstract record ChatStreamEvent;

public sealed record UserMessageStored(MessageResponse Message) : ChatStreamEvent;

public sealed record ModelUpdate(ChatResponseUpdate Update) : ChatStreamEvent;

public sealed record AssistantMessageStored(MessageResponse Message) : ChatStreamEvent;
