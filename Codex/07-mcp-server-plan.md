# MCP Server Plan

## Objective

Use MCP servers as the controlled integration layer between agents and external capabilities. Agents should not directly access databases, search providers, or policy stores unless exposed through an MCP tool contract.

## Recommended MCP Servers

1. Session Memory MCP
2. User Profile MCP
3. Search MCP
4. Product Catalog MCP
5. Ranking Policy MCP
6. Policy Rules MCP
7. Grounding Evidence MCP
8. Response Template MCP
9. Retention Policy MCP
10. Schema Registry MCP

## Session Memory MCP

Purpose: read and write session-scoped conversation data from Cosmos DB.

Tools:

- `get_session(sessionId)`
- `get_recent_messages(sessionId, limit)`
- `append_message(sessionId, role, content, metadata)`
- `get_latest_summary(sessionId)`
- `write_summary(sessionId, summary, metadata)`

Used by:

- Session Context Agent
- Memory Management Agent

## User Profile MCP

Purpose: manage user-level long-term preference memory.

Tools:

- `get_user_profile(userId)`
- `update_explicit_preferences(userId, preferences)`
- `update_inferred_preferences(userId, preferences, confidence)`
- `get_preference_history(userId)`

Used by:

- Session Context Agent
- Preference Enrichment Agent
- Memory Management Agent

## Search MCP

Purpose: expose provider-agnostic product retrieval.

Tools:

- `search_products(criteria, options)`
- `get_provider_capabilities()`
- `get_search_health()`

Used by:

- Retrieval Agent

Internal adapters:

- Azure AI Search adapter
- Cosmos DB search adapter

## Product Catalog MCP

Purpose: provide product detail lookup and canonical inventory projection.

Tools:

- `get_products(productIds)`
- `get_product_attributes(productId)`
- `get_availability(productIds)`

Used by:

- Retrieval Agent
- Ranking and Evaluation Agent
- Explanation Agent

## Ranking Policy MCP

Purpose: serve ranking configuration and business scoring rules.

Tools:

- `get_ranking_policy(policyVersion)`
- `score_candidates(candidates, criteria, policyVersion)`
- `get_reason_code_mapping(policyVersion)`

Used by:

- Ranking and Evaluation Agent

## Policy Rules MCP

Purpose: apply business and compliance constraints.

Used by:

- Preference Enrichment Agent

## Grounding Evidence MCP

Purpose: return compact evidence payloads used to generate explanations.

Used by:

- Explanation Agent

## Response Template MCP

Purpose: standardize final response structure for the UI layer.

Used by:

- Response Composer Agent

## Retention Policy MCP

Purpose: apply storage retention, summarization, and compaction rules.

Used by:

- Memory Management Agent

## Schema Registry MCP

Purpose: provide canonical schema definitions for parsed query structures and inventory taxonomy.

Used by:

- Query Parser Agent

## Minimum Viable MCP Set

For the first release, start with:

- Session Memory MCP
- User Profile MCP
- Search MCP
- Product Catalog MCP
- Ranking Policy MCP
