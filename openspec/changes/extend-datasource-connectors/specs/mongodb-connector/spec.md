## ADDED Requirements

### Requirement: MongoDB connector support
The system SHALL provide an `ISchemaScanner` implementation for MongoDB using `MongoDB.Driver`. The scanner SHALL enumerate collections, sample documents, and infer a flattened column schema from BSON field types.

#### Scenario: Scan MongoDB collections
- **WHEN** `MongoSchemaScanner.ScanAsync` is called with a valid MongoDB `DataSourceConfig`
- **THEN** it returns a `List<TableSchema>` where each entry's `TableName` is the collection name, `Columns` are inferred from document sampling, `ForeignKeys` is empty, and `Description` is `"MongoDB collection"`

#### Scenario: Document sampling infers column types
- **WHEN** a collection contains documents with fields `{ name: "foo", age: 25, tags: ["a","b"] }`
- **THEN** the inferred `ColumnSchema` entries are `name:string`, `age:int`, `tags:json`

#### Scenario: Mixed-field-type reporting
- **WHEN** a collection field has inconsistent types across documents (e.g., sometimes string, sometimes int)
- **THEN** the column's `DataType` is `"mixed"` and a `Note` field describes the observed types

#### Scenario: MongoDB views and procedures are no-ops
- **WHEN** `ScanViewsAsync` or `ScanProceduresAsync` is called
- **THEN** it returns an empty list (MongoDB has no relational views or stored procedures)

### Requirement: Provider name registration
The MongoDB scanner SHALL register with `Provider = "mongodb"` in `SchemaScannerRegistry`.

#### Scenario: Resolve MongoDB scanner
- **WHEN** `SchemaScannerRegistry.GetScanner("mongodb")` is called
- **THEN** it returns the `MongoSchemaScanner` instance

### Requirement: Non-ADO.NET base architecture
The MongoDB scanner SHALL inherit from `NoSqlScannerBase` rather than `AdoSchemaScannerBase`.

#### Scenario: Verify base type
- **WHEN** inspecting the scanner type
- **THEN** `MongoSchemaScanner` SHALL NOT be an `AdoSchemaScannerBase` and SHALL implement `ISchemaScanner` directly through `NoSqlScannerBase`
