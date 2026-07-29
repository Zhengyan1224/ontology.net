## MODIFIED Requirements

### Requirement: Database schema scanning
The system SHALL connect to configured business databases (PostgreSQL, MySQL, SQL Server, Oracle, MongoDB) and scan their schemas to discover tables, columns, primary keys, foreign key relationships, views, stored procedure signatures, and (for MongoDB) collections with inferred document schemas. Schema information SHALL be stored temporarily for LLM analysis.

#### Scenario: Scan database schema (extended)
- **WHEN** user configures a database connection and triggers a scan
- **THEN** the system returns tables with columns and foreign key relationships
- **WHEN** `ScanViews` is enabled on the datasource config
- **THEN** the system also returns view definitions with column signatures
- **WHEN** `ScanProcedures` is enabled on the datasource config
- **THEN** the system also returns stored procedure parameter signatures
- **WHEN** `CustomQueries` are defined on the datasource config
- **THEN** each named query is executed and its result columns are returned as a `TableSchema` with `TableName` prefixed `query:<name>`

### Requirement: LLM-suggested entity types
Based on scanned database schema, the system SHALL use LLM to suggest candidate entity types from tables, views, and custom query results. Each suggestion SHALL include name, description, and mapped source object with type indicator (`table:`, `view:`, or `query:`).

#### Scenario: Generate entity type suggestions from tables
- **WHEN** the system has scanned tables "orders", "order_items", "customers"
- **THEN** the LLM suggests entity types "Order" (mapped to table:orders), "Customer" (mapped to table:customers), "OrderItem" (mapped to table:order_items)

#### Scenario: Generate entity type suggestions from views
- **WHEN** the system has scanned view "order_summary" with source datasource
- **THEN** the LLM may suggest entity type "OrderSummary" (mapped to view:order_summary) with a note that it originates from a view

#### Scenario: Custom query results appear as suggestion candidates
- **WHEN** a custom query `"recent_orders"` is defined and executed
- **THEN** the result columns appear as a suggestion candidate identified as `query:recent_orders`

### Requirement: LLM-suggested relationships
Based on scanned foreign keys, schema analysis, and LLM analysis, the system SHALL suggest relationship types between suggested entity types. For MongoDB, relationships are inferred from embedded document patterns (dot-notation paths) rather than foreign keys.

#### Scenario: Generate relationship suggestions (relational)
- **WHEN** the system has entity types "Order" and "Customer" and a foreign key orders.customer_id → customers.id
- **THEN** the LLM suggests relationship "placed_by" from Order to Customer

#### Scenario: Generate relationship suggestions (MongoDB)
- **WHEN** the system scans a MongoDB collection "orders" with embedded field "customer.id" referencing collection "customers"
- **THEN** the LLM may suggest a relationship from Order to Customer inferred from the dot-notation pattern

### Requirement: Human confirmation workflow
Each AI-suggested entity type, relationship, and attribute SHALL be presented to the user for confirmation, modification, or rejection before being written to the ontology model. Suggestions from views and custom queries SHALL be visually marked with their origin (`view:` / `query:`) to aid decision-making.

#### Scenario: Confirm a view-sourced suggestion
- **WHEN** user reviews a suggestion "Entity: OrderSummary → view:order_summary"
- **THEN** the UI shows a `[VIEW]` badge next to the origin

#### Scenario: Custom query suggestion marked accordingly
- **WHEN** user reviews "query:recent_orders" in the suggestion list
- **THEN** the UI shows a `[QUERY]` badge

### Requirement: Concept drift detection (extended)
The system SHALL periodically (configurable interval) re-scan connected database schemas and compare against the current ontology model for tables, views, and procedures. Differences in view definitions (SQL text hash) and procedure signatures SHALL be reported as drift.

#### Scenario: Detect view definition change
- **WHEN** a connected database view "order_summary" has its SQL definition changed
- **THEN** the system detects a hash mismatch and reports drift for the view

#### Scenario: Detect new stored procedure parameter
- **WHEN** a stored procedure "calculate_tax" gains a new parameter "country_code"
- **THEN** the system detects the new parameter and suggests updating the corresponding ontology element
