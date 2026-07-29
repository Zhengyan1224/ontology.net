## ADDED Requirements

### Requirement: Drag-and-drop graph editing
The ontology graph page SHALL support direct manipulation: add, move, rename, and delete nodes and edges on the canvas.

#### Scenario: Add node on canvas
- **WHEN** user double-clicks an empty area of the graph canvas
- **THEN** a dialog prompts for entity type name and description, and on confirmation the entity is created via `POST /api/entity-types` and appears on the graph

#### Scenario: Add edge between nodes
- **WHEN** user drags from one node to another while holding Ctrl (or touch-drag on mobile)
- **THEN** a dialog prompts for relationship name and description, and on confirmation the relationship is created via `POST /api/relationships` and drawn on the graph

#### Scenario: Delete node
- **WHEN** user selects a node and presses Delete (or right-click → delete)
- **THEN** a confirmation dialog appears, and on confirm the entity is deleted via `DELETE /api/entity-types/{name}` and removed from the graph

#### Scenario: Auto-save on edit
- **WHEN** user modifies a node label via double-click rename
- **THEN** the change is saved via `PUT /api/entity-types/{name}` with a 2-second debounce

#### Scenario: Graph layout updates after mutation
- **WHEN** a node or edge is added or removed
- **THEN** vis-network's `setData` is called to re-render the updated graph
