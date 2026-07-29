# Start Neo4j via Docker if available, then run the API in development mode
$neo4jRunning = docker ps --filter "name=ontology-neo4j" --format "{{.Names}}" 2>$null
if (-not $neo4jRunning) {
    Write-Host "Starting Neo4j..."
    docker run -d --name ontology-neo4j -p 7687:7687 -e NEO4J_AUTH=neo4j/password neo4j:5
}
Write-Host "Starting API..."
dotnet run --project src/OntologyPlatform
