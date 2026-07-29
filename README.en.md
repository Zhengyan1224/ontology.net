# Ontology Platform

[中文](README.md) | English

> **Ontology Platform** — A lightweight semantic model based on property graphs + natural language definitions, powered by LLM-as-Reasoner, with semi-automatic ontology building from database schemas and MCP Server for AI agent integration.

---

## Table of Contents

- [Overview](#overview)
- [Key Features](#key-features)
- [Tech Stack](#tech-stack)
- [Quick Start](#quick-start)
  - [Prerequisites](#prerequisites)
  - [Using Docker Compose (Recommended)](#using-docker-compose-recommended)
  - [Running Manually](#running-manually)
  - [Development Mode](#development-mode)
- [Configuration](#configuration)
- [API Overview](#api-overview)
- [MCP Integration](#mcp-integration)
- [Running Tests](#running-tests)
- [Project Structure](#project-structure)
- [Documentation](#documentation)

---

## Overview

Ontology Platform is an ontology intelligence platform with the following core ideas:

- **Lightweight Semantic Model** — No OWL/RDF/SHACL. Uses **property graphs (Neo4j) + natural language definitions** to model entities, relationships, rules, and actions.
- **LLM-as-Reasoner** — Leverages large language models for reasoning with 3-dimensional confidence scoring (reasoning × rule-support × data-freshness).
- **Semi-Automatic Building** — Scans schemas from PostgreSQL / MySQL / SQL Server / Oracle / MongoDB and auto-suggests entities and relationships.
- **Decision + Callback Output** — The platform produces decisions, and business systems execute via HTTP callbacks with a feedback endpoint.
- **MCP Server** — Exposes 16 tools via Model Context Protocol for direct AI agent integration.

---

## Key Features

| Feature | Description |
|---------|-------------|
| **Ontology Management** | CRUD for entity types, instances, relationships, business rules, and actions |
| **LLM Reasoning** | Streaming (`GET /api/reason/stream`) and non-streaming (`POST /api/reason`) with depth profiles |
| **3D Confidence** | reasoning × rule-support × data-freshness |
| **Database Scanning** | PostgreSQL, MySQL, SQL Server, MongoDB (built-in); Oracle (plugin) |
| **Custom Queries** | Per-datasource custom queries, view/procedure scanning |
| **Plugin System** | External scanner plugins via `ISchemaScanner` |
| **Drift Detection** | Background timer compares DB schemas against ontology |
| **Semantic Cache** | Cosine-similarity based in-memory cache for repeated reasoning |
| **Model Routing** | Auto-selects LLM model by task type and depth |
| **MCP Server** | SSE + Streamable HTTP dual transport, 16 auto-registered tools (SDK 2.0) |
| **Streaming Reasoning** | Real-time via Server-Sent Events |
| **Callback Mechanism** | HTTP callbacks with feedback loop |
| **Audit Log** | Append-only JSONL audit trail |
| **Versioning** | Git-style snapshots with rollback |
| **Export/Import** | JSON import/export for entity types, entities, relationships, rules |
| **Rule Recommendations** | LLM-powered rule suggestions |
| **Authentication** | JWT + API Key dual mechanism |
| **Observability** | Serilog JSON logging, Prometheus metrics, OpenTelemetry tracing, health checks |
| **Swagger** | `/swagger` interactive API docs (development) |
| **Frontend SPA** | Pure HTML/CSS/JS dashboard |

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 10 |
| Graph Database | Neo4j 5.x (Cypher) |
| LLM | OpenAI-compatible API (GPT-4o, o1-mini, etc.) |
| Frontend | Vanilla HTML + CSS + JS (no build toolchain) |
| Serialization | System.Text.Json (SnakeCaseLower) |
| Auth | JWT Bearer + X-Api-Key PolicyScheme |
| Observability | Serilog + Prometheus + OpenTelemetry |
| MCP SDK | ModelContextProtocol.AspNetCore 2.0 |
| Docs | Microsoft.AspNetCore.OpenApi |
| Testing | xUnit + NSubstitute + Microsoft.AspNetCore.Mvc.Testing |
| Container | Docker + Docker Compose |

---

## AOT Compatibility

The platform has been adapted for AOT (Ahead-of-Time) compilation at the code level. This section explains the current status and caveats.

### Design Principles

| Principle | Description |
|-----------|-------------|
| **Source-generated serialization** | All `System.Text.Json` serialization uses `AppJsonSerializerContext` source generation with `SnakeCaseLower` naming — zero runtime reflection |
| **No anonymous types** | All API responses and internal data structures use named types or `JsonObject` — no `new { }` runtime serialization |
| **Pure middleware observability** | Prometheus and OpenTelemetry use middleware/listener patterns — no IL rewriting |
| **Database driver isolation** | AOT-incompatible packages (Oracle) are isolated in a separate plugin project, not blocking the main build |

### Serialization Architecture

```
AppJsonSerializerContext  (85+ [JsonSerializable] registrations)
  ├── All API response models (HealthCheckResponse, LoginResponse, ...)
  ├── SSE event models (SseTokenEvent, SseMetaEvent, SseErrorEvent, SseDoneEvent)
  ├── MCP communication models (McpError, CallbackPayload, ...)
  ├── Reasoning/decision models (ReasoningResult, ActionResult, FeedbackResponse, ...)
  └── LLM communication models (ChatRequest, ChatResponse, EmbeddingRequest, ...)

HttpJsonOptions.TypeInfoResolver = AppJsonSerializerContext.Default
```

### Package Compatibility

| Package | Status | Notes |
|---------|--------|-------|
| ✅ **Microsoft.AspNetCore.OpenApi** | Compatible | Replaces Swashbuckle, metadata generation without reflection |
| ✅ **System.Text.Json source gen** | Compatible | 85+ `[JsonSerializable]`, zero runtime reflection |
| ❌ **Oracle.ManagedDataAccess** | Plugin-isolated | Targets .NET Framework, moved to `OracleScannerPlugin/` |
| ⚠️ **ModelContextProtocol** | Preview | Dynamic JSON-RPC, AOT needs verification |
| ⚠️ **Neo4j.Driver** | Needs verification | Depends on Newtonsoft.Json |
| ✅ **prometheus-net.AspNetCore** | Compatible | Pure middleware, no IL rewriting |
| ✅ **OpenTelemetry instrumentation** | Compatible | DiagnosticListener subscription, no IL rewriting |
| ✅ **Npgsql / MySqlConnector / Microsoft.Data.SqlClient** | Compatible | Native ADO.NET drivers |

### Current Limitations

- **Oracle driver** is loaded via plugin — place `OracleScannerPlugin.dll` into the `scanner-plugins/` directory
- `ModelContextProtocol` and `Neo4j.Driver` may be constrained under strict AOT publishing — to be verified in future releases
- Active AOT compilation (`dotnet publish -aot`) has not been executed yet — the codebase is currently at a "structurally ready" state

---

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/) (optional, for Neo4j or containerized deployment)
- Neo4j 5.x (`neo4j:5` Docker image)
- LLM API Key (chat/completion model, OpenAI-compatible endpoint)
- Embedding API Key (independent from LLM, can reuse the same key by default)

### Using Docker Compose (Recommended)

```bash
# From project root:
docker compose up -d
```

This starts Neo4j and the API. The API is available at `http://localhost:5000`.

> Windows: You can also run `scripts/run-prod.ps1`
>
> Linux/macOS: You can also run `scripts/run-prod.sh`

### Running Manually

```bash
# 1. Start Neo4j
docker run -d --name ontology-neo4j -p 7687:7687 -e NEO4J_AUTH=neo4j/password neo4j:5

# 2. Copy environment file
cp .env.example .env
# Edit .env, fill in your LLM and Embedding API Keys

# 3. Run the API
dotnet run --project src/OntologyPlatform
```

The API will be available at `http://localhost:5000`.

### Compiled Deployment (Production)

```bash
# 1. Publish the project
dotnet publish src/OntologyPlatform -c Release -o ./publish

# 2. Edit the configuration file
#    Copy appsettings.json to ./publish and modify as needed:
```

Core configuration in `appsettings.json` (under the `Ontology` section):

```json
{
  "Ontology": {
    "Neo4j": {
      "Uri": "bolt://localhost:7687",
      "Username": "neo4j",
      "Password": "your-password"
    },
    "Llm": {
      "ApiKey": "sk-your-chat-key",
      "Endpoint": "https://api.openai.com/v1",
      "Model": "gpt-4o"
    },
    "Embedding": {
      "ApiKey": "sk-your-embedding-key",
      "Endpoint": "https://api.openai.com/v1",
      "Model": "text-embedding-3-small"
    },
    "Audit": {
      "StoragePath": "./audit_logs"
    }
  },
  "PathBase": "/ontology",
  "Jwt": {
    "Secret": "CHANGE_ME_TO_A_SECURE_KEY_AT_LEAST_32_CHARS_LONG"
  },
  "ApiKeys": []
}
```

```bash
# 3. Run the published binary
cd ./publish
# Linux / macOS
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://0.0.0.0:5000 ASPNETCORE_PATHBASE=/ontology ./OntologyPlatform.Api

# Windows (PowerShell)
$env:ASPNETCORE_ENVIRONMENT="Production"
$env:ASPNETCORE_URLS="http://0.0.0.0:5000"
.\OntologyPlatform.Api.exe
```

Environment variables override `appsettings.json` (higher priority):

```bash
# Linux / macOS
export Neo4j__Password="your-password"
export Llm__ApiKey="sk-..."
export Embedding__ApiKey="sk-..."
export PathBase="/ontology"
export ASPNETCORE_ENVIRONMENT=Production
./OntologyPlatform.Api

# Windows (PowerShell)
$env:Neo4j__Password="your-password"
$env:Llm__ApiKey="sk-..."
$env:Embedding__ApiKey="sk-..."
$env:PathBase="/ontology"
$env:ASPNETCORE_ENVIRONMENT="Production"
.\OntologyPlatform.Api.exe
```

### Development Mode

```bash
# Auto-detects Neo4j and starts the API (Windows)
scripts/run-dev.ps1

# Or Linux/macOS
scripts/run-dev.sh
```

Environment variables (see `.env.example`):

```bash
# Neo4j
Neo4j__Uri=bolt://localhost:7687
Neo4j__Username=neo4j
Neo4j__Password=password

# LLM (Chat/Completion)
Llm__ApiKey=sk-...          # Required
Llm__Endpoint=https://api.openai.com/v1
Llm__Model=gpt-4o

# Embedding (independent from LLM)
Embedding__ApiKey=sk-...    # Required (can differ from Llm)
Embedding__Endpoint=https://api.openai.com/v1
Embedding__Model=text-embedding-3-small

# Audit log storage path
Audit__StoragePath=./audit_logs
```

---

## Configuration

All settings are under the `Ontology` section in `appsettings.json`. Override via environment variables (using `__` as separator):

| Section | Key Settings |
|---------|-------------|
| `Neo4j` | Graph DB connection |
| `Llm` | Chat/completion LLM API endpoint, API key, model |
| `Embedding` | Embedding model API endpoint, API key, model (independent from Llm) |
| `Audit` | Audit log storage path and format |
| `Ontology` | Confidence threshold, drift interval, callback retries |
| `DataSources` | Datasource list and plugin directory |
| `Callbacks` | Callback target configuration |
| `McpEvents` | Event bus parameters |
| `Prompts` | Prompt template directory |
| `ModelRouter` | Task-to-model mapping |
| `SemanticCache` | Cache threshold and TTL |
| `ReasoningDepth` | fast/standard/deep profile parameters |

### DataSources Configuration

Built-in providers: `postgres`, `mysql`, `sqlserver`, `mongodb`, `sqlite`. Custom scanners can be loaded via the plugin directory.

```json
{
  "Ontology": {
    "DataSources": {
      "Sources": [
        {
          "Name": "Production Orders DB",
          "Provider": "postgres",
          "ConnectionString": "Host=10.0.0.1;Port=5432;Database=orders;Username=ro;Password=...",
          "Schema": "public",
          "ScanViews": true,
          "ScanProcedures": false,
          "IncludeTables": ["orders", "order_items", "users"],
          "ExcludeTables": ["temp_*", "audit_*"],
          "DriftScanEnabled": true,
          "CustomFilters": "created_at > '2024-01-01'",
          "CustomQueries": {
            "monthly_active_users": "SELECT id, name, email FROM users WHERE last_login > NOW() - INTERVAL '30 days'"
          }
        }
      ],
      "PluginDirectory": "./scanner-plugins"
    }
  }
}
```

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `Name` | string | — | Datasource name |
| `Provider` | string | — | Scanner type: `postgres`/`mysql`/`sqlserver`/`mongodb`/`sqlite` or plugin provider name |
| `ConnectionString` | string | — | Database connection string |
| `Schema` | string? | `null` | Scope scanning to a specific schema (e.g. `public`/`dbo`) |
| `IncludeTables` | string[]? | `null` | Only scan matching table names (substring match) |
| `ExcludeTables` | string[]? | `null` | Exclude matching tables (`*` wildcards supported) |
| `ScanViews` | bool | `false` | Whether to scan views |
| `ScanProcedures` | bool | `false` | Whether to scan stored procedures / functions |
| `DriftScanEnabled` | bool | `true` | Whether to participate in periodic drift checks |
| `CustomFilters` | string? | `null` | Custom SQL WHERE filter |
| `CustomQueries` | object? | `null` | Custom SQL queries; key=name, value=SQL; results treated as table schemas |
| `PluginDirectory` | string | `"./scanner-plugins"` | Plugin DLL directory (see plugin mechanism below) |

#### Common Connection String Examples

| Database | Provider | Connection String |
|----------|----------|-----------------|
| PostgreSQL | `postgres` | `Host=10.0.0.1;Port=5432;Database=myapp;Username=user;Password=pass;Pooling=true` |
| MySQL | `mysql` | `Server=10.0.0.1;Port=3306;Database=myapp;User=user;Password=pass;Pooling=true;AllowUserVariables=True` |
| SQL Server | `sqlserver` | `Server=10.0.0.1,1433;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True;Pooling=true` |
| MongoDB | `mongodb` | `mongodb://user:pass@10.0.0.1:27017/myapp?authSource=admin` |
| SQLite | `sqlite` | `Data Source=./data/app.db` |
| SQLite (in-memory) | `sqlite` | `Data Source=:memory:` |
| Oracle (via plugin) | `oracle` | `Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=10.0.0.1)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));User Id=user;Password=pass;` |

Datasources can also be managed dynamically via API (see [Datasources API](docs/api/datasources.md)).

### Plugin System (PluginDirectory)

`PluginDirectory` holds **custom scanner plugin DLLs**, not database drivers.

**Driver vs Plugin:** The built-in `postgres` / `mysql` / `sqlserver` / `mongodb` / `sqlite` scanners already have their ADO.NET drivers referenced directly in the main project. The plugin directory is only needed to extend support for **database types not built into the platform** (e.g. Oracle, DB2, SAP HANA).

Plugins must implement the `IScannerPlugin` interface:

```csharp
public interface IScannerPlugin
{
    string ProviderName { get; }   // Registration key, e.g. "oracle"
    ISchemaScanner CreateScanner(); // Factory method
}
```

Reference implementation — `src/OracleScannerPlugin/`:

```
OracleScannerPlugin/
├── OracleScannerPlugin.cs        # IScannerPlugin impl, ProviderName = "oracle"
├── OracleSchemaScanner.cs        # Extends AdoSchemaScannerBase, overrides Oracle SQL
└── OracleScannerPlugin.csproj    # NuGet: Oracle.ManagedDataAccess
```

**How to create a custom plugin:**

1. Create a .NET class library project with the same `TargetFramework` as the main project (net10.0)
2. Add a `ProjectReference` to `OntologyPlatform.Api.csproj` (to access `IScannerPlugin` and `AdoSchemaScannerBase`)
3. Add the ADO.NET driver NuGet package for your database (e.g. `Oracle.ManagedDataAccess`, `IBM.Data.DB2`)
4. Implement `IScannerPlugin` → return `ProviderName` (e.g. `"oracle"`) and a `CreateScanner()` factory
5. Extend `AdoSchemaScannerBase` and override the following methods with database-specific SQL:
   - `LoadTablesAsync` → list tables (e.g. Oracle's `all_tables`)
   - `LoadColumnsAsync` → column metadata (`all_tab_columns`)
   - `LoadForeignKeysAsync` → foreign keys (`all_constraints`)
   - `DefaultSchema()` → default schema name
   - `CreateConnection()` → return a `DbConnection` instance
6. Build and copy the output DLL (along with its driver dependencies) to `PluginDirectory`
7. Plugins are loaded automatically at startup; or reload at runtime via `POST /api/datasources/plugins/reload` without restart

JWT, API Key and PathBase are at the root level:

```json
{
  "Jwt": {
    "Secret": "CHANGE_ME_TO_A_SECURE_KEY_AT_LEAST_32_CHARS_LONG",
    "Issuer": "OntologyPlatform",
    "Audience": "OntologyPlatform"
  },
  "ApiKeys": ["key1", "key2"],
  "PathBase": "/ontology"
}
```

---

## API Overview

| Group | Endpoint | Description |
|-------|----------|-------------|
| Auth | `POST /api/auth/login` | Get JWT Token |
| Ontology | `GET/POST /api/entity-types` | Entity type CRUD |
| Ontology | `GET/POST /api/relationships` | Relationship CRUD |
| Ontology | `GET/POST /api/rules` | Business rule CRUD + recommendations |
| Ontology | `GET/POST /api/instances/{type}` | Entity instance CRUD |
| Ontology | `GET/POST /api/actions` | Business action CRUD |
| Reasoning | `POST /api/reason` | Non-streaming reasoning |
| Reasoning | `GET /api/reason/stream` | Streaming reasoning (SSE) |
| Datasources | `GET/POST /api/datasources` | Datasource management |
| Datasources | `POST /api/datasources/{id}/scan` | Scan & suggest ontology |
| Datasources | `POST /api/datasources/{id}/drift` | Drift detection |
| Callbacks | `GET/POST /api/callbacks` | Callback target management |
| Feedback | `POST /api/feedback` | Decision execution feedback |
| Audit | `GET /api/audit/{id}` | Query audit records |
| Versions | `GET/POST /api/versions` | Version snapshot management |
| Export | `GET /api/export/*` | Data export |
| Import | `POST /api/import/*` | Data import |
| Health | `GET /api/health` | System health (public) |
| Metrics | `GET /metrics` | Prometheus metrics (public) |
| MCP | `GET/POST /mcp` | MCP SSE / Streamable HTTP endpoint |
| Swagger | `/swagger` | Interactive API docs (development) |

> See [docs/api/](docs/api/README.md) for detailed API reference.

---

## MCP Integration

Ontology Platform includes a built-in MCP (Model Context Protocol) Server (SDK 2.0) for direct integration with AI agents (Claude, Cursor, etc.).

**Transport Protocols:**
- **SSE (Server-Sent Events)** — Standard push channel
- **Streamable HTTP** — Stateless HTTP transport with JSON-RPC batch support

**Endpoints:**
- `GET /mcp` — SSE endpoint / Streamable HTTP endpoint (unified entry)
- `POST /mcp` — Send JSON-RPC messages (Streamable HTTP mode)

**Available Tools (16 total):**

| Tool | Description |
|------|-------------|
| `ontology_get_entities` | List entity types (supports search filter) |
| `ontology_get_entity` | Get entity type details (attributes, relationships, rules) |
| `ontology_get_relationships` | List relationship types (supports search filter) |
| `ontology_get_rules` | List business rules (filterable by entity type) |
| `ontology_get_instances` | List instances of a given entity type |
| `ontology_get_instance` | Get a single instance by type and ID |
| `ontology_reason` | Execute reasoning (depth, cache, live queries, template) |
| `ontology_validate` | Validate a proposed decision against business rules |
| `ontology_explain` | Retrieve full audit trail for a previous decision |
| `ontology_search` | Semantic search over entities and relationships |
| `ontology_inspect_drift` | Inspect datasource drift status |
| `ontology_version_diff` | Compute diff between two version snapshots |
| `ontology_batch_reason` | Batch reasoning with bounded parallelism and confidence rollup |
| `ontology_subscribe` | Subscribe to platform domain events |
| `ontology_poll_events` | Poll pending events for a subscription |
| `ontology_trace` | Reconstruct the causal chain for a previous decision |

All tools require authentication (JWT or API Key).

---

## Running Tests

```bash
# Run all tests
dotnet test

# Run a specific test class
dotnet test --filter "FullyQualifiedName~ExportServiceTests"
```

Tests use xUnit + NSubstitute:
- **E2E Integration Tests** (34): Cover the complete API surface
- **Unit Tests** (15): ExportService, ImportService, RuleRecommendationService, ExceptionMiddleware, ApiKeyAuthenticationHandler

---

## Project Structure

```
ontology/
├── src/
│   ├── OntologyPlatform/            # Main project (AOT-ready)
│   │   ├── AppJsonSerializerContext.cs  # STJ source-gen context (85+ registrations)
│   │   ├── MCP/                     # MCP Server transport & service
│   │   ├── Models/                  # Domain models
│   │   │   ├── McpTools/            # MCP tool definitions
│   │   │   └── ...
│   │   ├── Prompts/                 # LLM prompt templates (JSON)
│   │   ├── Repositories/            # Neo4j data access
│   │   ├── SchemaScanner/           # DB scanners (4 built-in + plugins)
│   │   ├── Services/                # Core business logic
│   │   │   ├── Auth/                # Auth (JWT + API Key)
│   │   │   ├── Caching/             # Semantic cache
│   │   │   ├── Callback/            # HTTP callback dispatch
│   │   │   ├── ContextRetrieval/    # Reasoning context retrieval
│   │   │   ├── Events/              # Domain event bus
│   │   │   ├── Export/              # Data export
│   │   │   ├── Health/              # Health checks
│   │   │   ├── Import/              # Data import
│   │   │   ├── LLM/                 # LLM client + model routing
│   │   │   ├── Middleware/          # Exception middleware
│   │   │   ├── Prompts/             # Prompt template service
│   │   │   ├── Reasoning/           # Reasoning engine
│   │   │   ├── Recommendation/      # Rule recommendation
│   │   │   ├── SemiAutoBuilder/     # Semi-automatic builder
│   │   │   ├── Trace/               # OpenTelemetry tracing
│   │   │   ├── Versioning/          # Version management
│   │   │   ├── AuditService.cs
│   │   │   ├── ConsistencyChecker.cs
│   │   │   ├── MetricsRegistry.cs   # Prometheus metrics
│   │   │   ├── Neo4jService.cs
│   │   │   ├── NotificationService.cs
│   │   │   └── VersionService.cs
│   │   ├── wwwroot/                 # Frontend SPA
│   │   │   ├── css/
│   │   │   ├── js/
│   │   │   └── index.html
│   │   ├── Configuration.cs         # Typed configuration
│   │   ├── Program.cs               # Application entry point
│   │   └── appsettings.json         # Configuration file
│   └── OracleScannerPlugin/         # Oracle scanner plugin project
├── tests/
│   └── OntologyPlatform.Tests/
├── docs/                           # Detailed documentation
│   ├── api/                        # API reference
│   ├── architecture.md
│   ├── deployment.md
│   └── runbook.md
├── scripts/                        # Run scripts
│   ├── run-dev.ps1 / .sh
│   └── run-prod.ps1 / .sh
├── Dockerfile                       # Multi-stage build
├── docker-compose.yml               # Container orchestration
├── .env.example                     # Environment template
└── OntologyPlatform.slnx            # Solution file
```

---

## Documentation

| Document | Description |
|----------|-------------|
| [Architecture](docs/architecture.md) | System architecture & data flow |
| [Deployment Guide](docs/deployment.md) | Production deployment |
| [Operations Runbook](docs/runbook.md) | Operations & troubleshooting |
| [API Reference](docs/api/README.md) | Complete REST API documentation |
| [中文版](README.md) | Chinese version |
