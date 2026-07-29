# Deployment Guide

## Prerequisites

- .NET 10 SDK
- Neo4j 5.x (Community or Enterprise)
- Docker (optional, for containerized deployment)
- LLM API key (OpenAI-compatible endpoint)

## Configuration

All settings are in `appsettings.json` under the `Ontology` section. Override via environment variables:

```bash
# Neo4j
export Neo4j__Uri="bolt://localhost:7687"
export Neo4j__Username="neo4j"
export Neo4j__Password="your-password"

# LLM
export Llm__ApiKey="sk-..."
export Llm__Endpoint="https://api.openai.com/v1"
export Llm__Model="gpt-4o"

# Storage
export Audit__StoragePath="/var/log/ontology/audit"
```

## Docker Compose (Recommended)

```bash
docker compose up -d
```

This starts Neo4j and the Ontology API. The API is available at `http://localhost:5000`.

## Manual Setup

```bash
# Start Neo4j (adjust as needed)
# Then:
dotnet run --project src/OntologyPlatform
```

## Production Considerations

- Set `ASPNETCORE_ENVIRONMENT=Production`
- Use a reverse proxy (nginx, Caddy) for TLS termination
- Configure `Kestrel__Endpoints__Http__Url` for the bind address
- Set up Neo4j backups
- Configure LLM rate limiting
- Enable structured JSON logging (default)
