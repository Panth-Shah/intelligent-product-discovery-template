# Solution Overview

## Problem Statement

Build a chat application that can answer product discovery questions against a product inventory while preserving user context across sessions. The application must use an agentic workflow implemented with Microsoft Agent Framework Durable Agent Workflow functions and must persist both workflow-relevant chat state and user-level session history in Cosmos DB.

## Primary Goals

- Support natural language product discovery and comparison
- Preserve user-level chat history for context recovery across sessions
- Use durable orchestration to coordinate multiple specialized agents
- Keep product retrieval portable across search providers
- Return ranked top 10 products with explanations grounded in inventory data
- Keep the system observable, secure, and resilient under concurrent load

## Scope

### In Scope

- Multi-turn chat orchestration
- Durable workflow using Microsoft Agent Framework Durable Agent Workflow functions
- User-level and session-level persistence in Cosmos DB
- Product retrieval abstraction with two providers:
  - Azure AI Search
  - Cosmos DB search implementation
- Ranking and explanation generation
- MCP server design for agent tool access
- Operational and security architecture

### Out of Scope

- UI visual design and frontend implementation detail
- Inventory authoring back office workflows
- Payments, checkout, and order processing
- Real-time pricing synchronization with external ERPs
- Fine-tuned model training

## Reference Architecture

```text
Client Chat UI
  |
  v
API Gateway / Chat Entry API
  |
  v
Session Resolver
  |
  +--> Cosmos DB: session history, user memory, conversation summaries
  |
  v
Durable Agent Workflow Orchestrator
  |
  +--> Query Parsing Agent
  +--> Preference Enrichment Agent
  +--> Retrieval Agent
  +--> Ranking Agent
  +--> Explanation Agent
  +--> Response Composer Agent
  |
  +--> MCP Servers
        - Session Memory MCP
        - Product Catalog MCP
        - Search MCP
        - Ranking Policy MCP
        - Optional Policy / Safety MCP
  |
  v
Top 10 Products + Explanations
  |
  v
Cosmos DB persistence for conversation and orchestration artifacts
```

## Core Architectural Decisions

### 1. Durable orchestration is the control plane

Microsoft Agent Framework Durable Agent Workflow functions should own step sequencing, checkpointing, retry policy, failure isolation, resume behavior, and tool invocation boundaries.

### 2. Cosmos DB is the persistence backbone

Cosmos DB should persist user profile preferences, user conversation history, session-specific messages, session summaries, workflow execution metadata, and recommendation audit metadata.

### 3. Retrieval must be provider-agnostic

The workflow must not depend directly on Azure AI Search or Cosmos DB specific query semantics. A retrieval abstraction layer should expose the same contract for structured filters, keyword search, semantic search, vector search where available, hybrid search, facets, and ranking signals.

### 4. Agents should be specialized

Each agent should have a narrow role with explicit inputs and outputs. This makes the workflow easier to test, replay, observe, and govern.

### 5. Explanations must be grounded

The final answer should cite the inventory attributes and preference matches used in ranking. The system should avoid unsupported product claims.

## End-to-End Request Flow

1. User submits a message in the chat interface.
2. The API resolves `userId`, `sessionId`, tenant context, and request metadata.
3. Session Resolver loads recent session history and user memory from Cosmos DB.
4. Durable orchestration starts or resumes a workflow instance.
5. Query Parsing Agent converts natural language into structured search intent.
6. Preference Enrichment Agent merges explicit query signals with remembered user preferences.
7. Retrieval Agent executes provider-agnostic hybrid search against the configured provider.
8. Ranking Agent scores and orders candidates.
9. Explanation Agent creates concise reason codes and evidence-backed summaries.
10. Response Composer Agent returns the top 10 products with explanations and optional follow-up prompts.
11. Session updates, summaries, and workflow telemetry are written to Cosmos DB.
