# Design

## Context

`ChatController.Stream` writes a hand-rolled SSE with three events (`user_message`, `chunk`, `done`) from `ChatService.StreamMessageAsync`, which yields `SseEvent(string, object)`. The pipeline there does moderation, RAG injection, image upload to MinIO, message persistence, and Langfuse tagging. `IChatAgentFactory.StreamAsync` (Domain) returns `IAsyncEnumerable<string>`, and `ChatAgentFactory` keeps only `update.Text`, discarding tool-call content. Remote consumer applications call `/chat/stream` with client-credentials tokens. Layering is strict: Domain and Application must not reference web or SDK packages (Domain already has `Microsoft.Extensions.AI.Abstractions`). See proposal.md for motivation and the specs for requirements.

Facts verified from the AG-UI and Microsoft docs: the .NET SDK exposes `AsAGUIEventStreamAsync` over an `IChatClient` response stream (emits run lifecycle and closes text blocks); tool calls are `TOOL_CALL_START/ARGS/END/RESULT`; `CUSTOM` events carry arbitrary named payloads; `threadId` is not an authorization credential; package names and the `AddAGUIServer`/`MapAGUIServer` rename are recent and prerelease status is unclear. Not verified: that the SDK converter accepts our agent's update type, and the browser class in `@ag-ui/client`.

## Goals / Non-Goals

**Goals:**
- Keep the whole chat pipeline in `ChatService`; AG-UI is only an output format at the API edge.
- Keep the AG-UI SDK out of Domain and Application.
- Do not break `/chat/stream` consumers.
- Make the SDK-versus-in-house choice reversible without touching the frontend.

**Non-Goals:**
- Hosting the agent through `MapAGUIServer` (the endpoint-hosting path); moderation, RAG, persistence, and image upload would have to move into agent middleware.
- Generative UI components, registry, or persisting tool activity in history (later change).
- Client-side tools or tool approval.

## Decisions

**1. Domain stream carries model updates.** `IChatAgentFactory.StreamAsync` returns `IAsyncEnumerable<ChatResponseUpdate>` (Microsoft.Extensions.AI, already referenced by Domain). `ChatAgentFactory` yields every update from `RunStreamingAsync` (mapping the agent update with `AsChatResponseUpdate()` if the spike confirms it) and no longer filters to text. Alternative: a custom Domain event type. Rejected: `ChatResponseUpdate` already models text, function calls, and results, and the SDK converter consumes it.

**2. `ChatService` yields a typed event, not `SseEvent`.** A small union (`UserMessageStored`, `ModelUpdate(ChatResponseUpdate)`, `AssistantMessageStored`) replaces `SseEvent`. Application stays free of SSE and AG-UI. The assembled assistant text is built from the text parts of the updates, as today. Alternative: keep `SseEvent` and add a new event name per kind. Rejected: it leaks wire format into Application and cannot carry tool calls.

**3. Two mappers at the Api edge.** A legacy mapper turns the union into the old `user_message`/`chunk`/`done` events (output identical to today). An AG-UI mapper turns it into AG-UI events. This is what keeps `/chat/stream` byte-compatible.

**4. New route instead of content negotiation.** `POST /api/v1/chat/agui` beside the unchanged `/chat/stream`. Alternative: an `Accept` header or query flag on one route. Rejected as more error-prone for remote consumers and harder to document.

**5. SDK converter for model updates, `CUSTOM` events for the rest.** Model updates go through `AsAGUIEventStreamAsync`. The two stored-message announcements are `CUSTOM` events named `user_message_stored` and `assistant_message_stored`, carrying the existing `MessageResponse` shape, so the frontend learns persisted ids and image URLs. Because the converter owns run lifecycle events, the custom events are interleaved by merging into its stream; if the converter cannot interleave, the in-house serializer (decision 6) is used. Alternative: `MESSAGES_SNAPSHOT`. Rejected for now: it replaces whole-message state and complicates incremental rendering.

**6. Spike decides SDK versus in-house serializer.** A time-boxed spike checks: (a) the agent update converts to `ChatResponseUpdate` and the SDK produces correct tool-call events for an MCP tool, a built-in tool, and a sub-agent; (b) custom events can be interleaved; (c) package stability. If any fails, a small in-house serializer in Api emits the same event set (about eight event types). The wire format is the AG-UI protocol in both cases, so the frontend and specs are unaffected.

**6a. Spike outcome (decision): use the SDK converter.** Verified with a throwaway project against `AGUI.Server` 1.0.1 (stable, not prerelease; `AGUI.Abstractions` 1.0.1) and a real Ollama agent (`qwen3-vl:8b`):
- `IAsyncEnumerable<ChatResponseUpdate>.AsAGUIEventStreamAsync(ctx)` works. `AgentResponseUpdate` converts with `AsChatResponseUpdate()`. The hosting package `Microsoft.Agents.AI.Hosting.AGUI.AspNetCore` stays preview and is not needed.
- A built-in-style `AIFunction` and a sub-agent exposed with `AsAIFunction` both produce `TOOL_CALL_START/ARGS/END/RESULT` (with `parentMessageId`). External MCP tools are `AIFunction`s run by the same function-invoking path, so they are expected to behave identically; this is confirmed end to end in task 3.3.
- Custom events interleave: carry them in a `DataContent` (media type `application/vnd.openchat.event+json`, `Name` = event name) inside a `ChatResponseUpdate` and map them with `AGUIStreamOptions.MapContent` to `CustomEvent`. A custom `AIContent` subclass does not work: the converter serializes each update into `rawEvent` and fails on unknown content types (surfaces as `RUN_ERROR`).
- `AgentResponseUpdate` has no `MessageId`, so the converter opens a new text message per token (30 messages in one answer). The conversion layer assigns one `MessageId` per assistant segment (a new id after tool results); this gave 2 messages.
- Reasoning models emit `TextReasoningContent`, which the converter turns into `REASONING_*` events (hundreds of deltas). Behavior today drops reasoning, so v1 filters `TextReasoningContent` out before the converter; exposing it is a later, separate decision.
- The converter closes a text message lazily, so `assistant_message_stored` can arrive before `TEXT_MESSAGE_END`. The frontend does not rely on their relative order.

**6b. Client: `@ag-ui/client` 1.0.5.** Stable; `HttpAgent` takes `url` and `headers` (so the JWT works) and subscriber callbacks; it depends on rxjs, zod (peer), and its own core packages, with no CopilotKit UI. The endpoint accepts `RunAgentInput`: the last user message is the text, `threadId` is the session id, and an image arrives as an `AGUIImageInputContent` in that message. Runtime behavior in the browser is confirmed in task 4.1.

**7. Authorization stays in `ChatService`/session lookup.** The session id is the thread id. The server loads history for the session itself and ignores client-sent messages. `threadId` is never treated as proof of access; existing session resolution plus the authenticated principal apply, consistent with sessions being public to authenticated principals today.

**8. Errors and cancellation.** An exception inside the stream becomes `RUN_ERROR` followed by end of stream (no `RUN_FINISHED`). `OperationCanceledException` ends silently as today. Messages persisted before the error stay persisted.

**9. Frontend: ordered parts instead of one string.** `ChatWindow` holds the streaming turn as an ordered list of parts (text segments and tool cards). Events fold into that list: text content appends to the last text part; tool start adds a card; tool result updates it; run end clears any running state. The stream is read with `@ag-ui/client` if the spike confirms a usable HTTP agent class, otherwise a small reader for the SSE (the existing parser pattern) that understands the AG-UI event types. Tool arguments are shown as accumulated JSON fragments, parsed only on expand.

**10. Tool cards are MUI `Paper` components in the existing chat style.** Collapsed by default, truncated results beyond a size limit, no new design system.

## Risks / Trade-offs

- [SDK converter does not fit our update type or cannot interleave custom events] -> Spike first; in-house serializer fallback keeps the same wire format.
- [AG-UI .NET packages are new and may be prerelease, with recent renames] -> Isolate usage to one Api class so replacing or removing the SDK is local.
- [Tool results can be large or sensitive] -> Truncate in the UI; results already reach the model, but now they also reach the browser, so a tool's output is visible to the user running the chat. Documented, since filesystem and MCP results may contain content the user could not otherwise read directly from the browser.
- [Two endpoints to keep correct] -> Both are thin mappers over one `ChatService` stream, covered by the same pipeline.
- [Tool activity lost on reload] -> Accepted for this change; persistence of parts belongs with the generative UI change.
- [Streaming tool arguments are partial JSON] -> Never parsed during streaming; shown raw and parsed on expand.

## Migration Plan

No database migration. Deploy backend and frontend together (frontend switches to the new route). `/chat/stream` is untouched, so remote consumers need no change. Rollback: point the frontend back at `/chat/stream`; the new endpoint can stay unused.

## Open Questions

- Whether to expose an optional setting to hide tool results from the browser for sensitive built-in tools. Can be decided after the first release without changing the specs or tasks.
