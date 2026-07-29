## ADDED Requirements

### Requirement: File-based prompt templates
The system SHALL load prompt templates from JSON files in a configurable `prompts/` directory. Each template SHALL be identified by `name` and `version`.

#### Scenario: Load template by name and version
- **WHEN** `PromptTemplateService.GetTemplate("reasoning", 1)` is called
- **THEN** it returns the template object with `System` and `User` prompt text containing `{question}` and `{context}` placeholders

#### Scenario: Load latest version
- **WHEN** `GetTemplate("reasoning", null)` is called
- **THEN** it returns the highest version number for that template name

#### Scenario: Unknown template returns error
- **WHEN** `GetTemplate("nonexistent", null)` is called
- **THEN** it returns null and a warning is logged

### Requirement: Hot-reload on file change
The `PromptTemplateService` SHALL watch the `prompts/` directory with `FileSystemWatcher` and reload changed templates within 500 ms of file save.

#### Scenario: Template updated without restart
- **WHEN** a template JSON file is modified on disk
- **THEN** the next `GetTemplate` call returns the updated content without requiring an application restart

### Requirement: Template placeholders
Templates SHALL support `{question}`, `{context}`, `{instance_data}`, and `{live_query_results}` placeholder substitution.

#### Scenario: Placeholder substitution
- **WHEN** a template contains `"Question: {question}\nContext: {context}"`
- **THEN** `PromptTemplateService.Render(template, question, context, instanceData, liveResults)` returns the filled string
