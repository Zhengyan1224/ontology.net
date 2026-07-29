## ADDED Requirements

### Requirement: Dockerfile
The project SHALL provide a `Dockerfile` at the repository root that builds and packages the platform as a container image.

#### Scenario: Multi-stage build
- **WHEN** `docker build .` is run
- **THEN** the SDK image builds the project and the runtime ASP.NET image runs the published output on port 5000

#### Scenario: Health check in Dockerfile
- **WHEN** the container is running
- **THEN** Docker health check runs `curl --fail http://localhost:5000/api/health || exit 1`

### Requirement: Docker Compose
The project SHALL provide a `docker-compose.yml` with `app` and `neo4j` services configured to work together.

#### Scenario: docker compose up
- **WHEN** `docker compose up` is run
- **THEN** Neo4j 5.x starts with APOC plugin enabled, and the app starts on port 5000 configured to connect to the Neo4j container

#### Scenario: Environment variable configuration
- **WHEN** the app container starts
- **THEN** Neo4j URI, credentials, and LLM API key are configurable via environment variables passed in docker-compose
