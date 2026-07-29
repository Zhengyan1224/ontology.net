## ADDED Requirements

### Requirement: CodeMirror-based code editor
The rule editor, custom filter editor, and custom query editor SHALL use CodeMirror 6 for syntax-highlighted editing with JSON validation.

#### Scenario: Rule condition JSON editing
- **WHEN** user edits a rule's `ConditionJson` field in Mode 2 (structured condition builder)
- **THEN** the editor displays syntax-highlighted JSON with bracket matching and error highlighting

#### Scenario: Custom Filters JSON editing
- **WHEN** user edits the `CustomFilters` field on a datasource config
- **THEN** the editor validates JSON in real time and shows parse errors inline

#### Scenario: Custom Queries key-value editing
- **WHEN** user edits `CustomQueries` on a datasource config
- **THEN** the editor shows SQL syntax highlighting for the value portion

#### Scenario: Graceful fallback
- **WHEN** CodeMirror fails to load from CDN
- **THEN** the editor falls back to a plain `<textarea>` with monospace font
