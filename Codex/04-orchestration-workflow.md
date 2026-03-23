# Durable Workflow Orchestration

## Workflow Stages

```text
1. ResolveSessionContext
2. ParseQuery
3. EnrichPreferences
4. ExecuteHybridRetrieval
5. RankCandidates
6. GenerateExplanations
7. ComposeResponse
8. PersistConversationArtifacts
9. TriggerAsyncMemoryCompaction
```

## Orchestration Objective

Use Microsoft Agent Framework Durable Agent Workflow functions as the execution backbone for the full recommendation lifecycle, from session recovery through response persistence.

## Entry Pattern

The HTTP-triggered chat entry point should:

- authenticate the caller
- resolve `userId`, `tenantId`, and `sessionId`
- validate payload schema
- create or resume a durable workflow instance
- return synchronous response when possible, or an async tracking handle for longer-running flows

## Step Design

### 1. ResolveSessionContext

- Load recent session messages
- Load user preference profile
- Load last session summary and prior recommendation summary
- Build compact working context

### 2. ParseQuery

- Translate natural language into structured query intent
- Output `ParsedQuery`
- Route to clarification path if confidence is low

### 3. EnrichPreferences

- Blend current request with user-level remembered preferences
- Current request overrides historical preference
- Explicit request overrides inferred preference

### 4. ExecuteHybridRetrieval

- Run provider-agnostic search using the configured provider
- Apply structured filters first
- Execute semantic or keyword retrieval next
- Merge structured and semantic results
- Fetch top 50 to 100 candidates for ranking

### 5. RankCandidates

- Combine retrieval score with business ranking logic
- Produce top 10 products, reason codes, and confidence values

### 6. GenerateExplanations

- Build grounded explanations for each selected product
- Mention matched preferences and constraints

### 7. ComposeResponse

- Package final results for the chat UI
- Include optional follow-up prompt suggestions

### 8. PersistConversationArtifacts

- Store user message
- Store assistant response
- Store parsed query, enriched criteria, selected products, and explanation metadata

### 9. TriggerAsyncMemoryCompaction

- Summarize long sessions
- Update inferred preferences
- Trim future prompt context windows

## Retry and Recovery Rules

- Reads may be retried with exponential backoff.
- Writes must use idempotent document keys where possible.
- Memory updates must be versioned to avoid overwrite races.
- Search provider failure should fall back to degraded retrieval mode.
- Persistence failure must queue a durable retry instead of silently dropping state.

## Required Workflow Contracts

- `SessionContext`
- `ParsedQuery`
- `EnrichedSearchCriteria`
- `RetrievalCandidateSet`
- `RankedRecommendationSet`
- `RecommendationExplanationSet`
- `ChatResponsePayload`
