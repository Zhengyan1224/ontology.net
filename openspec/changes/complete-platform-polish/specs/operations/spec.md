## ADDED Requirements

### Requirement: Docker Compose setup
The system SHALL ship with a `docker-compose.yml` for local development and production deployment.

#### Scenario: Compose file exists
- **WHEN** a developer runs `docker compose up`
- **THEN** the platform API and Neo4j SHALL start with default configuration

#### Scenario: Environment configuration
- **WHEN** a developer sets environment variables (e.g., `LLM__ApiKey`, `Neo4j__Password`)
- **THEN** the application SHALL override `appsettings.json` with the environment values

### Requirement: Dockerfile
The system SHALL include a `Dockerfile` for building the platform container image.

#### Scenario: Docker build succeeds
- **WHEN** a developer runs `docker build -t ontology-platform .`
- **THEN** the build SHALL produce a runnable image with the ASP.NET application

### Requirement: Development scripts
The system SHALL include scripts for common development tasks.

#### Scenario: Dev run script
- **WHEN** a developer runs `scripts/run-dev.ps1` (Windows) or `scripts/run-dev.sh` (Unix)
- **THEN** the script SHALL start Neo4j (via Docker if available) and the platform API in development mode

#### Scenario: Prod run script
- **WHEN** a developer runs `scripts/run-prod.ps1` or `scripts/run-prod.sh`
- **THEN** the script SHALL start the platform API in production mode (release build, production config)
