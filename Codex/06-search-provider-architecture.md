# Search Provider Architecture

## Objective

Build a provider-agnostic search layer that supports the same logical product retrieval workflow against:

- Azure AI Search
- Cosmos DB search implementation

The orchestration and agents must depend only on a common retrieval contract.

## Canonical Retrieval Contract

The Retrieval Agent should call a stable interface like:

```text
search(criteria, options) -> RetrievalCandidateSet
```

### `criteria`

- category intent
- structured filters
- semantic query text
- optional vector embedding
- preference boosts
- sorting hints

### `options`

- page size
- candidate pool size
- provider override
- timeout policy
- fallback behavior

### `RetrievalCandidateSet`

- candidate products
- raw provider score
- matched attributes
- retrieval mode used
- provider metadata

## Common Search Pipeline

1. Translate `EnrichedSearchCriteria` into canonical retrieval request.
2. Apply structured filters.
3. Execute semantic, keyword, or vector retrieval based on provider capability.
4. Merge and normalize scores.
5. Return top candidate pool for ranking.

## Provider Capability Model

Each provider should publish capability flags:

- supportsKeywordSearch
- supportsSemanticSearch
- supportsVectorSearch
- supportsHybridSearch
- supportsFacets
- supportsExplainabilityMetadata

## Provider 1: Azure AI Search

Best fit:

- advanced hybrid search
- semantic ranking
- richer search tuning

Design notes:

- index searchable inventory projections
- store retrievable fields and filterable facets
- optionally store vector embeddings
- keep implementation details behind Search MCP

## Provider 2: Cosmos DB Search Implementation

Best fit:

- reduced architectural spread
- simpler deployments where search demands are moderate

Design notes:

- use inventory documents stored in Cosmos DB
- implement structured plus text retrieval with the chosen Cosmos query pattern
- add vector-capable search if available in the target account design
- otherwise fall back to structured plus keyword strategy

## Product Index Projection

Use a common projection model:

- `productId`
- `title`
- `description`
- `brand`
- `category`
- `price`
- `availability`
- `rating`
- `shippingSpeed`
- `attributes`
- `tags`
- `embedding`
- `lastUpdated`

## Portability Rules

- Agents must not know which search provider is active.
- Provider selection must be environment-configured.
- Search evidence returned to ranking must be normalized.
- Capability gaps must degrade gracefully.

## Testing Strategy

- Run the same retrieval contract tests against both providers.
- Validate identical handling of hard filters.
- Compare candidate overlap and ranking quality.
- Measure recall, latency, and explanation quality by provider.
