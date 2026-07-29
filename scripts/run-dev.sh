#!/usr/bin/env bash
if ! docker ps --filter "name=ontology-neo4j" --format "{{.Names}}" | grep -q .; then
  echo "Starting Neo4j..."
  docker run -d --name ontology-neo4j -p 7687:7687 -e NEO4J_AUTH=neo4j/password neo4j:5
fi
echo "Starting API..."
dotnet run --project src/OntologyPlatform
