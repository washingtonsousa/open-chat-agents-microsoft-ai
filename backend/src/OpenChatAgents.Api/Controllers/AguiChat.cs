using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AGUI.Abstractions;
using AGUI.Server;
using Microsoft.Extensions.AI;
using OpenChatAgents.Application.Services;

namespace OpenChatAgents.Api.Controllers;

public static class AguiChat
{
    public const string EventMediaType = "application/vnd.openchat.event+json";
    public const string UserMessageStoredEvent = "user_message_stored";
    public const string AssistantMessageStoredEvent = "assistant_message_stored";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        TypeInfoResolver = JsonTypeInfoResolver.Combine(AGUIJsonUtilities.DefaultTypeInfoResolver, new DefaultJsonTypeInfoResolver()),
    };

    // Eventos de mensagem persistida viajam dentro de um DataContent (tipo que o conversor sabe
    // serializar no rawEvent) e saem como CUSTOM pelo MapContent.
    public static AGUIStreamOptions StreamOptions { get; } = new AGUIStreamOptions()
        .MapContent(content => content is DataContent { MediaType: EventMediaType } data
            ? [new CustomEvent { Name = data.Name ?? "custom", Value = JsonDocument.Parse(data.Data).RootElement.Clone() }]
            : []);

    public static async IAsyncEnumerable<ChatResponseUpdate> ToUpdates(
        IAsyncEnumerable<ChatStreamEvent> events,
        JsonSerializerOptions messageJson,
        Microsoft.Extensions.Logging.ILogger logger,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var enumerator = events.GetAsyncEnumerator(cancellationToken);
        while (true)
        {
            try
            {
                if (!await enumerator.MoveNextAsync()) yield break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // O conversor transforma a exceção em RUN_ERROR sem detalhes; o log fica aqui.
                logger.LogError(ex, "Falha durante o stream AG-UI.");
                throw;
            }

            switch (enumerator.Current)
            {
                case UserMessageStored e:
                    yield return Custom(UserMessageStoredEvent, e.Message, messageJson);
                    break;
                case ModelUpdate e:
                    yield return e.Update;
                    break;
                case AssistantMessageStored e:
                    yield return Custom(AssistantMessageStoredEvent, e.Message, messageJson);
                    break;
            }
        }
    }

    public static async Task WriteAsync(Stream body, BaseEvent evt, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(evt, evt.GetType(), Json);
        await body.WriteAsync(Encoding.UTF8.GetBytes($"data: {json}\n\n"), cancellationToken);
        await body.FlushAsync(cancellationToken);
    }

    private static ChatResponseUpdate Custom(string name, object payload, JsonSerializerOptions messageJson) =>
        new(ChatRole.Assistant,
        [
            new DataContent(JsonSerializer.SerializeToUtf8Bytes(payload, messageJson), EventMediaType) { Name = name },
        ]);
}
