using OpenChatAgents.Application.Services;

namespace OpenChatAgents.Api.Controllers;

public static class LegacyChatEventMapper
{
    public static (string Event, object Data)? Map(ChatStreamEvent evt) => evt switch
    {
        UserMessageStored e => ("user_message", e.Message),
        ModelUpdate e when !string.IsNullOrEmpty(e.Update.Text) => ("chunk", new { content = e.Update.Text }),
        AssistantMessageStored e => ("done", e.Message),
        _ => null,
    };
}
