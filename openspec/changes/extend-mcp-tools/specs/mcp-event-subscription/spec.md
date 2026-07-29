## ADDED Requirements

### Requirement: ontology.subscribe tool
The MCP Server SHALL expose an `ontology.subscribe` tool that registers a subscription to platform domain events and returns a `subscription_id` plus the set of `event_types` the agent will receive.

#### Scenario: Subscribe to decision-completed events
- **WHEN** agent calls ontology.subscribe({ event_types: ["decision.completed"] })
- **THEN** returns { subscription_id, event_types, expires_at } where expires_at is `now + McpEvents.SubscriptionTtlHours` (default 24)

#### Scenario: Subscribe to all event types
- **WHEN** agent calls ontology.subscribe({ event_types: ["*"] })
- **THEN** returns a subscription that receives every event type defined by the platform

#### Scenario: Invalid event type is rejected
- **WHEN** agent calls ontology.subscribe({ event_types: ["unknown.event"] })
- **THEN** returns an error with code "INVALID_ARGUMENT" and a message listing the valid event types

### Requirement: Domain event delivery via MCP notifications
Subscribed events SHALL be delivered as MCP `notifications/message` payloads containing `{ subscription_id, event_type, payload, event_id }`. Ordering within a subscription SHALL be per-event_id sequence.

#### Scenario: Decision-completed event is delivered
- **WHEN** ReasoningService publishes a `decision.completed` event after a successful ontology.reason call
- **THEN** the connected subscriber receives a notification whose payload matches the DecisionResult

#### Scenario: Drift event is delivered
- **WHEN** DriftDetectionWorker publishes a `drift.detected` event
- **THEN** all subscribers with `drift.detected` or `*` in their event_types receive the notification with the drift summary as payload

### Requirement: Domain event bus is in-process and non-persistent
The `DomainEventBus` SHALL be an in-process channel. Events SHALL NOT be persisted to disk or Neo4j. Subscriptions SHALL lapse on process restart.

#### Scenario: No persistence guarantee
- **WHEN** the platform process restarts
- **THEN** previously registered subscription_ids are no longer valid and subsequent events are delivered only to subscriptions created after the restart

### Requirement: Publication is decoupled from subscribers
Publishers SHALL NOT block waiting for subscribers. A `DomainEventBus.Publish` call SHALL return immediately regardless of subscriber count (including zero).

#### Scenario: Publish with no subscribers is a no-op
- **WHEN** ReasoningService publishes a `decision.completed` event and no subscription matches
- **THEN** the publish completes within 1 ms and no errors are raised

### Requirement: Polling fallback availability
If the installed MCP SDK does not support server-initiated notifications, the system SHALL expose an `ontology.poll_events` tool that returns events for a subscription_id since a given `last_event_id`.

#### Scenario: Poll returns events in order
- **WHEN** agent calls ontology.poll_events({ subscription_id, last_event_id: "evt-5" })
- **THEN** returns events with event_id greater than "evt-5", ordered ascending; if none, returns an empty array

#### Scenario: Poll with unknown subscription_id
- **WHEN** agent calls ontology.poll_events({ subscription_id: "unknown", last_event_id: null })
- **THEN** returns an error with code "NOT_FOUND"
