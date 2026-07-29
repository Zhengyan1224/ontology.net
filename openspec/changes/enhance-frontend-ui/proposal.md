## Why

The current frontend is a minimal SPA with 6 plain pages. It lacks the visual richness and direct manipulation that ontology modeling tools need. Users must navigate through modals and forms to create/edit entities, cannot see reasoning progress in real time, and have no at-a-glance dashboard of platform health. The single-page app is also not responsive on mobile and has no dark mode.

## What Changes

- **Drag-and-drop graph editor**: vis-network-based interactive editing (add/move/rename/delete nodes and edges directly on the canvas; changes auto-save on debounce).
- **Streaming reasoning UI**: SSE-connected chat-style interface with typewriter token display, confidence meter, and action buttons.
- **Dark mode + responsive layout**: CSS custom properties for themes; mobile-friendly breakpoints and touch interactions.
- **Dashboard homepage**: stats cards (entity/relationship/rule counts), recent decisions list, drift status summary, active notification count — replaces the `ontology` page as default.
- **Version timeline UI**: visual timeline of snapshots with expandable diff entries and one-click rollback.
- **Built-in code editor**: CodeMirror-based JSON/rule-condition editor with syntax validation.
- **Datasource management UI**: full data source registration, scan, drift status, plugin reload, view/procedure toggles, custom queries editor.

## Capabilities

### New Capabilities
- `drag-graph-editor`: Interactive ontology graph editing with auto-save
- `streaming-reason-ui`: Chat-style streaming reasoning interface
- `dark-mode-responsive`: CSS custom property themes + mobile breakpoints
- `dashboard`: Platform statistics dashboard as default landing page
- `version-timeline-ui`: Version snapshot timeline with diff viewer and rollback
- `code-editor`: CodeMirror-based JSON/rule editor with validation
- `datasource-manager-ui`: Full datasource lifecycle management page

### Modified Capabilities
- *(none — all UI changes are additive; no existing spec-level requirements change)*

## Impact

- **Code**: all `wwwroot/` files — `index.html`, `js/app.js`, `css/site.css`. Added files: `js/dashboard.js`, `js/graph-editor.js`, `js/streaming-reason.js`, `js/version-timeline.js`, `js/datasource-manager.js`, `js/theme.js`, `js/code-editor.js`, `css/themes.css`, `css/responsive.css`.
- **Dependencies**: `codemirror` (or `@codemirror/basic-setup`) loaded from CDN; vis-network already loaded.
- **APIs**: No new REST APIs — all existing endpoints are consumed.
