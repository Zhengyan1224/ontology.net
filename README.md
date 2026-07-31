# Ontology Platform — 本体智能平台

中文 | [English](README.en.md)

> **本体智能平台** — 基于属性图 + 自然语言定义的轻量级语义模型，以 LLM 作为推理引擎，支持从数据库 Schema 半自动构建本体，并提供 MCP Server 供 AI Agent 集成。

---

## 目录

- [概述](#概述)
- [核心特性](#核心特性)
- [技术栈](#技术栈)
- [快速开始](#快速开始)
  - [前置要求](#前置要求)
  - [使用 Docker Compose（推荐）](#使用-docker-compose推荐)
  - [手动运行](#手动运行)
  - [开发模式](#开发模式)
- [配置说明](#配置说明)
- [API 概览](#api-概览)
- [MCP 集成](#mcp-集成)
- [运行测试](#运行测试)
- [项目结构](#项目结构)
- [文档](#文档)

---

## 概述

Ontology Platform 是一个本体智能平台，核心思路是：

- **轻量语义模型** — 不使用 OWL/RDF/SHACL，而是用 **属性图（Neo4j）+ 自然语言定义** 来表达实体、关系、规则和动作
- **LLM-as-Reasoner** — 用大语言模型作为推理引擎，支持 3 维置信度评估（推理 × 规则支撑 × 数据新鲜度）
- **半自动构建** — 从 PostgreSQL / MySQL / SQL Server / Oracle / MongoDB 扫描 Schema，自动建议实体和关系
- **决策 + 回调输出** — 平台产出决策结论，通过 HTTP 回调 + 反馈端点由业务系统执行
- **MCP Server** — 提供 16 个工具的 Model Context Protocol 服务，供 AI Agent 直接集成

---

## 核心特性

| 特性 | 说明 |
|------|------|
| **本体管理** | 实体类型、实体实例、关系、业务规则、业务动作的 CRUD |
| **LLM 推理** | 流式 `/api/reason/stream` 和非流式 `/api/reason`，支持深度配置 |
| **3 维置信度** | reasoning × rule-support × data-freshness |
| **数据库扫描** | 支持 PostgreSQL、MySQL、SQL Server、MongoDB（内置）；Oracle（插件） |
| **自定义查询** | 每个数据源可配置自定义查询、视图/过程扫描 |
| **插件系统** | 可加载外部扫描器插件（`ISchemaScanner`） |
| **漂移检测** | 后台定时任务，自动比对数据库 Schema 与本体差异 |
| **语义缓存** | 基于余弦相似度的缓存，减少重复推理调用 |
| **模型路由** | 按任务类型和深度自动选择 LLM 模型 |
| **MCP Server** | SSE + Streamable HTTP 双协议，16 个工具自动注册（SDK 2.0） |
| **流式推理** | Server-Sent Events 实时输出推理过程 |
| **回调机制** | 决策后通过 HTTP 回调通知业务系统，支持反馈闭环 |
| **审计日志** | 独立 JSONL 日志，记录所有推理决策 |
| **版本管理** | Git 风格快照 + 回滚 |
| **导出/导入** | 实体类型、实体、关系、规则的 JSON 导出导入 |
| **规则推荐** | 基于 LLM 的规则自动建议 |
| **认证** | JWT + API Key 双机制 |
| **可观测性** | Serilog JSON 日志、Prometheus 指标、OpenTelemetry 链路追踪、健康检查 |
| **Swagger** | `/swagger` 交互式 API 文档（开发环境） |
| **前端 SPA** | 纯 HTML/CSS/JS 控制面板 |

---

## 技术栈

| 层 | 技术 |
|----|------|
| 运行时 | .NET 10 |
| 图数据库 | Neo4j 5.x（Cypher） |
| 大语言模型 | OpenAI 兼容 API（GPT-4o / o1-mini 等） |
| 前端 | 纯 HTML + CSS + JS（无构建工具链） |
| 序列化 | System.Text.Json（SnakeCaseLower） |
| 认证 | JWT Bearer + X-Api-Key PolicyScheme |
| 可观测性 | Serilog + Prometheus + OpenTelemetry |
| MCP SDK | ModelContextProtocol.AspNetCore 2.0 |
| 文档 | Microsoft.AspNetCore.OpenApi |
| 测试 | xUnit + NSubstitute + Microsoft.AspNetCore.Mvc.Testing |
| 容器化 | Docker + Docker Compose |

---

## AOT 兼容性

本体平台已进行 AOT（Ahead-of-Time）编译适配，代码层面已就绪。以下说明当前状态和注意事项。

### 设计原则

| 原则 | 说明 |
|------|------|
| **源生成序列化** | 所有 `System.Text.Json` 序列化通过 `AppJsonSerializerContext` 源生成，配置 `SnakeCaseLower` 命名策略，拒绝运行时反射 |
| **无匿名类型** | 所有 API 响应和内部数据结构使用命名类型或 `JsonObject`，避免 `new { }` 运行时序列化 |
| **纯中间件可观测性** | Prometheus 和 OpenTelemetry 使用中间件/监听器模式，无 IL 重写 |
| **数据库驱动隔离** | AOT 不兼容的包（Oracle）隔离到独立插件项目，不阻塞主项目构建 |

### 序列化架构

```
AppJsonSerializerContext  (85+ [JsonSerializable] 注册)
  ├── 所有 API 响应模型 (HealthCheckResponse, LoginResponse, ...)
  ├── SSE 事件模型 (SseTokenEvent, SseMetaEvent, SseErrorEvent, SseDoneEvent)
  ├── MCP 通信模型 (McpError, CallbackPayload, ...)
  ├── 推理/决策模型 (ReasoningResult, ActionResult, FeedbackResponse, ...)
  └── LLM 通信模型 (ChatRequest, ChatResponse, EmbeddingRequest, ...)

HttpJsonOptions.TypeInfoResolver = AppJsonSerializerContext.Default
```

### 包兼容性

| 包 | 状态 | 说明 |
|-----|--------|------|
| ✅ **Microsoft.AspNetCore.OpenApi** | 兼容 | 替代 Swashbuckle，元数据生成无反射 |
| ✅ **System.Text.Json 源生成** | 兼容 | 85+ `[JsonSerializable]`，零运行时反射 |
| ❌ **Oracle.ManagedDataAccess** | 插件隔离 | 目标 .NET Framework，已移至 `OracleScannerPlugin/` |
| ⚠️ **ModelContextProtocol** | 预览版 | 动态 JSON-RPC，AOT 需验证 |
| ⚠️ **Neo4j.Driver** | 需验证 | 依赖 Newtonsoft.Json |
| ✅ **prometheus-net.AspNetCore** | 兼容 | 纯中间件，无 IL 重写 |
| ✅ **OpenTelemetry 检测包** | 兼容 | DiagnosticListener 订阅，无 IL 重写 |
| ✅ **Npgsql / MySqlConnector / Microsoft.Data.SqlClient** | 兼容 | ADO.NET 原生驱动 |

### 当前限制

- **Oracle 驱动**通过插件加载，需将 `OracleScannerPlugin.dll` 放入 `scanner-plugins/` 目录
- `ModelContextProtocol` 和 `Neo4j.Driver` 在严格 AOT 发布时可能受限，待后续版本验证
- 主动 AOT 编译 (`dotnet publish -aot`) 尚未执行，当前为代码层面就绪状态

---

## 快速开始

### 前置要求

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/)（可选，用于运行 Neo4j 或容器化部署）
- Neo4j 5.x（Docker 镜像 `neo4j:5`）
- LLM API Key（对话/补全模型，OpenAI 兼容端点）
- Embedding API Key（可独立于 LLM 配置，默认可复用同一密钥）

### 使用 Docker Compose（推荐）

```bash
# 克隆仓库后，在根目录执行：
docker compose up -d
```

这将启动 Neo4j 和 API 服务。API 运行在 `http://localhost:5000`。

> Windows：也可直接运行脚本 `scripts/run-prod.ps1`
>
> Linux/macOS：也可直接运行脚本 `scripts/run-prod.sh`

### 手动运行

```bash
# 1. 启动 Neo4j
docker run -d --name ontology-neo4j -p 7687:7687 -e NEO4J_AUTH=neo4j/password neo4j:5

# 2. 复制环境变量文件
cp .env.example .env
# 编辑 .env，填入 LLM 和 Embedding 的 API Key

# 3. 运行 API
dotnet run --project src/OntologyPlatform
```

API 将在 `http://localhost:5000` 启动。

### 编译部署（生产环境）

```bash
# 1. 发布项目
dotnet publish src/OntologyPlatform -c Release -o ./publish

# 2. 编辑配置文件
#    复制 appsettings.json 到 ./publish，按需修改：
```

配置文件 `appsettings.json` 的核心配置如下（位于 `Ontology` 节下）：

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
# 3. 运行
cd ./publish
# Linux / macOS
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://0.0.0.0:5000 ASPNETCORE_PATHBASE=/ontology ./OntologyPlatform.Api

# Windows (PowerShell)
$env:ASPNETCORE_ENVIRONMENT="Production"
$env:ASPNETCORE_URLS="http://0.0.0.0:5000"
.\OntologyPlatform.Api.exe
```

也可通过环境变量覆盖配置（优先级高于 `appsettings.json`）：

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

### 开发模式

```bash
# 自动检测 Neo4j 并启动 API（Windows）
scripts/run-dev.ps1

# 或 Linux/macOS
scripts/run-dev.sh
```

环境变量设置参考 `.env.example`：

```bash
# Neo4j
Neo4j__Uri=bolt://localhost:7687
Neo4j__Username=neo4j
Neo4j__Password=password

# LLM（对话/补全）
Llm__ApiKey=sk-...          # 必填
Llm__Endpoint=https://api.openai.com/v1
Llm__Model=gpt-4o

# Embedding（可独立于 LLM 配置）
Embedding__ApiKey=sk-...    # 必填（可与 Llm 不同）
Embedding__Endpoint=https://api.openai.com/v1
Embedding__Model=text-embedding-3-small

# 审计日志存储路径
Audit__StoragePath=./audit_logs
```

---

## 配置说明

所有配置集中在 `appsettings.json` 的 `Ontology` 节下，可通过环境变量覆盖（`__` 作为分隔符）：

| 节 | 关键配置 |
|----|---------|
| `Neo4j` | 图数据库连接信息 |
| `Llm` | 对话/补全 LLM 的 API 端点、Key、模型 |
| `Embedding` | Embedding 模型的 API 端点、Key、模型（可独立于 Llm 配置） |
| `Audit` | 审计日志存储路径和格式 |
| `Ontology` | 置信度阈值、漂移检查间隔、回调重试 |
| `DataSources` | 扫描的数据源列表和插件目录 |
| `Callbacks` | 回调目标配置 |
| `McpEvents` | 事件总线参数 |
| `Prompts` | 提示词模板目录 |
| `ModelRouter` | 任务到模型的映射 |
| `SemanticCache` | 缓存阈值和 TTL |
| `ReasoningDepth` | fast/standard/deep 各档位参数 |

### DataSources 配置详解

内置支持 `postgres`、`mysql`、`sqlserver`、`mongodb`、`sqlite` 五种扫描器，也可通过插件目录加载自定义扫描器。

```json
{
  "Ontology": {
    "DataSources": {
      "Sources": [
        {
          "Name": "生产订单库",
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
            "月活跃用户": "SELECT id, name, email FROM users WHERE last_login > NOW() - INTERVAL '30 days'"
          }
        }
      ],
      "PluginDirectory": "./scanner-plugins"
    }
  }
}
```

| 字段 | 类型 | 默认 | 说明 |
|------|------|------|------|
| `Name` | string | — | 数据源名称 |
| `Provider` | string | — | 扫描器类型：`postgres`/`mysql`/`sqlserver`/`mongodb`/`sqlite` 或插件注册名 |
| `ConnectionString` | string | — | 数据库连接串 |
| `Schema` | string? | `null` | 限定扫描的 schema（如 `public`/`dbo`） |
| `IncludeTables` | string[]? | `null` | 仅扫描匹配的表名（字符串包含匹配） |
| `ExcludeTables` | string[]? | `null` | 排除的表名（支持 `*` 通配符） |
| `ScanViews` | bool | `false` | 是否扫描视图 |
| `ScanProcedures` | bool | `false` | 是否扫描存储过程/函数 |
| `DriftScanEnabled` | bool | `true` | 是否参与定时漂移检测 |
| `CustomFilters` | string? | `null` | 自定义过滤条件（透传 SQL WHERE） |
| `CustomQueries` | object? | `null` | 自定义查询，key=查询名，value=SQL，结果作为表结构参与本体建议 |
| `PluginDirectory` | string | `"./scanner-plugins"` | 插件 DLL 存放目录（详见下文插件机制） |

#### 常见数据库连接串格式

| 数据库 | Provider | 连接串示例 |
|--------|----------|-----------|
| PostgreSQL | `postgres` | `Host=10.0.0.1;Port=5432;Database=myapp;Username=user;Password=pass;Pooling=true` |
| MySQL | `mysql` | `Server=10.0.0.1;Port=3306;Database=myapp;User=user;Password=pass;Pooling=true;AllowUserVariables=True` |
| SQL Server | `sqlserver` | `Server=10.0.0.1,1433;Database=myapp;User Id=sa;Password=pass;TrustServerCertificate=True;Pooling=true` |
| MongoDB | `mongodb` | `mongodb://user:pass@10.0.0.1:27017/myapp?authSource=admin` |
| SQLite | `sqlite` | `Data Source=./data/app.db` |
| SQLite（内存） | `sqlite` | `Data Source=:memory:` |
| Oracle（需插件） | `oracle` | `Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=10.0.0.1)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));User Id=user;Password=pass;` |

也可通过 API 动态管理数据源（详见 [Datasources API](docs/api/datasources.md)）。

### 插件机制（PluginDirectory）

`PluginDirectory` 存放的是**自定义扫描器插件 DLL**，不是数据库驱动。

**数据库驱动 vs 插件：** 内置的 `postgres` / `mysql` / `sqlserver` / `mongodb` / `sqlite` 五种扫描器的数据库驱动已直接引用在主项目中，无需额外配置。插件目录仅用于扩展**平台本身不内置**的数据库类型（如 Oracle、DB2、SAP HANA 等）。

插件的入口是实现 `IScannerPlugin` 接口：

```csharp
public interface IScannerPlugin
{
    string ProviderName { get; }   // 注册名称，如 "oracle"
    ISchemaScanner CreateScanner(); // 返回扫描器实例
}
```

以 `src/OracleScannerPlugin/` 为例，一个完整的插件项目结构：

```
OracleScannerPlugin/
├── OracleScannerPlugin.cs        # 实现 IScannerPlugin，ProviderName = "oracle"
├── OracleSchemaScanner.cs        # 继承 AdoSchemaScannerBase，覆盖 Oracle 专属 SQL
└── OracleScannerPlugin.csproj    # NuGet 引用 Oracle.ManagedDataAccess
```

**创建自定义插件的步骤：**

1. 新建 .NET 类库项目，`TargetFramework` 与主项目一致（net10.0）
2. 添加 `ProjectReference` 指向 `OntologyPlatform.Api.csproj`（获取 `IScannerPlugin` 和 `AdoSchemaScannerBase`）
3. 添加对应数据库的 ADO.NET 驱动 NuGet 包（如 `Oracle.ManagedDataAccess`、`IBM.Data.DB2`）
4. 实现 `IScannerPlugin` → 返回 `ProviderName`（如 `"oracle"`）和 `CreateScanner()` 工厂方法
5. 扫描器类继承 `AdoSchemaScannerBase`，覆盖下列方法编写对应数据库的 SQL：
   - `LoadTablesAsync` → 查询所有表（如 Oracle 的 `all_tables`）
   - `LoadColumnsAsync` → 查询列信息（如 `all_tab_columns`）
   - `LoadForeignKeysAsync` → 查询外键（如 `all_constraints`）
   - `DefaultSchema()` → 返回默认 schema 名称
   - `CreateConnection()` → 返回 `DbConnection` 实例
6. 编译后将输出 DLL（及其依赖的驱动 DLL）放入 `PluginDirectory`
7. 启动时自动加载；也可通过 `POST /api/datasources/plugins/reload` 热重载，无需重启

JWT、API Key 和 PathBase 配置在根级别：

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

### 默认账号

| 用户名 | 密码 | 说明 |
|--------|------|------|
| `admin` | `admin123` | 系统管理员，可在 Dashboard 点击右上角 `Logout` → `Login` 登录，登录后在 Profile 中修改密码 |

> 可在 `Services/Auth/UserStore.cs` 中修改默认凭据，或通过 `PUT /api/auth/password` 接口在线修改。

---

## API 概览

| 组 | 端点 | 说明 |
|----|------|------|
| 认证 | `POST /api/auth/login` | 获取 JWT Token |
| 本体 | `GET/POST /api/entity-types` | 实体类型 CRUD |
| 本体 | `GET/POST /api/relationships` | 关系 CRUD |
| 本体 | `GET/POST /api/rules` | 业务规则 CRUD，含规则推荐 |
| 本体 | `GET/POST /api/instances/{type}` | 实体实例 CRUD |
| 本体 | `GET/POST /api/actions` | 业务动作 CRUD |
| 推理 | `POST /api/reason` | 非流式推理 |
| 推理 | `GET /api/reason/stream` | 流式推理（SSE） |
| 数据源 | `GET/POST /api/datasources` | 数据源注册管理 |
| 数据源 | `POST /api/datasources/{id}/scan` | 扫描并建议本体 |
| 数据源 | `POST /api/datasources/{id}/drift` | 漂移检测 |
| 回调 | `GET/POST /api/callbacks` | 回调目标管理 |
| 反馈 | `POST /api/feedback` | 决策执行反馈 |
| 审计 | `GET /api/audit/{id}` | 查询审计记录 |
| 版本 | `GET/POST /api/versions` | 版本快照管理 |
| 导出 | `GET /api/export/*` | 数据导出 |
| 导入 | `POST /api/import/*` | 数据导入 |
| 健康 | `GET /api/health` | 系统健康检查（公开） |
| 指标 | `GET /metrics` | Prometheus 指标（公开） |
| MCP | `GET/POST /mcp` | MCP SSE / Streamable HTTP 端点 |
| Swagger | `/swagger` | 交互式 API 文档（开发环境） |

> 详细文档见 [docs/api/](docs/api/README.md)

---

## MCP 集成

Ontology Platform 内置 MCP（Model Context Protocol）Server（SDK 2.0），供 AI Agent（如 Claude、Cursor 等）直接集成。

**传输协议：**
- **SSE（Server-Sent Events）** — 标准推送通道
- **Streamable HTTP** — 无状态 HTTP 传输，支持 JSON-RPC 批处理

**端点：**
- `GET /mcp` — SSE 端点 / Streamable HTTP 端点（统一入口）
- `POST /mcp` — 发送 JSON-RPC 消息（Streamable HTTP 模式）

**可用工具（共 16 个）：**

| 工具 | 说明 |
|------|------|
| `ontology_get_entities` | 获取实体类型列表（支持搜索过滤） |
| `ontology_get_entity` | 获取单个实体类型详情（含属性、关系、规则） |
| `ontology_get_relationships` | 获取关系列表（支持搜索过滤） |
| `ontology_get_rules` | 获取业务规则列表（支持按实体类型过滤） |
| `ontology_get_instances` | 获取指定实体类型的实例列表 |
| `ontology_get_instance` | 获取单个实例详情 |
| `ontology_reason` | 执行推理（支持深度、缓存控制、实况查询、模板） |
| `ontology_validate` | 校验决策与业务规则的一致性 |
| `ontology_explain` | 查看历史决策的完整审计溯源 |
| `ontology_search` | 语义搜索实体和关系 |
| `ontology_inspect_drift` | 查看数据源差异检测报告 |
| `ontology_version_diff` | 计算两个版本快照的差异 |
| `ontology_batch_reason` | 批量推理（有界并发 + 置信度汇总） |
| `ontology_subscribe` | 订阅平台领域事件 |
| `ontology_poll_events` | 拉取订阅的待处理事件 |
| `ontology_trace` | 追踪历史决策的因果链 |

所有工具均需认证（JWT 或 API Key）。

---

## 运行测试

```bash
# 运行所有测试
dotnet test

# 运行特定测试类
dotnet test --filter "FullyQualifiedName~ExportServiceTests"
```

测试项目使用 xUnit + NSubstitute，包含：
- **E2E 集成测试**（34 个）：覆盖完整 API 端点
- **单元测试**（15 个）：ExportService、ImportService、RuleRecommendationService、ExceptionMiddleware、ApiKeyAuthenticationHandler

---

## 项目结构

```
ontology/
├── src/
│   ├── OntologyPlatform/            # 主项目（AOT 就绪）
│   │   ├── AppJsonSerializerContext.cs  # STJ 源生成上下文（85+ 注册）
│   │   ├── MCP/                     # MCP Server 传输与服务
│   │   ├── Models/                  # 领域模型
│   │   │   ├── McpTools/            # MCP 工具定义
│   │   │   └── ...
│   │   ├── Prompts/                 # LLM 提示词模板 JSON
│   │   ├── Repositories/            # Neo4j 数据访问
│   │   ├── SchemaScanner/           # 数据库扫描器（内置 4 种 + 插件）
│   │   ├── Services/                # 核心业务逻辑
│   │   │   ├── Auth/                # 认证（JWT + API Key）
│   │   │   ├── Caching/             # 语义缓存
│   │   │   ├── Callback/            # HTTP 回调调度
│   │   │   ├── ContextRetrieval/    # 推理上下文检索
│   │   │   ├── Events/              # 领域事件总线
│   │   │   ├── Export/              # 数据导出
│   │   │   ├── Health/              # 健康检查
│   │   │   ├── Import/              # 数据导入
│   │   │   ├── LLM/                 # LLM 客户端 + 模型路由
│   │   │   ├── Middleware/          # 异常处理中间件
│   │   │   ├── Prompts/             # 提示词模板服务
│   │   │   ├── Reasoning/           # 推理引擎
│   │   │   ├── Recommendation/      # 规则推荐
│   │   │   ├── SemiAutoBuilder/     # 半自动构建
│   │   │   ├── Trace/               # 链路追踪
│   │   │   ├── Versioning/          # 版本管理
│   │   │   ├── AuditService.cs
│   │   │   ├── ConsistencyChecker.cs
│   │   │   ├── MetricsRegistry.cs   # Prometheus 指标注册
│   │   │   ├── Neo4jService.cs
│   │   │   ├── NotificationService.cs
│   │   │   └── VersionService.cs
│   │   ├── wwwroot/                 # 前端 SPA
│   │   │   ├── css/
│   │   │   ├── js/
│   │   │   └── index.html
│   │   ├── Configuration.cs         # 强类型配置
│   │   ├── Program.cs               # 应用入口
│   │   └── appsettings.json         # 配置文件
│   └── OracleScannerPlugin/         # Oracle 扫描器插件项目
├── tests/
│   └── OntologyPlatform.Tests/
├── docs/                           # 详细文档
│   ├── api/                        # API 参考
│   ├── architecture.md
│   ├── deployment.md
│   └── runbook.md
├── scripts/                        # 运行脚本
│   ├── run-dev.ps1 / .sh
│   └── run-prod.ps1 / .sh
├── Dockerfile                       # 多阶段构建
├── docker-compose.yml               # 容器编排
├── .env.example                     # 环境变量模板
└── OntologyPlatform.slnx            # 解决方案文件
```

---

## 文档

| 文档 | 说明 |
|------|------|
| [架构设计](docs/architecture.md) | 系统架构与数据流 |
| [部署指南](docs/deployment.md) | 生产环境部署 |
| [运维手册](docs/runbook.md) | 操作与故障排查 |
| [API 参考](docs/api/README.md) | 完整 REST API 文档 |
| [英文版](README.en.md) | English version |
