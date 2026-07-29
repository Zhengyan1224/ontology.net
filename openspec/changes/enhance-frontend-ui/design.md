## Context

The frontend is a vanilla JS SPA served from `wwwroot/`. It uses `vis-network` for graph display and plain `fetch` for API calls. No build tools, no bundler, no framework. The app has 6 tabs (ontology, rules, instances, reason, builder, health) with simple CRUD modals.

Total current frontend: 1 HTML file, 1 JS file (~600 lines), 1 CSS file (~50 lines).

## Goals / Non-Goals

**Goals:**
- Drag-and-drop ontology graph editor with auto-save
- Streaming reasoning chat UI with animated token output
- Dark mode toggle persisted to `localStorage`
- Responsive layout for tablet/mobile
- Dashboard page with stats cards + recent decisions + drift alerts
- Version timeline with diff viewer + rollback button
- CodeMirror-based editor for JSON and rule conditions
- Full datasource management page (replacing the minimal builder form)
- All existing functionality continues to work unchanged

**Non-Goals:**
- Server-side rendering (still static SPA)
- TypeScript conversion (vanilla JS for consistency)
- Bundler/webpack migration (CDN imports are sufficient)
- Component framework (React/Vue) — too invasive for the scope
- User authentication/login UI

## Decisions

### Decision 1: Modular JS files, no bundler
**Choice**: Split `app.js` into separate files per feature (`dashboard.js`, `graph-editor.js`, `streaming-reason.js`, etc.) loaded via separate `<script>` tags in `index.html`. All files share the global `API` constant from `app.js`.

**Rationale**: Zero build step; CDN-served libs (vis, CodeMirror) remain as script tags. Each file is under 300 lines.
**Alternatives considered**: ES modules with `type="module"` — better isolation but requires `import`/`export` refactoring of `app.js`.

### Decision 2: Drag-and-drop editing via vis-network `dragEnd` + `addEdge` events
**Choice**: Enable `manipulation` options in vis-network (`addNode`, `addEdge`, `editNode`, `deleteNode`). Each mutation triggers a debounced (2 s) auto-save via `PUT /api/entity-types`, `POST /api/relationships`, or `DELETE /api/entity-types/{name}`.

**Rationale**: vis-network supports manipulation out of the box; no custom canvas code needed.
**Alternatives considered**: cytoscape.js — more extensible but adds a new dependency.

### Decision 3: Streaming reasoning UI via `EventSource`
**Choice**: Connect to `GET /api/reason/stream?question=...` via `new EventSource()`. Parse `token` events to append to a chat bubble with typewriter animation (20 ms per token). Parse `meta` event to render confidence gauge and action buttons.

**Rationale**: Native browser SSE API; no library needed.
**Alternatives considered**: WebSocket — overkill for one-directional streaming.

### Decision 4: Dark mode via CSS custom properties
**Choice**: Define `:root` and `[data-theme="dark"]` CSS custom properties for colors. Theme toggle button sets `document.documentElement.dataset.theme` and persists to `localStorage`.

**Rationale**: Zero JS framework; CSS-only runtime switching; no FOUC with a small `<script>` in `<head>`.
**Alternatives considered**: CSS-in-JS — unnecessary complexity.

### Decision 5: CodeMirror for code editing
**Choice**: Load CodeMirror 6 from CDN (`@codemirror/basic-setup` + `@codemirror/lang-json`). Use for rule condition JSON editing and custom filters/query editing.

**Rationale**: Mature, extensible, good JSON support.
**Alternatives considered**: Monaco Editor — heavier; `<textarea>` — no syntax highlighting.

### Decision 6: Modular CSS files
**Choice**: Split `site.css` into `base.css` (reset, typography, layout), `themes.css` (light/dark variables), `components.css` (cards, tables, modals, buttons), and `responsive.css` (breakpoints).

**Rationale**: Maintainable, parallel loading.
**Alternatives considered**: Single CSS file — already 50 lines, fine for v1 but growing.

## Risks / Trade-offs

- **[vis-network manipulation is not undoable]** → Auto-save is one-way; versioning (from existing `VersionService`) provides rollback at the snapshot level, not per-edit undo.
- **[EventSource does not support custom headers]** → SSE endpoint must work without auth headers for v1 (same as existing endpoints). If auth is added later, upgrade to Fetch + ReadableStream.
- **[CodeMirror CDN may be slow to load]** → Fallback to `<textarea>` if CodeMirror fails to load (detected via `typeof CodeMirror === 'undefined'`).
- **[Dark mode FOUC on reload]** → Inline `<script>` in `<head>` reads localStorage before page renders.

## Migration Plan

1. Restructure CSS into `base.css`, `themes.css`, `components.css`, `responsive.css` — visual no-op.
2. Split `app.js` into feature modules — each module registers itself to the `navigate` dispatch.
3. Add dashboard page, set as default.
4. Add drag-drop to graph view.
5. Add streaming reasoning UI.
6. Add datasource manager page.
7. Add version timeline tab.
8. Integrate CodeMirror for JSON editors.
9. Add dark mode toggle + responsive breakpoints.
10. Rollback: restore original `wwwroot/` files.

## Open Questions

1. **CodeMirror CDN version pinning**: Pin to `6.0` stable for reproducibility.
2. **Auto-save debounce**: 2 s default — enough to batch multiple rapid edits but not so long that users navigate away before save.
3. **Mobile touch events for graph editing**: vis-network supports touch by default; verify on iOS/Android during testing.
