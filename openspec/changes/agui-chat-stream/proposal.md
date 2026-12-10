# Proposal

## Why

The chat stream carries only text: `ChatAgentFactory.StreamAsync` yields `string`, so tool calls (MCP, built-in tools, sub-agents) are dropped and the user sees nothing until the answer arrives. The wire format (three hand-written SSE events) cannot carry anything richer, which blocks live tool activity today and generative UI later. AG-UI is a standard event protocol for exactly this; adopting it avoids inventing and maintaining our own.

## What Changes

- The agent stream carries full model updates (text and tool calls) instead of plain strings, so tool activity reaches the API layer.
- A new endpoint `POST /api/v1/chat/agui` streams the chat as AG-UI events (run lifecycle, text messages, tool calls with streamed arguments, tool results). It reuses the existing chat pipeline unchanged: moderation, RAG injection, image upload, message persistence, session ownership, Langfuse tagging.
- The two non-agent steps of the pipeline reach the client as AG-UI `CUSTOM` events: the persisted user message (with its id and image URL) and the persisted assistant message at the end.
- Spike first: confirm that the AG-UI .NET SDK's event converter accepts our stream. If it does not, the same events are written by a small in-house serializer; the wire format is identical either way.
- The existing endpoint `POST /api/v1/chat/stream` keeps its current three-event format, because remote consumer applications use it. **No breaking change.**
- The frontend chat moves to the new endpoint and shows live tool activity: a card per tool call that goes from "running" to "done", with the tool name and an expandable result.
- Tool activity is live only in this change: reopening a conversation shows the persisted text, as today.

## Capabilities

### New Capabilities
- `agui-chat-stream`: the AG-UI event stream for chat turns, including event ordering, error handling, custom events for persisted messages, and authorization.
- `chat-tool-activity`: user-visible live status of tool calls during a chat turn.

### Modified Capabilities
<!-- None: openspec/specs/ has no existing chat capability; the legacy endpoint's behavior is unchanged. -->

## Impact

- **Domain**: `IChatAgentFactory.StreamAsync` return type changes from strings to model updates.
- **Application**: `ChatService` emits typed stream events instead of `SseEvent` records; a thin mapper keeps the legacy format for `/chat/stream`.
- **Infrastructure**: `ChatAgentFactory` stops filtering updates down to text.
- **Api**: new `/chat/agui` action; AG-UI SDK packages (or in-house serializer) referenced from Api only, never from Domain or Application.
- **Frontend**: new AG-UI stream client replacing the hand-written parser for chat; tool activity card component; `ChatWindow` state changes from a single string to ordered parts.
- **Dependencies**: AG-UI .NET SDK packages (prerelease status to confirm) and, optionally, `@ag-ui/client` on the frontend.
- **Out of scope**: generative UI components and registry, persisting tool activity or UI parts in history, tool approval flow, the `/` skill palette, web search tools (separate changes).
