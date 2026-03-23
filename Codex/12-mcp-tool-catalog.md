# MCP Tool Catalog

## Purpose

This document defines the tool names, responsibilities, and intended usage for all MCP servers in the architecture.

## 1. Session Memory MCP

### `get_session(sessionId)`

Returns the session header document, including status, current workflow pointer, summary pointer, and recent recommendation references.

### `get_recent_messages(sessionId, limit)`

Returns the latest ordered chat turns for the active session. Used to reconstruct short-term memory for the current request.

### `append_message(sessionId, role, content, metadata)`

Writes a new user, assistant, system, or tool message into the `sessionMessages` container. This should be append-only.

### `get_latest_summary(sessionId)`

Returns the latest compact session summary if one exists, allowing the workflow to avoid replaying the entire message history.

### `write_summary(sessionId, summary, metadata)`

Creates a new summary snapshot in `sessionSummaries` and updates any session pointers needed for recovery.

### `mark_session_status(sessionId, status)`

Updates session state such as `active`, `completed`, `abandoned`, or `error`.

### `link_workflow_instance(sessionId, workflowInstanceId)`

Associates a session with the current durable workflow instance so recovery and diagnostics can correlate them.

## 2. User Profile MCP

### `get_user_profile(userId)`

Returns explicit preferences, inferred preferences, negative signals, and user-level personalization metadata.

### `update_explicit_preferences(userId, preferences)`

Stores user-declared preferences from settings or direct chat statements with strong confidence.

### `update_inferred_preferences(userId, preferences, confidence)`

Stores or updates learned preferences based on repeated behavior or summary extraction, together with confidence scores.

### `get_preference_history(userId)`

Returns historical preference changes for audit, debugging, or rollback analysis.

### `clear_inferred_preference(userId, preferenceName)`

Removes one inferred preference when later interactions contradict it or a user rejects it.

### `set_user_consent(userId, consent)`

Stores privacy and consent settings relevant to user-memory persistence.

## 3. Search MCP

### `search_products(criteria, options)`

Executes provider-agnostic product retrieval and returns a normalized `RetrievalCandidateSet`.

### `get_provider_capabilities()`

Returns capability flags for the configured provider, such as semantic search support, vector search support, hybrid support, and explainability metadata support.

### `get_search_health()`

Returns the health and readiness of the active search provider, useful for fallback decisions.

### `preview_query_translation(criteria, provider)`

Returns the translated provider-specific query for debugging or validation without executing it.

### `normalize_scores(providerResponse)`

Transforms raw provider-specific scores into canonical score fields used by ranking.

### `search_by_product_ids(productIds)`

Fetches a compact retrieval projection for a known set of products when downstream agents need normalized fields.

## 4. Product Catalog MCP

### `get_products(productIds)`

Returns canonical product projections for a list of products, including title, price, description, attributes, and availability.

### `get_product_attributes(productId)`

Returns detailed category-specific attributes such as size, weight, battery life, material, or compatibility.

### `get_availability(productIds)`

Returns stock, fulfillment, and shipping status for requested products.

### `get_catalog_projection(productIds)`

Returns the exact normalized projection used by retrieval, ranking, and explanation agents.

### `get_category_schema(category)`

Returns expected attributes and validation hints for a product category.

### `get_related_products(productId, limit)`

Returns related or similar products useful for follow-up suggestions and comparison paths.

## 5. Ranking Policy MCP

### `get_ranking_policy(policyVersion)`

Returns the active ranking formula, weights, guardrails, tie-breaking rules, and feature toggles.

### `score_candidates(candidates, criteria, policyVersion)`

Scores a candidate set using the current ranking rules and returns score breakdowns per product.

### `get_reason_code_mapping(policyVersion)`

Returns the mapping from ranking factors to human-readable reason codes such as `PRICE_MATCH` or `BRAND_PREFERENCE`.

### `validate_policy(policyVersion)`

Checks whether a policy version is complete and deployable before a rollout.

### `simulate_ranking(candidates, criteria, policyVersion)`

Runs a non-production ranking simulation for evaluation or comparison across policy versions.

## 6. Policy Rules MCP

### `get_catalog_rules(tenantId)`

Returns catalog-wide constraints for a tenant, such as blocked brands, promoted categories, or market restrictions.

### `get_availability_rules(region)`

Returns region-specific availability and fulfillment rules that affect filtering and ranking.

### `get_exclusion_rules(userContext)`

Returns rules that exclude products for a given user, market, or compliance context.

### `resolve_conflicting_preferences(currentRequest, savedPreferences)`

Applies the precedence model when current user intent conflicts with historical memory.

### `get_business_boost_rules(category)`

Returns optional, controlled business boost logic used in ranking without overriding hard user constraints.

## 7. Grounding Evidence MCP

### `get_product_evidence(productIds, criteria)`

Returns compact fact bundles showing which attributes or catalog facts support recommendation explanations.

### `map_reason_codes(products, criteria)`

Maps product facts and ranking outputs into reason codes used by the Explanation Agent.

### `validate_explanation_grounding(productId, explanationDraft)`

Checks whether a draft explanation is supported by known product facts.

### `get_comparison_facts(productIds)`

Returns normalized facts for comparing products side by side.

## 8. Response Template MCP

### `format_recommendation_response(products, explanations, options)`

Builds the final response payload expected by the chat UI, including summary text and product cards.

### `get_followup_prompt_templates(category)`

Returns suggested next questions tailored to the current category or result set.

### `get_response_style_profile(channel)`

Returns formatting or payload preferences for web, mobile, Teams, or other client channels.

### `format_clarification_response(ambiguities)`

Formats a clarification request when the Query Parser Agent cannot confidently continue.

## 9. Retention Policy MCP

### `get_retention_policy(tenantId)`

Returns retention periods and deletion requirements for raw messages, summaries, profiles, and audit artifacts.

### `should_compact_session(sessionId)`

Evaluates whether a session should be summarized or compacted based on message count, age, or token budget.

### `get_summary_thresholds()`

Returns thresholds such as maximum raw turns, token limits, or summary cadence rules.

### `should_archive_message(messageId)`

Decides whether an old message should be archived, retained, or deleted based on policy.

### `get_profile_memory_update_policy()`

Returns rules for when inferred preferences are allowed to update user memory.

## 10. Schema Registry MCP

### `get_query_schema()`

Returns the canonical schema for `ParsedQuery` so the Query Parser Agent produces structured outputs consistently.

### `get_attribute_schema(category)`

Returns allowed product attributes and datatypes for a category.

### `get_taxonomy()`

Returns the supported category taxonomy, synonyms, and hierarchy definitions.

### `get_filter_operator_rules()`

Returns allowed filter operators and value types to keep generated filters valid.

### `get_response_contract(contractName)`

Returns the schema for workflow contracts such as `ParsedQuery`, `EnrichedSearchCriteria`, and `ChatResponsePayload`.

## Agent-to-Tool Mapping

| Agent | MCP Server | Primary Tools |
|---|---|---|
| Session Context Agent | Session Memory MCP | `get_session`, `get_recent_messages`, `get_latest_summary` |
| Session Context Agent | User Profile MCP | `get_user_profile` |
| Query Parser Agent | Schema Registry MCP | `get_query_schema`, `get_taxonomy`, `get_attribute_schema` |
| Preference Enrichment Agent | User Profile MCP | `get_user_profile` |
| Preference Enrichment Agent | Policy Rules MCP | `resolve_conflicting_preferences`, `get_catalog_rules`, `get_exclusion_rules` |
| Retrieval Agent | Search MCP | `search_products`, `get_provider_capabilities`, `normalize_scores` |
| Retrieval Agent | Product Catalog MCP | `get_catalog_projection`, `get_availability` |
| Ranking Agent | Ranking Policy MCP | `get_ranking_policy`, `score_candidates`, `get_reason_code_mapping` |
| Ranking Agent | Product Catalog MCP | `get_products`, `get_availability` |
| Explanation Agent | Grounding Evidence MCP | `get_product_evidence`, `map_reason_codes`, `validate_explanation_grounding` |
| Explanation Agent | Product Catalog MCP | `get_products`, `get_product_attributes` |
| Response Composer Agent | Response Template MCP | `format_recommendation_response`, `format_clarification_response` |
| Memory Management Agent | Session Memory MCP | `append_message`, `write_summary`, `mark_session_status` |
| Memory Management Agent | User Profile MCP | `update_inferred_preferences`, `clear_inferred_preference` |
| Memory Management Agent | Retention Policy MCP | `should_compact_session`, `get_summary_thresholds`, `get_retention_policy` |
