# Delivery Roadmap

## Phase 1. Foundation

Deliverables:

- chat request contract
- durable workflow skeleton
- Cosmos DB container setup
- Session Memory MCP
- User Profile MCP
- basic Query Parser Agent

Exit criteria:

- a user message can start a workflow
- session and message data persist in Cosmos DB
- parsed query contract is produced reliably

## Phase 2. Retrieval Abstraction

Deliverables:

- canonical retrieval contract
- Search MCP
- Azure AI Search provider
- Cosmos DB provider
- Product Catalog MCP

Exit criteria:

- the same workflow can search through either provider by configuration
- structured filter behavior is consistent across both providers

## Phase 3. Ranking and Explanations

Deliverables:

- Ranking and Evaluation Agent
- Ranking Policy MCP
- Explanation Agent
- grounded response composition

Exit criteria:

- top 10 products are returned with reasoned explanations
- ranking logic is versioned and traceable

## Phase 4. Memory Intelligence

Deliverables:

- Memory Management Agent
- session summarization
- inferred preference updates
- retention and compaction rules

Exit criteria:

- users can leave and return with context recovered
- long sessions remain performant due to summaries

## Phase 5. Hardening

Deliverables:

- observability dashboards
- retry and fallback policies
- performance tuning
- security and access reviews
- offline evaluation suite

Exit criteria:

- latency and reliability targets are met
- audit and traceability requirements are met

## Key Risks

- overloading one agent with too many responsibilities
- search provider differences leaking into orchestration
- unbounded session growth
- weak explanation grounding

## Suggested Acceptance Tests

1. New user starts a fresh session and gets relevant top 10 recommendations.
2. Returning user resumes a prior intent and receives context-aware suggestions.
3. Query with explicit filters behaves consistently across both search providers.
4. Search semantic mode failure still returns useful structured results.
5. Long session compacts correctly and future context recovery remains accurate.
