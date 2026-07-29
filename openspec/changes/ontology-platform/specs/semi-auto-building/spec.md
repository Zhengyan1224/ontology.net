## ADDED Requirements

### Requirement: Database schema scanning
The system SHALL connect to configured business databases (MySQL, PostgreSQL, SQL Server) and scan their schemas to discover tables, columns, primary keys, and foreign key relationships. Schema information SHALL be stored temporarily for LLM analysis.

#### Scenario: Scan database schema
- **WHEN** user configures a database connection and triggers a scan
- **THEN** the system reads the INFORMATION_SCHEMA and returns a list of tables with columns and foreign key relationships

### Requirement: LLM-suggested entity types
Based on scanned database schema, the system SHALL use LLM to suggest candidate entity types. Each suggestion SHALL include name, description, and mapped source tables/columns.

#### Scenario: Generate entity type suggestions
- **WHEN** the system has scanned tables "orders", "order_items", "customers"
- **THEN** the LLM suggests entity types "Order" (mapped to orders table), "Customer" (mapped to customers table), "OrderItem" (mapped to order_items table)

### Requirement: LLM-suggested relationships
Based on scanned foreign keys and LLM analysis, the system SHALL suggest relationship types between suggested entity types.

#### Scenario: Generate relationship suggestions
- **WHEN** the system has entity types "Order" and "Customer" and a foreign key orders.customer_id → customers.id
- **THEN** the LLM suggests relationship "placed_by" from Order to Customer

### Requirement: Human confirmation workflow
Each AI-suggested entity type, relationship, and attribute SHALL be presented to the user for confirmation, modification, or rejection before being written to the ontology model. The user SHALL be able to batch-confirm or individually review suggestions.

#### Scenario: Confirm a single suggestion
- **WHEN** user reviews an AI suggestion "Entity: Order → orders table"
- **THEN** user can accept (write to ontology), edit (modify name/description before write), or reject (discard)

#### Scenario: Batch confirm suggestions
- **WHEN** user is presented with 10 suggestions
- **THEN** user can select multiple and confirm in bulk, or individually review each

### Requirement: Concept drift detection
The system SHALL periodically (configurable interval) re-scan connected database schemas and compare against the current ontology model. Differences SHALL be presented as potential concept drift (new columns, removed columns, type changes).

#### Scenario: Detect new column
- **WHEN** a connected database table adds a new column "risk_level" to the "orders" table
- **THEN** the system detects the difference and suggests adding attribute "risk_level" to entity type "Order"

#### Scenario: Detect removed column
- **WHEN** a connected database table removes column "legacy_field"
- **THEN** the system detects the difference and marks the corresponding attribute as "potentially deprecated"
