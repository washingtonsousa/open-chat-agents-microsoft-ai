# Spec Delta

## Purpose

Shows users, while a chat turn is running, which tools the agent is calling and what they returned, so the wait is no longer silent.

## ADDED Requirements

### Requirement: Live tool activity cards
The chat SHALL show one card per tool call during a turn, in order with the assistant text, with a running state while the call is in progress and a done state when its result arrives.

#### Scenario: Tool running
- **WHEN** a tool-call start event arrives
- **THEN** the chat shows a card with the tool name in a running state

#### Scenario: Tool done
- **WHEN** the tool-call result event arrives for that call
- **THEN** the card changes to a done state

#### Scenario: Several calls
- **WHEN** the agent makes multiple tool calls in one turn
- **THEN** each has its own card, ordered as the calls happened

### Requirement: Inspect a tool result
Each tool card SHALL let the user expand it to see the call arguments and the result, collapsed by default.

#### Scenario: Expand card
- **WHEN** the user expands a finished card
- **THEN** the arguments and the result are shown as readable text

#### Scenario: Large result
- **WHEN** a result is very large
- **THEN** the card shows a truncated version with an indication that it is truncated

### Requirement: Failed tools are visible
A tool card SHALL show an error state when the call failed.

#### Scenario: Failed call
- **WHEN** a tool-call result reports a failure
- **THEN** the card shows an error state and the error text on expansion

### Requirement: Turn state is consistent
Tool cards SHALL not remain in a running state after the turn ends.

#### Scenario: Run finishes
- **WHEN** the run ends, normally or with an error, while a card is still running
- **THEN** the card leaves the running state

### Requirement: History shows text only
Reopening a conversation SHALL show persisted messages without tool cards.

#### Scenario: Reload
- **WHEN** the user reopens a session that had tool calls
- **THEN** the persisted user and assistant messages are shown and no tool cards appear
