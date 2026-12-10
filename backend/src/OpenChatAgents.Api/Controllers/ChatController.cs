using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AGUI.Abstractions;
using AGUI.Server;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using OpenChatAgents.Application.Dtos;
using OpenChatAgents.Application.Services;
using OpenChatAgents.Application.Exceptions;

namespace OpenChatAgents.Api.Controllers;

[ApiController]
[Route("api/v1/chat")]
public class ChatController(ChatService service, SkillService skillService, JsonSerializerOptions jsonOptions, ILogger<ChatController> logger) : ControllerBase
{
    [HttpPost("stream")]
    public async Task Stream([FromBody] ChatRequest payload, CancellationToken cancellationToken)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        var userId = GetUserId();
        var turnSkills = await skillService.ResolveForTurnAsync(payload.SkillIds);

        try
        {
            await foreach (var evt in service.StreamMessageAsync(payload.SessionId, payload.Message, userId, payload.ImageBase64, payload.ImageContentType, turnSkills).WithCancellation(cancellationToken))
            {
                var legacy = LegacyChatEventMapper.Map(evt);
                if (legacy is { } frame)
                    await WriteSseAsync(frame.Event, frame.Data, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // cliente desconectou do stream — encerra silenciosamente, igual ao CancelledError do Python
        }
    }

    [HttpPost("agui")]
    public async Task Agui(CancellationToken cancellationToken)
    {
        RunAgentInput? input;
        try
        {
            input = await JsonSerializer.DeserializeAsync<RunAgentInput>(Request.Body, AguiChat.Json, cancellationToken);
        }
        catch (JsonException)
        {
            throw ApiException.BadRequest("Corpo da requisição AG-UI inválido.");
        }

        if (input is null || !Guid.TryParse(input.ThreadId, out var sessionId))
            throw ApiException.BadRequest("threadId deve ser o id de uma sessão.");

        var context = input.ToChatRequestContext(AguiChat.Json, AguiChat.StreamOptions);
        var lastUser = context.Messages.LastOrDefault(m => m.Role == ChatRole.User);
        var text = lastUser?.Text;
        if (string.IsNullOrWhiteSpace(text))
            throw ApiException.BadRequest("A última mensagem do usuário não pode ser vazia.");

        var image = lastUser!.Contents.OfType<DataContent>().FirstOrDefault(c => c.MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase));

        // Falha de sessão inexistente precisa virar 404 antes de o stream começar.
        await service.EnsureSessionAsync(sessionId);

        var turnSkills = await skillService.ResolveForTurnAsync(ReadSkillIds(input));

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        var events = service.StreamMessageAsync(
            sessionId, text, GetUserId(),
            image is null ? null : Convert.ToBase64String(image.Data.Span),
            image?.MediaType, turnSkills);

        try
        {
            await foreach (var evt in AguiChat.ToUpdates(events, jsonOptions, logger, cancellationToken)
                               .AsAGUIEventStreamAsync(context, cancellationToken))
            {
                await AguiChat.WriteAsync(Response.Body, evt, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // cliente desconectou — encerra sem escrever mais nada
        }
    }

    /// <summary>Lê forwardedProps.skillIds (lista de GUID); valor malformado vira 400 antes do stream.</summary>
    private static List<Guid> ReadSkillIds(RunAgentInput input)
    {
        if (input.ForwardedProperties is not JsonElement props || props.ValueKind != JsonValueKind.Object
            || !props.TryGetProperty("skillIds", out var raw) || raw.ValueKind == JsonValueKind.Null)
            return [];
        if (raw.ValueKind != JsonValueKind.Array)
            throw ApiException.BadRequest("skillIds deve ser uma lista de ids.");
        var ids = new List<Guid>();
        foreach (var item in raw.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || !Guid.TryParse(item.GetString(), out var id))
                throw ApiException.BadRequest("skillIds deve conter apenas ids válidos.");
            ids.Add(id);
        }
        return ids;
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    [HttpGet("{sessionId:guid}/history")]
    public async Task<ActionResult<ChatHistoryResponse>> GetHistory(Guid sessionId)
    {
        var messages = await service.GetHistoryAsync(sessionId);
        return Ok(new ChatHistoryResponse
        {
            SessionId = sessionId,
            Messages = [.. messages.Select(MessageResponse.FromEntity)],
        });
    }

    [HttpGet("{sessionId:guid}/messages/{messageId:guid}/image")]
    public async Task GetImage(Guid sessionId, Guid messageId)
    {
        var message = await service.GetImageMessageAsync(sessionId, messageId);
        await using var stream = await service.GetImageStreamAsync(message.ImageObjectKey!);
        Response.ContentType = message.ImageContentType ?? "application/octet-stream";
        await stream.CopyToAsync(Response.Body);
    }

    private async Task WriteSseAsync(string eventName, object data, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(data, jsonOptions);
        var payload = Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {json}\n\n");
        await Response.Body.WriteAsync(payload, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
