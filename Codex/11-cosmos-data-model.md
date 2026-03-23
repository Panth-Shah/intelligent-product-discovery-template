# Cosmos DB Data Model

## Container Overview

| Container | Purpose | Partition Key | Primary Access Pattern |
|---|---|---|---|
| `users` | User-level profile and persistent preferences | `/tenantId` | Get user profile and memory by tenant plus user |
| `sessions` | Session metadata and workflow pointers | `/userId` | List sessions for a user and get active session |
| `sessionMessages` | Ordered chat turn history | `/sessionId` | Read recent messages for one session |
| `sessionSummaries` | Long-session compaction and memory summaries | `/sessionId` | Read latest summary for one session |
| `workflowExecutions` | Durable workflow execution state | `/workflowInstanceId` | Track or resume workflow instance |
| `recommendationAudit` | Search and ranking evidence | `/userId` | Audit recommendation events per user |
| `products` | Canonical inventory documents if stored in Cosmos DB | `/category` or `/productId` | Search provider backing store and product lookup |

## 1. `users` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Document ID, recommended format `tenantId:userId` |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | Unique user identifier |
| `profileVersion` | number | Yes | Version for optimistic concurrency |
| `explicitPreferences` | object | No | User-declared preferences |
| `inferredPreferences` | object[] | No | Learned preferences with confidence |
| `dislikedAttributes` | object[] | No | Negative preference signals |
| `preferredCategories` | string[] | No | Favorite categories |
| `priceSensitivity` | string | No | Example: `budget`, `midrange`, `premium` |
| `shippingPreferences` | object | No | Shipping speed or region preferences |
| `lastInteractionAt` | string | Yes | ISO timestamp |
| `createdAt` | string | Yes | ISO timestamp |
| `updatedAt` | string | Yes | ISO timestamp |
| `consent` | object | No | Consent and privacy flags |
| `ttl` | number | No | Optional TTL override |

### Example Document

```json
{
  "id": "contoso:u123",
  "tenantId": "contoso",
  "userId": "u123",
  "profileVersion": 7,
  "explicitPreferences": {
    "brands": ["Lenovo", "Dell"],
    "maxBudget": 1500,
    "preferredScreenSizes": ["13-inch", "14-inch"]
  },
  "inferredPreferences": [
    {
      "name": "lightweight",
      "weight": 0.84,
      "confidence": 0.88,
      "source": "conversation_summary"
    }
  ],
  "dislikedAttributes": [
    {
      "name": "gaming_style",
      "confidence": 0.91
    }
  ],
  "preferredCategories": ["laptops", "tablets"],
  "priceSensitivity": "midrange",
  "shippingPreferences": {
    "maxDeliveryDays": 3
  },
  "lastInteractionAt": "2026-03-22T18:40:00Z",
  "createdAt": "2026-03-20T10:00:00Z",
  "updatedAt": "2026-03-22T18:40:00Z"
}
```

## 2. `sessions` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Session document ID, recommended `sessionId` |
| `sessionId` | string | Yes | Session identifier |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | Session owner |
| `status` | string | Yes | `active`, `completed`, `abandoned`, `error` |
| `channel` | string | No | `web`, `mobile`, `teams`, etc. |
| `startedAt` | string | Yes | ISO timestamp |
| `lastMessageAt` | string | Yes | ISO timestamp |
| `updatedAt` | string | Yes | ISO timestamp |
| `currentSummaryId` | string | No | Pointer to latest summary |
| `activeWorkflowInstanceId` | string | No | Current orchestration instance |
| `lastRecommendedProductIds` | string[] | No | Recent recommendation references |
| `unresolvedIntent` | string | No | Pending clarification topic |
| `sessionAttributes` | object | No | Locale, region, feature flags |

### Example Document

```json
{
  "id": "s789",
  "sessionId": "s789",
  "tenantId": "contoso",
  "userId": "u123",
  "status": "active",
  "channel": "web",
  "startedAt": "2026-03-22T18:20:00Z",
  "lastMessageAt": "2026-03-22T18:40:00Z",
  "updatedAt": "2026-03-22T18:40:00Z",
  "currentSummaryId": "sum-12",
  "activeWorkflowInstanceId": "wf-991",
  "lastRecommendedProductIds": ["p1", "p7", "p9"],
  "sessionAttributes": {
    "locale": "en-US",
    "market": "US"
  }
}
```

## 3. `sessionMessages` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Message document ID |
| `messageId` | string | Yes | Message identifier |
| `sessionId` | string | Yes | Parent session |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | User owner |
| `role` | string | Yes | `user`, `assistant`, `system`, `tool` |
| `sequence` | number | Yes | Ordered turn number |
| `content` | string | Yes | Message text |
| `contentType` | string | Yes | `text`, `json`, `tool_result` |
| `metadata` | object | No | Client or tool metadata |
| `createdAt` | string | Yes | ISO timestamp |
| `workflowInstanceId` | string | No | Associated workflow instance |

### Example Document

```json
{
  "id": "msg-1009",
  "messageId": "msg-1009",
  "sessionId": "s789",
  "tenantId": "contoso",
  "userId": "u123",
  "role": "user",
  "sequence": 14,
  "content": "Show me lightweight 14-inch laptops under $1200.",
  "contentType": "text",
  "metadata": {
    "channel": "web",
    "clientRequestId": "req-501"
  },
  "createdAt": "2026-03-22T18:40:00Z",
  "workflowInstanceId": "wf-991"
}
```

## 4. `sessionSummaries` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Summary document ID |
| `summaryId` | string | Yes | Summary identifier |
| `sessionId` | string | Yes | Parent session |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | User owner |
| `summaryVersion` | number | Yes | Version number |
| `summaryText` | string | Yes | Condensed conversational state |
| `coveredMessageStart` | number | Yes | First sequence included |
| `coveredMessageEnd` | number | Yes | Last sequence included |
| `extractedPreferences` | object[] | No | Preferences learned from summary |
| `openQuestions` | string[] | No | Clarifications still unresolved |
| `recommendedProductIds` | string[] | No | Referenced products |
| `createdAt` | string | Yes | ISO timestamp |

### Example Document

```json
{
  "id": "sum-12",
  "summaryId": "sum-12",
  "sessionId": "s789",
  "tenantId": "contoso",
  "userId": "u123",
  "summaryVersion": 3,
  "summaryText": "User prefers lightweight midrange laptops, dislikes bulky gaming designs, and values fast shipping.",
  "coveredMessageStart": 1,
  "coveredMessageEnd": 13,
  "extractedPreferences": [
    {
      "name": "lightweight",
      "weight": 0.84
    }
  ],
  "openQuestions": [],
  "recommendedProductIds": ["p1", "p7"],
  "createdAt": "2026-03-22T18:35:00Z"
}
```

## 5. `workflowExecutions` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Workflow document ID, recommended `workflowInstanceId` |
| `workflowInstanceId` | string | Yes | Durable workflow identifier |
| `workflowVersion` | string | Yes | Workflow contract version |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | User owner |
| `sessionId` | string | Yes | Parent session |
| `status` | string | Yes | `running`, `completed`, `failed`, `compacting` |
| `currentStage` | string | Yes | Current workflow step |
| `stageHistory` | object[] | No | Step timings and status |
| `providerUsed` | string | No | `AzureAISearch` or `CosmosDb` |
| `correlationId` | string | Yes | End-to-end trace ID |
| `error` | object | No | Error information |
| `startedAt` | string | Yes | ISO timestamp |
| `completedAt` | string | No | ISO timestamp |
| `updatedAt` | string | Yes | ISO timestamp |

### Example Document

```json
{
  "id": "wf-991",
  "workflowInstanceId": "wf-991",
  "workflowVersion": "1.0.0",
  "tenantId": "contoso",
  "userId": "u123",
  "sessionId": "s789",
  "status": "completed",
  "currentStage": "PersistConversationArtifacts",
  "stageHistory": [
    {
      "stage": "ResolveSessionContext",
      "status": "completed",
      "durationMs": 120
    },
    {
      "stage": "ExecuteHybridRetrieval",
      "status": "completed",
      "durationMs": 780
    }
  ],
  "providerUsed": "AzureAISearch",
  "correlationId": "corr-335",
  "startedAt": "2026-03-22T18:40:00Z",
  "completedAt": "2026-03-22T18:40:03Z",
  "updatedAt": "2026-03-22T18:40:03Z"
}
```

## 6. `recommendationAudit` Container

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Audit document ID |
| `recommendationId` | string | Yes | Recommendation event identifier |
| `workflowInstanceId` | string | Yes | Workflow reference |
| `tenantId` | string | Yes | Tenant boundary |
| `userId` | string | Yes | User owner |
| `sessionId` | string | Yes | Parent session |
| `providerUsed` | string | Yes | Search provider used |
| `parsedQuery` | object | Yes | Parsed query snapshot |
| `enrichedCriteria` | object | Yes | Enriched search criteria snapshot |
| `candidateProductIds` | string[] | Yes | Candidate pool |
| `topProductIds` | string[] | Yes | Final top 10 |
| `rankingReasons` | object[] | Yes | Per-product explanation and reason codes |
| `responseSummary` | string | No | User-facing summary snapshot |
| `createdAt` | string | Yes | ISO timestamp |

### Example Document

```json
{
  "id": "rec-444",
  "recommendationId": "rec-444",
  "workflowInstanceId": "wf-991",
  "tenantId": "contoso",
  "userId": "u123",
  "sessionId": "s789",
  "providerUsed": "AzureAISearch",
  "parsedQuery": {
    "category": "laptop",
    "maxPrice": 1200
  },
  "enrichedCriteria": {
    "preferredBrands": ["Lenovo", "Dell"],
    "softPreferences": ["lightweight", "fast_shipping"]
  },
  "candidateProductIds": ["p1", "p2", "p3", "p4"],
  "topProductIds": ["p1", "p3", "p2"],
  "rankingReasons": [
    {
      "productId": "p1",
      "reasonCodes": ["PRICE_MATCH", "WEIGHT_MATCH", "FAST_SHIPPING"]
    }
  ],
  "responseSummary": "Top lightweight laptops under budget with fast shipping.",
  "createdAt": "2026-03-22T18:40:03Z"
}
```

## 7. `products` Container

This container is only needed when Cosmos DB is the backing product inventory or when product details are also kept in Cosmos DB.

### Document Shape

| Field | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Product ID |
| `productId` | string | Yes | Product identifier |
| `sku` | string | No | Stock keeping unit |
| `category` | string | Yes | Product category |
| `brand` | string | No | Brand name |
| `title` | string | Yes | Product title |
| `description` | string | No | Searchable description |
| `price` | number | Yes | Current price |
| `currency` | string | Yes | Currency code |
| `availability` | object | Yes | Inventory status |
| `attributes` | object | No | Category-specific attributes |
| `tags` | string[] | No | Search and merchandising tags |
| `rating` | number | No | Aggregate rating |
| `shipping` | object | No | Shipping characteristics |
| `embedding` | number[] | No | Optional vector embedding |
| `lastUpdated` | string | Yes | ISO timestamp |

### Example Document

```json
{
  "id": "p1",
  "productId": "p1",
  "sku": "LAP-1001",
  "category": "laptops",
  "brand": "Lenovo",
  "title": "Lenovo Slim 14",
  "description": "Lightweight 14-inch productivity laptop with all-day battery life.",
  "price": 1099,
  "currency": "USD",
  "availability": {
    "inStock": true,
    "quantity": 24
  },
  "attributes": {
    "screenSize": "14-inch",
    "weightLbs": 2.9,
    "batteryHours": 12
  },
  "tags": ["lightweight", "student", "portable"],
  "rating": 4.6,
  "shipping": {
    "estimatedDays": 2
  },
  "lastUpdated": "2026-03-22T12:00:00Z"
}
```

## Container Relationship View

```mermaid
erDiagram
    USERS ||--o{ SESSIONS : owns
    SESSIONS ||--o{ SESSION_MESSAGES : contains
    SESSIONS ||--o{ SESSION_SUMMARIES : has
    SESSIONS ||--o{ WORKFLOW_EXECUTIONS : runs
    WORKFLOW_EXECUTIONS ||--o{ RECOMMENDATION_AUDIT : creates
    RECOMMENDATION_AUDIT }o--o{ PRODUCTS : references
```

## Access Pattern Guidance

- Use append-only writes in `sessionMessages`.
- Use optimistic concurrency in `users`, `sessions`, and `sessionSummaries`.
- Keep `recommendationAudit` immutable after creation.
- Keep `workflowExecutions` update frequency controlled to avoid hot partitions from excessive stage writes.
