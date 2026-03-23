# Requirements

## Functional Requirements

### Chat and Session Management

- The system must support multi-turn chat conversations per user.
- The system must persist chat history at the user level so future sessions can recover context.
- The system must support multiple sessions per user.
- The system must preserve a distinct session timeline while also maintaining user-level long-term memory.
- The system must load relevant prior session context before executing recommendation steps.
- The system must allow a session to be resumed after client disconnect or workflow interruption.

### Product Discovery

- The system must accept natural language queries.
- The system must extract structured criteria from the query.
- The system must merge extracted criteria with user preferences.
- The system must search product inventory using hybrid retrieval:
  - structured filtering
  - keyword retrieval
  - semantic retrieval
- The system must support two retrieval providers with a common interface:
  - Azure AI Search
  - Cosmos DB search implementation
- The system must rank and return the top 10 products.
- The system must explain why each returned product was selected.

### Agentic Orchestration

- The system must orchestrate the workflow through Microsoft Agent Framework Durable Agent Workflow functions.
- The system must break the workflow into specialized agents with explicit responsibilities.
- The system must persist durable state between agent steps.
- The system must support retryable failures at the agent or tool boundary.
- The system must support traceability from user query to final recommendation output.

### MCP Tooling

- Each agent must use MCP servers for controlled access to external capabilities.
- MCP tools must expose typed contracts and structured outputs.
- MCP servers must enforce authorization and data scoping based on user and tenant context.

## Non-Functional Requirements

### Performance

- P50 end-to-end response target: under 4 seconds for warm-path queries
- P95 end-to-end response target: under 8 seconds under expected load
- Session recovery read target: under 500 ms for recent context fetch
- Hybrid retrieval target: under 1.5 seconds for top candidate fetch

### Reliability

- Workflow steps must be idempotent where feasible.
- Transient failures in search or ranking dependencies must be retried automatically.
- Partial progress must survive host restarts because orchestration is durable.
- Final recommendations must degrade gracefully if semantic search is temporarily unavailable.

### Scalability

- The architecture must support horizontal scale for chat API, orchestration workers, and MCP servers.
- The persistence model must support high-cardinality user and session partitions.
- The search abstraction must allow provider replacement without changing orchestration logic.

### Security

- All service-to-service calls must use managed identities or equivalent workload identities.
- User chat history must be tenant and user scoped.
- Sensitive data must be encrypted in transit and at rest.
- Role-based access control must limit agents and MCP tools to least privilege.

### Explainability and Auditability

- Every product recommendation must be traceable to source attributes and ranking factors.
- The system must persist reason codes or explanation evidence for support and audit scenarios.
- The system must log which provider and retrieval strategy were used for each response.

## Data Requirements

- Product records must include structured attributes, searchable text, and optional vector embeddings.
- User profiles must support explicit preferences and inferred preferences.
- Session records must support ordered messages and summary snapshots.
- Workflow records must support execution status, timestamps, correlation IDs, and step outcomes.

## Operational Requirements

- The system must expose traces, metrics, and logs for each workflow stage.
- The system must support blue-green or staged rollout of prompts and ranking policies.
- Search provider selection must be configurable per environment.
- Summarization and memory compaction policies must be configurable.

## Acceptance Criteria

- A user can start a session, ask multiple questions, disconnect, return later, and receive context-aware responses.
- The same orchestration can run against either Azure AI Search or Cosmos DB search provider.
- The top 10 results include clear explanations based on preferences and inventory data.
- Workflow execution can be inspected step by step with correlation across agents and MCP tools.
