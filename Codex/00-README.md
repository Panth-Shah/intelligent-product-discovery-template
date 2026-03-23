# Product Inventory Chat Architecture Pack

## Purpose

This document set defines a greenfield architecture for a chat application that:

- Accepts user product discovery queries from a multi-turn chat interface
- Recovers user context from session-level chat history stored in Cosmos DB
- Orchestrates specialized agents through Microsoft Agent Framework Durable Agent Workflow functions
- Searches product inventory through a provider-agnostic retrieval layer
- Supports both Azure AI Search and Cosmos DB based search providers
- Returns top product recommendations with explanations

## Document Map

- `01-solution-overview.md`
- `02-requirements.md`
- `03-agent-architecture.md`
- `04-orchestration-workflow.md`
- `05-data-persistence.md`
- `06-search-provider-architecture.md`
- `07-mcp-server-plan.md`
- `08-security-observability-nfr.md`
- `09-delivery-roadmap.md`
- `10-high-level-workflow-mermaid.md`
- `11-cosmos-data-model.md`
- `12-mcp-tool-catalog.md`

## Target Outcome

The target system should support this logical flow:

User Query + Preferences  
-> Query Parser  
-> Preference Enrichment  
-> Provider-Agnostic Hybrid Search  
-> Ranking and Evaluation  
-> Top 10 Products with Explanations

The design extends that flow with:

- Session recovery from Cosmos DB
- User-level conversation memory
- Durable workflow checkpoints
- Specialized agents with well-scoped MCP tools
- Search portability across retrieval providers
