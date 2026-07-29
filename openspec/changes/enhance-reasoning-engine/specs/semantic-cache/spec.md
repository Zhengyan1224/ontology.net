## ADDED Requirements

### Requirement: Semantic cache persistence
The system SHALL cache reasoning results in Neo4j using vector embeddings for similarity-based lookup.

#### Scenario: Cache hit returns cached result
- **WHEN** a question is semantically similar (cosine similarity ≥ 0.95) to a cached question and the cache entry has not expired
- **THEN** `SemanticCacheService.TryGet(question)` returns the cached `DecisionResult` without calling the LLM

#### Scenario: Cache miss calls LLM
- **WHEN** no semantically similar entry is found or the entry has expired
- **THEN** `TryGet` returns null and the reasoning pipeline proceeds to the LLM

#### Scenario: Cache write after reasoning
- **WHEN** a reasoning call completes (miss or bypass)
- **THEN** the result is stored as a `CacheEntry` in Neo4j with embedding, response JSON, and TTL

### Requirement: Cache bypass
Callers SHALL be able to bypass the cache by passing `cache_bypass: true` in the request body.

#### Scenario: Bypass ignores cache
- **WHEN** `cache_bypass: true` is set
- **THEN** the cache is not read, and the LLM is always called; the result is still written to the cache afterwards

### Requirement: Cache TTL
Each cache entry SHALL have a configurable TTL (default 24 hours). Expired entries SHALL be ignored on read and cleaned up by a background worker.

#### Scenario: Expired entry skipped
- **WHEN** an entry's `created_at + ttl_hours` is in the past
- **THEN** `TryGet` treats it as a miss and the background cleaner removes it
