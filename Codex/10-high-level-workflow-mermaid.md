# High-Level Workflow

## End-to-End Architecture Flow

```mermaid
flowchart TD
    U[User in Chat UI] --> A[Chat API / HTTP Entry]
    A --> B[Authenticate User and Resolve Tenant]
    B --> C[Resolve userId and sessionId]
    C --> D[Start or Resume Durable Agent Workflow]

    D --> E[Session Context Agent]
    E --> E1[Session Memory MCP]
    E --> E2[User Profile MCP]
    E1 --> DB1[(Cosmos DB sessions)]
    E1 --> DB2[(Cosmos DB sessionMessages)]
    E1 --> DB3[(Cosmos DB sessionSummaries)]
    E2 --> DB4[(Cosmos DB users)]

    E --> F[Query Parser Agent]
    F --> F1[Schema Registry MCP]

    F --> G{Confidence High Enough?}
    G -- No --> H[Clarification Response Path]
    H --> R[Response Composer Agent]

    G -- Yes --> I[Preference Enrichment Agent]
    I --> I1[User Profile MCP]
    I --> I2[Policy Rules MCP]

    I --> J[Retrieval Agent]
    J --> J1[Search MCP]
    J --> J2[Product Catalog MCP]

    J1 --> K{Configured Provider}
    K -- Azure AI Search --> L[(Azure AI Search Index)]
    K -- Cosmos DB Search --> M[(Cosmos DB Product Inventory)]

    J --> N[Ranking and Evaluation Agent]
    N --> N1[Ranking Policy MCP]
    N --> J2

    N --> O[Explanation Agent]
    O --> O1[Grounding Evidence MCP]
    O --> J2

    O --> R[Response Composer Agent]
    R --> R1[Response Template MCP]
    R --> S[Return Top 10 Products with Explanations]

    S --> T[Memory Management Agent]
    T --> T1[Session Memory MCP]
    T --> T2[User Profile MCP]
    T --> T3[Retention Policy MCP]

    T1 --> DB2
    T1 --> DB3
    T2 --> DB4
    T --> DB5[(Cosmos DB workflowExecutions)]
    T --> DB6[(Cosmos DB recommendationAudit)]
```

## Durable Workflow View

```mermaid
flowchart LR
    A[ResolveSessionContext] --> B[ParseQuery]
    B --> C{Needs Clarification?}
    C -- Yes --> D[Compose Clarification Response]
    D --> E[Persist Conversation]
    C -- No --> F[EnrichPreferences]
    F --> G[ExecuteHybridRetrieval]
    G --> H[RankCandidates]
    H --> I[GenerateExplanations]
    I --> J[ComposeResponse]
    J --> K[PersistConversationArtifacts]
    K --> L[TriggerAsyncMemoryCompaction]
```

## Data Interaction View

```mermaid
flowchart TD
    A[Incoming Message] --> B[Load Session State]
    B --> C[Load User Memory]
    C --> D[Build Working Context]
    D --> E[Run Search and Ranking]
    E --> F[Generate Response]
    F --> G[Append Assistant Message]
    G --> H[Write Recommendation Audit]
    H --> I[Update Workflow Execution]
    I --> J[Optional Session Summarization]
    J --> K[Update Inferred Preferences]
```

## Provider-Agnostic Search Flow

```mermaid
flowchart LR
    A[EnrichedSearchCriteria] --> B[Search MCP]
    B --> C[Canonical Retrieval Contract]
    C --> D{Provider}
    D -- Azure AI Search --> E[Azure Query Translator]
    D -- Cosmos DB --> F[Cosmos Query Translator]
    E --> G[Azure Hybrid Search]
    F --> H[Cosmos Structured or Semantic Search]
    G --> I[Score Normalizer]
    H --> I
    I --> J[RetrievalCandidateSet]
    J --> K[Ranking Agent]
```

## Operational Notes

- The workflow should treat Cosmos DB as the durable state backbone for user memory, session memory, and recommendation auditability.
- The Search MCP is the only place where Azure AI Search versus Cosmos DB selection should occur.
- The Memory Management Agent should run after every completed response and can also be scheduled asynchronously for session compaction.
