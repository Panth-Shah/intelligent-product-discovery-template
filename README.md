# Product Discovery Chat — Agent Orchestration Reference Architecture

A reference implementation for a **multi-agent product discovery chat system** built with **.NET 8**, **Azure Durable Functions**, **Semantic Kernel**, and **Cosmos DB**.

Users ask natural language product questions, and a durable workflow orchestrates 8 specialized agents through a 9-step pipeline that parses queries, enriches preferences, searches inventory, ranks candidates, and returns explained top-10 recommendations.

## Architecture Overview

```
Client Chat UI
  │
  ▼
Azure Functions HTTP Trigger (/api/chat)
  │
  ▼
Durable Workflow Orchestrator
  │
  ├─► Session Context Agent      ──► Cosmos DB (sessions, messages, summaries, users)
  ├─► Query Parser Agent         ──► rule-based + optional LLM (Semantic Kernel)
  ├─► Preference Enrichment Agent──► user profile memory merge
  ├─► Retrieval Agent            ──► Search Provider (Cosmos DB or Azure AI Search)
  ├─► Ranking Agent              ──► multi-signal scoring (retrieval + preference + business)
  ├─► Explanation Agent          ──► grounded reason-code explanations
  ├─► Response Composer Agent    ──► top-10 formatted response
  └─► Memory Management Agent   ──► persist artifacts + session compaction
  │
  ├─► MCP Server (Container App) ── Session Memory, User Profile, Search, Catalog, Ranking
  │
  ▼
Cosmos DB: users│sessions│sessionMessages│sessionSummaries│workflowExecutions│recommendationAudit│products
```

## Solution Structure

```
ProductDiscoveryChat.sln
├── src/
│   ├── ProductDiscovery.Contracts/      # Shared models, workflow DTOs, search contracts
│   ├── ProductDiscovery.Persistence/    # Cosmos DB service, repositories (7 containers)
│   ├── ProductDiscovery.Search/         # Search abstraction + Cosmos DB / Azure AI Search providers
│   ├── ProductDiscovery.Agents/         # 8 Semantic Kernel agents (with rule-based fallbacks)
│   ├── ProductDiscovery.McpServer/      # ASP.NET Core MCP server (containerized, 5 tool groups)
│   └── ProductDiscovery.Functions/      # Azure Functions: HTTP trigger, orchestrator, activities
├── data/seed/                           # Sample products (20), users (3), request payloads
├── infra/                               # Azure Bicep (Cosmos, Functions, Container Apps, ACR, AI Search)
├── docker-compose.yml                   # Local development (Cosmos Emulator + Azurite + MCP Server)
├── Dockerfile.mcpserver                 # MCP Server container image
├── Dockerfile.functions                 # Functions container image
└── Codex/                               # Architecture design documents
```

## Prerequisites

| Tool | Version | Purpose |
|------|---------|---------|
| .NET SDK | 8.0+ | Build and run |
| Azure Functions Core Tools | 4.x | Local Functions runtime |
| Docker Desktop | Latest | Cosmos Emulator + containers |
| Azure CLI | 2.60+ | Azure deployment |
| Azurite | Latest | Local storage emulator (or Docker) |

## Quick Start — Local Development

### 1. Build the Solution

```bash
dotnet restore ProductDiscoveryChat.slnx
dotnet build ProductDiscoveryChat.slnx
```

### 2. Start Local Infrastructure

**Option A: Docker Compose** (recommended)

```bash
docker-compose up -d cosmos-emulator azurite
```

Wait ~60s for the Cosmos Emulator to start. Access the emulator portal at https://localhost:8081/_explorer/index.html.

**Option B: Manual**

- Install and start [Azure Cosmos DB Emulator](https://learn.microsoft.com/azure/cosmos-db/local-emulator) 
- Install and start [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) (`azurite --blobHost 0.0.0.0 --queueHost 0.0.0.0 --tableHost 0.0.0.0`)

### 3. Start the Azure Functions Host

```bash
cd src/ProductDiscovery.Functions
func start
```

The function app starts at `http://localhost:7071`.

### 4. Seed Sample Data

```bash
curl -X POST http://localhost:7071/api/seed
```

This initializes Cosmos DB containers and loads 20 products + 3 user profiles from `data/seed/`.

### 5. Send a Chat Request

```bash
curl -X POST http://localhost:7071/api/chat \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "u123",
    "tenantId": "contoso",
    "message": "Show me lightweight 14-inch laptops under $1200"
  }'
```

**Expected response** — top 10 laptops ranked by combined retrieval, preference, and business scores with grounded explanations.

### 6. Start the MCP Server (optional)

```bash
cd src/ProductDiscovery.McpServer
dotnet run
```

The MCP server starts at `http://localhost:5100` with endpoints:
- `GET  /health`
- `POST /mcp/search/products`
- `GET  /mcp/user-profile/{tenantId}/{userId}`
- `GET  /mcp/session-memory/session/{sessionId}/messages`
- `GET  /mcp/product-catalog/products/{productId}`
- `GET  /mcp/ranking-policy/policy/{version}`

## Sample Requests

See `data/seed/sample-requests.json` for a full set of test payloads including:

| Scenario | User | Expected Behavior |
|----------|------|-------------------|
| Laptop search with budget | u123 | Returns lightweight laptops ≤$1200, prefers Lenovo/Dell |
| Noise-cancelling headphones | u456 | Returns wireless NC headphones, prefers Apple/Sony |
| Professional monitor | u789 | Returns QHD+ USB-C monitors, prefers Samsung/Dell |
| New user tablet search | new | Creates profile, returns tablets ≤$700 |
| Ambiguous query | u123 | Returns clarification prompt |
| Brand-specific search | u456 | Returns Sony headphones ≤$400 |

## Durable Workflow Pipeline

The orchestrator runs 9 sequential activities:

```
1. ResolveSessionContext   → Load/create session, user profile, recent messages, latest summary
2. ParseQuery              → Extract structured intent from natural language (rule-based + optional LLM)
3. EnrichPreferences       → Merge current query with user memory (explicit > inferred)
   ↳ [If clarification needed] → ComposeClarification → PersistConversation → Return
4. ExecuteHybridRetrieval  → Provider-agnostic search (Cosmos DB or Azure AI Search)
5. RankCandidates          → Multi-signal scoring: 30% retrieval + 35% preference + 35% business
6. GenerateExplanations    → Grounded reason-code explanations per product
7. ComposeResponse         → Format top-10 with explanations and follow-up prompts
8. PersistConversation     → Store messages, update session, write recommendation audit
9. MemoryCompaction        → Summarize long sessions, update inferred preferences (async)
```

## Search Provider Configuration

The search layer is provider-agnostic. Switch providers via configuration:

| Setting | Values | Description |
|---------|--------|-------------|
| `Search__Provider` | `CosmosDb` or `AzureAISearch` | Active provider |
| `Search__AzureAISearch__Endpoint` | URL | AI Search endpoint |
| `Search__AzureAISearch__ApiKey` | Key | AI Search admin key |
| `Search__AzureAISearch__IndexName` | `products` | Index name |

**Cosmos DB Provider** — structured filtering + keyword relevance ranking. Works locally out of the box.

**Azure AI Search Provider** — full hybrid search with semantic ranking. Requires an Azure AI Search resource.

## Optional LLM Integration

Add an OpenAI key for enhanced query parsing and explanation generation:

```
OpenAI__ApiKey=sk-...
OpenAI__Model=gpt-4o-mini
```

Without an API key, agents fall back to deterministic rule-based logic (fully functional).

## Azure Deployment

### 1. Create Resource Group

```bash
az group create --name rg-product-discovery --location eastus2
```

### 2. Deploy Infrastructure

```bash
az deployment group create \
  --resource-group rg-product-discovery \
  --template-file infra/main.bicep \
  --parameters baseName=proddisc searchProvider=CosmosDb
```

This provisions:
- **Cosmos DB** (serverless) with 7 containers
- **Azure Functions** (Consumption plan, .NET 8 isolated)
- **Container Registry** (Basic)
- **Container App Environment** + MCP Server container app
- **Application Insights** + Log Analytics
- **Azure AI Search** (Basic, only if `searchProvider=AzureAISearch`)

### 3. Build and Push MCP Server Image

```bash
# Get registry login server from deployment output
ACR_NAME=$(az deployment group show -g rg-product-discovery -n containerRegistry --query properties.outputs.registryName.value -o tsv)
az acr login --name $ACR_NAME

docker build -t $ACR_NAME.azurecr.io/mcp-server:latest -f Dockerfile.mcpserver .
docker push $ACR_NAME.azurecr.io/mcp-server:latest
```

### 4. Deploy Function App Code

```bash
cd src/ProductDiscovery.Functions
dotnet publish -c Release -o ./publish
cd publish
func azure functionapp publish <functionAppName>
```

### 5. Seed Data in Azure

```bash
FUNC_URL=$(az deployment group show -g rg-product-discovery -n functionApp --query properties.outputs.functionAppUrl.value -o tsv)
curl -X POST "$FUNC_URL/api/seed"
```

### 6. Test

```bash
curl -X POST "$FUNC_URL/api/chat" \
  -H "Content-Type: application/json" \
  -d '{"userId":"u123","tenantId":"contoso","message":"Show me lightweight laptops under $1200"}'
```

## Cosmos DB Data Model

| Container | Partition Key | Purpose |
|-----------|--------------|---------|
| `users` | `/tenantId` | User profiles and preference memory |
| `sessions` | `/userId` | Session metadata and workflow pointers |
| `sessionMessages` | `/sessionId` | Ordered chat turn history |
| `sessionSummaries` | `/sessionId` | Compacted session summaries |
| `workflowExecutions` | `/workflowInstanceId` | Durable workflow execution tracking |
| `recommendationAudit` | `/userId` | Search/ranking evidence for audit |
| `products` | `/category` | Product inventory (Cosmos search provider) |

## MCP Server Tool Catalog

| MCP Server | Endpoints | Used By |
|------------|-----------|---------|
| Session Memory | GET/POST session, messages, summary, status, workflow link | Session Context, Memory Management |
| User Profile | GET/PUT/DELETE profile, preferences, history | Session Context, Preference Enrichment, Memory |
| Search | POST products, GET capabilities, GET health | Retrieval Agent |
| Product Catalog | POST batch, GET product, attributes, availability, related | Retrieval, Ranking, Explanation |
| Ranking Policy | GET policy, reason codes, POST score, GET validate | Ranking Agent |

## Configuration Reference

| Variable | Default | Description |
|----------|---------|-------------|
| `CosmosDb__ConnectionString` | Emulator | Cosmos DB connection |
| `CosmosDb__DatabaseName` | `ProductDiscoveryChat` | Database name |
| `Search__Provider` | `CosmosDb` | Search provider selection |
| `Search__AzureAISearch__Endpoint` | _(empty)_ | AI Search endpoint |
| `Search__AzureAISearch__ApiKey` | _(empty)_ | AI Search key |
| `OpenAI__ApiKey` | _(empty)_ | Optional LLM for agents |
| `OpenAI__Model` | `gpt-4o-mini` | OpenAI model name |
| `AzureWebJobsStorage` | `UseDevelopmentStorage=true` | Durable Functions storage |

## Design Documents

See `Codex/` for the full architecture pack:
- Solution Overview, Requirements, Agent Architecture, Orchestration Workflow
- Data Persistence, Search Provider Architecture, MCP Server Plan
- Security & Observability, Delivery Roadmap, Data Model, Tool Catalog
