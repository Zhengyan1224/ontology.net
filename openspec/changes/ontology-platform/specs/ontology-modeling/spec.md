## ADDED Requirements

### Requirement: Entity type management
The system SHALL allow users to define entity types (e.g., Order, Customer, Product) with name, natural language description, and property definitions. Entity types SHALL be stored as labeled nodes in Neo4j.

#### Scenario: Create entity type
- **WHEN** user defines an entity type with name "Order" and description "A customer purchase order"
- **THEN** the system stores an EntityType node in Neo4j with name "Order" and description "A customer purchase order"

#### Scenario: Edit entity type
- **WHEN** user modifies the description of entity type "Order"
- **THEN** the system updates the description in Neo4j and creates a version diff record

#### Scenario: Delete entity type with dependencies
- **WHEN** user attempts to delete entity type "Order" that has associated rules and instances
- **THEN** the system displays impact analysis (number of rules, relationships, instances affected) and blocks deletion until confirmed

### Requirement: Relationship type management
The system SHALL allow users to define relationship types between entity types (e.g., Order -[:placed_by]-> Customer). Relationship types SHALL include source entity, target entity, name, and natural language description.

#### Scenario: Create relationship type
- **WHEN** user defines a relationship "placed_by" from "Order" to "Customer"
- **THEN** the system stores the relationship as an edge definition in Neo4j with source, target, name, and description

#### Scenario: Validate relationship source/target
- **WHEN** user attempts to create a relationship referencing a non-existent entity type
- **THEN** the system rejects the operation with an error message

### Requirement: Attribute management
The system SHALL allow users to define attributes on entity types (name, data type, optional description). Attribute definitions SHALL be stored as properties on entity type nodes in Neo4j.

#### Scenario: Add attribute to entity type
- **WHEN** user adds attribute "amount" of type "decimal" to entity type "Order"
- **THEN** the system stores the attribute on the Order entity type node in Neo4j

#### Scenario: Detect conflicting attribute types
- **WHEN** the same attribute name exists on two different entity types with different data types
- **THEN** the consistency check flags a warning in the notification panel

### Requirement: Graph visualization browser
The system SHALL provide a visual graph browser that displays entity types and their relationships as an interactive graph. Users SHALL be able to click nodes to view details.

#### Scenario: View ontology graph
- **WHEN** user opens the ontology browser
- **THEN** the system renders entity type nodes and relationship edges as an interactive graph

### Requirement: Version management
The system SHALL support Git-style version management for the ontology model. Each version SHALL be a snapshot stored in Neo4j. Diffs between versions SHALL record ADD/MODIFY/DEPRECATE operations. Rollback SHALL restore from a previous snapshot.

#### Scenario: Create version snapshot
- **WHEN** user publishes a new version of the ontology
- **THEN** the system stores a complete snapshot of all entity types, relationships, attributes, and rules in Neo4j with a version tag and timestamp

#### Scenario: Rollback to previous version
- **WHEN** user requests rollback to version v2 from v4
- **THEN** the system restores ontology model from the v2 snapshot, preserving v4 as a historical version
