# Data and Persistence Architecture

## Persistence Goals

- Persist session-level chat history
- Persist user-level long-term memory
- Support context recovery across sessions
- Support workflow replay and auditing
- Keep storage design scalable and cost-aware

## Cosmos DB Role

Cosmos DB is the system of record for:

- chat sessions
- conversation messages
- user preference memory
- session summaries
- workflow execution metadata
- recommendation audit artifacts

## Recommended Container Model

## 1. `users`

Purpose: store durable user-level profile and preference memory.

Suggested fields:

- `userId`
- `tenantId`
- explicit preferences
- inferred preferences
- preference confidence
- last updated timestamp

Partition key:

- `/tenantId`

## 2. `sessions`

Purpose: store session metadata and recovery pointers.

Suggested fields:

- `sessionId`
- `userId`
- `tenantId`
- `status`
- created and updated timestamps
- current summary pointer
- workflow instance ID

Partition key:

- `/userId`

## 3. `sessionMessages`

Purpose: store ordered message events for each session.

Suggested fields:

- `messageId`
- `sessionId`
- `userId`
- `tenantId`
- `role`
- message text
- structured metadata
- timestamp

Partition key:

- `/sessionId`

## 4. `sessionSummaries`

Purpose: store compact summaries for long sessions.

Suggested fields:

- `summaryId`
- `sessionId`
- `userId`
- summary text
- summary version
- covered message range
- extracted preference signals
- timestamp

Partition key:

- `/sessionId`

## 5. `workflowExecutions`

Purpose: store workflow instance state and traceable business artifacts.

Suggested fields:

- `workflowInstanceId`
- `sessionId`
- `userId`
- workflow version
- current stage
- stage outputs
- status
- error metadata
- timestamps

Partition key:

- `/workflowInstanceId`

## 6. `recommendationAudit`

Purpose: store retrieval and ranking evidence for support and explainability.

Suggested fields:

- `recommendationId`
- `workflowInstanceId`
- provider used
- parsed query snapshot
- enriched criteria snapshot
- returned candidate IDs
- top 10 product IDs
- ranking reasons
- timestamp

Partition key:

- `/userId`

## Memory Model

Use a two-layer memory model.

### Session Memory

- recent messages
- session summary
- active topic
- pending clarifications
- last recommended products

### User Memory

- preferred brands
- disliked brands
- price sensitivity
- preferred categories
- shipping or availability preferences

## Context Recovery Strategy

On each new request:

1. Load active session metadata.
2. Fetch last N message turns from `sessionMessages`.
3. Fetch latest `sessionSummaries` record if available.
4. Fetch `users` preference profile.
5. Build a compact context package for the workflow.

Do not replay full chat history by default. Use a context builder that prioritizes the latest explicit user request, last session summary, active preference profile, and unresolved conversation state.

## Persistence Write Strategy

### On Every User Message

- append raw user message
- update session last activity
- create workflow execution record

### On Final Response

- append assistant response
- persist selected products and reasoning references
- update session status and pointers

### On Background Compaction

- create summary snapshot
- update user preference memory when confidence is sufficient
- optionally archive stale raw messages

## Concurrency and Consistency

- Use optimistic concurrency on profile and session summary updates.
- Use append-only message writes for chat turns.
- Keep ranking and audit artifacts immutable after write.
