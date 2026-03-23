# Agent Architecture

## Recommended Agent Set

1. Session Context Agent
2. Query Parser Agent
3. Preference Enrichment Agent
4. Retrieval Agent
5. Ranking and Evaluation Agent
6. Explanation Agent
7. Response Composer Agent
8. Memory Management Agent

## Session Context Agent

Purpose: load relevant user and session memory before product discovery starts.

Responsibilities:

- Resolve current session state
- Load recent chat turns for the active session
- Load user-level persistent preferences and prior summaries
- Build a compact context package for downstream agents

Required MCP servers:

- Session Memory MCP
- User Profile MCP

## Query Parser Agent

Purpose: convert the latest natural language query into a structured intent model.

Responsibilities:

- Extract product category intent
- Extract hard constraints such as price, brand, form factor, and availability
- Extract soft preferences such as style, comfort, premium feel, and battery life
- Identify ambiguity and missing disambiguators

Required MCP servers:

- Schema Registry MCP

## Preference Enrichment Agent

Purpose: merge explicit user query criteria with remembered preferences and policy rules.

Responsibilities:

- Combine parsed intent with saved user preferences
- Resolve conflicts between current query and historical preferences
- Normalize preference weights
- Apply business constraints such as in-stock only or preferred vendors

Required MCP servers:

- User Profile MCP
- Policy Rules MCP

## Retrieval Agent

Purpose: execute provider-agnostic hybrid search over product inventory.

Responsibilities:

- Select the configured provider implementation
- Run structured filters and hybrid retrieval
- Return search metadata for later explanation
- Handle provider fallback logic

Required MCP servers:

- Search MCP
- Product Catalog MCP

## Ranking and Evaluation Agent

Purpose: score, rank, and justify candidate products for the final top 10 list.

Responsibilities:

- Combine retrieval score with business ranking logic
- Weight hard constraints, soft preferences, and semantic similarity
- Penalize low-confidence or poorly matched items
- Produce per-product reason codes

Required MCP servers:

- Ranking Policy MCP
- Product Catalog MCP

## Explanation Agent

Purpose: generate human-readable explanations grounded in retrieved data.

Responsibilities:

- Convert reason codes into concise explanations
- Reference relevant product attributes
- Avoid unsupported marketing claims

Required MCP servers:

- Product Catalog MCP
- Grounding Evidence MCP

## Response Composer Agent

Purpose: assemble the user-facing chat response.

Responsibilities:

- Format the ranked top 10 result set
- Present concise explanations
- Add optional comparison or next-step prompts

Required MCP servers:

- Response Template MCP

## Memory Management Agent

Purpose: maintain durable and cost-efficient memory over time.

Responsibilities:

- Persist the latest interaction artifacts
- Summarize long conversations
- Update inferred preferences when confidence passes threshold
- Write compact session summaries

Required MCP servers:

- Session Memory MCP
- User Profile MCP
- Retention Policy MCP

## Interaction Rules

- Session Context Agent runs first for every request.
- Query Parser Agent must not call search directly.
- Preference Enrichment Agent is the only component that merges historical preference memory into active criteria.
- Retrieval Agent is the only component allowed to switch search providers.
- Ranking and Evaluation Agent owns final recommendation ordering.
- Explanation Agent can only use grounded evidence.
- Memory Management Agent runs after response generation and can also run asynchronously for compaction jobs.
