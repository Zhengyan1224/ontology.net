# Ontology API

Entities, relationships, and business rules CRUD.

## Entities

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/entities` | List all entity types |
| GET | `/api/entities/{name}` | Get entity type by name |
| POST | `/api/entities` | Create entity type |
| PUT | `/api/entities/{name}` | Update entity type |
| DELETE | `/api/entities/{name}` | Delete entity type |

**Entity type schema:**

```json
{
  "name": "Order",
  "description": "A customer purchase order",
  "attributes": [
    {"name": "status", "dataType": "string", "required": true},
    {"name": "amount", "dataType": "decimal", "required": true}
  ]
}
```

## Relationships

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/relationships` | List all relationships |
| POST | `/api/relationships` | Create relationship |
| DELETE | `/api/relationships/{id}` | Delete relationship |

## Business Rules

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/rules` | List all rules |
| POST | `/api/rules` | Create rule |
| PUT | `/api/rules/{id}` | Update rule |
| DELETE | `/api/rules/{id}` | Delete rule |

## Instances

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/instances/{type}` | List instances of a type |
| GET | `/api/instances/{type}/{id}` | Get single instance |
| POST | `/api/instances` | Create instance |
| PUT | `/api/instances/{type}/{id}` | Update instance |
| DELETE | `/api/instances/{type}/{id}` | Delete instance |

## Suggestions

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/suggestions/entities` | Suggest entities from table schemas |
| POST | `/api/suggestions/relationships` | Suggest relationships from tables and entities |
