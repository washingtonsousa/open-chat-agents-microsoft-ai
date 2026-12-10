# Spec Delta

## Purpose

Streams a chat turn to clients as AG-UI events so that text, tool calls, and persisted messages arrive as typed, ordered events instead of plain text chunks.

## ADDED Requirements

### Requirement: AG-UI streaming endpoint
The system SHALL expose an authenticated endpoint that runs one chat turn and streams the result as AG-UI events over server-sent events.

#### Scenario: Successful turn
- **WHEN** an authenticated user posts a message to the AG-UI endpoint for an existing session
- **THEN** the response is an event stream that starts with a run-started event, includes the assistant text as text-message events, and ends with a run-finished event

#### Scenario: Unauthenticated request
- **WHEN** a request without a valid token reaches the endpoint
- **THEN** the system rejects it as unauthorized and streams nothing

#### Scenario: Unknown session
- **WHEN** the request references a session that does not exist
- **THEN** the system responds with a not-found error before streaming

### Requirement: Existing pipeline is preserved
The AG-UI endpoint SHALL apply the same moderation, retrieval, image handling, persistence, and trace tagging as the legacy chat endpoint.

#### Scenario: Moderated message
- **WHEN** the user message is blocked by moderation
- **THEN** the stream carries the violation response as assistant text, the model is not called, and the run finishes normally

#### Scenario: Message with image
- **WHEN** the request includes an image
- **THEN** the image is stored and linked to the persisted user message exactly as on the legacy endpoint

#### Scenario: Persisted history
- **WHEN** a turn completes
- **THEN** the user message and the assembled assistant text are stored and returned by the history endpoint

### Requirement: Persisted messages are announced
The stream SHALL announce the persisted user message after it is stored and the persisted assistant message after the turn completes, using custom events that carry the message id, role, content, and image URL.

#### Scenario: User message announced
- **WHEN** the user message has been stored
- **THEN** a custom event carrying that message is emitted before any assistant text

#### Scenario: Assistant message announced
- **WHEN** the assistant answer has been stored
- **THEN** a custom event carrying the stored message is emitted before the run-finished event

### Requirement: Tool calls are streamed
The stream SHALL emit, for each tool call made during the turn, events for its start with the tool name, its arguments as they stream, its end, and its result.

#### Scenario: MCP or built-in tool call
- **WHEN** the agent calls a tool during the turn
- **THEN** the stream contains a tool-call start naming the tool, argument events, a tool-call end, and a tool-call result, in that order, before the text that depends on the result

#### Scenario: Sub-agent consulted as a tool
- **WHEN** the agent consults a sub-agent
- **THEN** the consultation appears as a tool call named after the sub-agent

#### Scenario: Tool fails
- **WHEN** a tool call fails
- **THEN** the stream carries the failure in the tool-call result and the turn continues

### Requirement: Failures end the run explicitly
When the turn fails, the stream SHALL emit a run-error event and end; a client disconnect SHALL cancel the turn without error output.

#### Scenario: Model failure
- **WHEN** the model call fails mid-turn
- **THEN** the stream emits a run-error event with a message and ends, and no run-finished event follows

#### Scenario: Client disconnects
- **WHEN** the client closes the connection during the turn
- **THEN** the server stops the turn and writes no further events

### Requirement: Session identity maps to the thread
The endpoint SHALL treat the session id as the AG-UI thread id and SHALL authorize access to the session on the server, never trusting the thread id as a credential.

#### Scenario: Thread equals session
- **WHEN** a run starts for a session
- **THEN** the run-started event carries that session id as its thread id

#### Scenario: History comes from the server
- **WHEN** the client sends message history in the request
- **THEN** the server uses its stored history for the session and ignores the client copy

### Requirement: Legacy endpoint unchanged
The system SHALL keep the existing chat streaming endpoint and its event format working for remote consumer applications.

#### Scenario: Consumer application uses the legacy endpoint
- **WHEN** a consumer application streams a chat through the legacy endpoint
- **THEN** it receives the same user-message, chunk, and done events as before
