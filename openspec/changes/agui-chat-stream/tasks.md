# Tasks

## 1. Spike: SDK versus in-house serializer

- [x] 1.1 In a scratch branch or throwaway project, reference the AG-UI .NET SDK and verify an `AgentResponseUpdate` stream converts to `ChatResponseUpdate` and through `AsAGUIEventStreamAsync` to AG-UI events (record the package names, versions, and prerelease status)
- [x] 1.2 Verify with a real agent that an MCP tool, a built-in tool (datetime), and a sub-agent each produce `TOOL_CALL_START/ARGS/END/RESULT` events, saving the captured event stream as evidence
- [x] 1.3 Verify whether `CUSTOM` events can be interleaved with the converted stream; record the answer
- [x] 1.4 Check `@ag-ui/client` in a throwaway page: confirm whether an HTTP agent class can read the stream from a plain endpoint with an Authorization header, without CopilotKit UI
- [x] 1.5 Write the decision (SDK or in-house serializer, `@ag-ui/client` or own reader) at the end of design.md under Decisions and remove the spike code

## 2. Domain and Application stream

- [x] 2.1 Change `IChatAgentFactory.StreamAsync` to return `ChatResponseUpdate` and update `ChatAgentFactory` to yield every update, and verify `dotnet build` passes and a text-only chat still works through the legacy endpoint
- [x] 2.2 Replace `SseEvent` in `ChatService` with the typed event union (user message stored, model update, assistant message stored), assembling the assistant text from text parts, and verify the persisted messages are identical to before
- [x] 2.3 Add the legacy mapper in Api and verify `/chat/stream` output is unchanged (same events and payloads) by comparing a captured response before and after

## 3. AG-UI endpoint

- [x] 3.0 Fix pre-existing bug found while verifying: `SessionRepository.GetByIdAsync` only loaded the agent's knowledge bases, so MCP servers, built-in tools, skills, and sub-agents never reached the chat; load them (with split query) and verify an agent's tools are offered to the model
- [x] 3.1 Add `POST /api/v1/chat/agui` with auth and session lookup, mapping the event union to AG-UI events using the decision from 1.5, and verify a text-only turn streams run-started, text events, and run-finished with `curl`
- [x] 3.2 Emit the user-message and assistant-message `CUSTOM` events with the existing message shape and verify ids and image URL match the history endpoint
- [x] 3.3 Verify tool-call events for an MCP tool, a built-in tool, a sub-agent, and a failing tool, with `curl` captures matching the spec scenarios
- [x] 3.4 Add run-error and cancellation handling and verify a forced model failure ends with a run-error event and a client abort stops the turn without writing events
- [x] 3.5 Verify moderation block, image upload, session not found, and unauthorized scenarios on the new endpoint
- [x] 3.6 Document the endpoint, event list, and custom events in `spec.md` and `CLAUDE.md`, and verify the documented `curl` example works as written

## 4. Frontend stream and tool activity

- [x] 4.1 Add the AG-UI stream reader to `services/api.ts` and types for the events, and verify `npm run build` passes
- [x] 4.2 Change `ChatWindow` to hold the streaming turn as ordered parts and handle text, tool start, tool result, custom message events, and run end, and verify a text-only chat behaves as before in the browser
- [x] 4.3 Build the tool activity card (running, done, error, collapsed by default, expandable arguments and result, truncation), and verify each state in the browser with the datetime tool and a failing tool
- [x] 4.4 Verify a sub-agent consultation and an MCP tool show cards in order with the assistant text, and that reopening the session shows text only
- [x] 4.5 Verify no card stays in the running state after a run error or a disconnect

## 5. Integration

- [x] 5.1 Run the full stack with Docker Compose and verify a remote consumer application still streams correctly through `/chat/stream` while the web UI uses `/chat/agui`
