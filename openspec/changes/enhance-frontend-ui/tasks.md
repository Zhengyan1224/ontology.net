## 1. CSS Restructure & Theme System

- [ ] 1.1 Split `site.css` into `base.css` (reset, typography, layout), `themes.css` (light/dark variables), `components.css` (cards, tables, buttons, modals, forms), `responsive.css` (breakpoints)
- [ ] 1.2 Define `:root` (light) and `[data-theme="dark"]` CSS custom properties in `themes.css` for all color values
- [ ] 1.3 Add inline `<script>` in `<head>` of `index.html` to read `localStorage.theme` and set `data-theme` before render (anti-FOUC)
- [ ] 1.4 Add theme toggle button (🌙/☀️) to nav bar, persist toggle to `localStorage`
- [ ] 1.5 Add responsive breakpoints: tablet (768–1024 px) switches grid to single-column; mobile (<768 px) adds hamburger nav, horizontal-scroll tables, full-screen modals, 44 px min touch targets

## 2. Dashboard Page

- [ ] 2.1 Create `js/dashboard.js` — render stats cards by fetching entity count, rule count, relationship count, instance count from respective `/api/` endpoints
- [ ] 2.2 Add "最近决策" section — fetch last 5 decisions from `/api/audit` (time range); display as clickable list linking to the reason page
- [ ] 2.3 Add "漂移状态" widget — fetch datasource list and notification count; show healthy/drifted count
- [ ] 2.4 Set dashboard as the default landing page in the nav dispatch
- [ ] 2.5 Register dashboard.js in `index.html` and update `navigate()` in `app.js`

## 3. Drag-and-Drop Graph Editor

- [ ] 3.1 Create `js/graph-editor.js` — enable vis-network manipulation: `{addNode: true, addEdge: true, editNode: true, deleteNode: true}`
- [ ] 3.2 Implement `onAdd` handler: prompt for entity name/description, call `POST /api/entity-types`, refresh graph
- [ ] 3.3 Implement `onAddEdge` handler: prompt for relationship name, call `POST /api/relationships`, refresh graph
- [ ] 3.4 Implement `onDelete` handler: confirm dialog, call `DELETE /api/entity-types/{name}` or `DELETE /api/relationships/{name}`, refresh graph
- [ ] 3.5 Implement `onEdit` handler: rename node via double-click, debounced `PUT /api/entity-types/{name}` after 2 s
- [ ] 3.6 Call `network.setData()` after each mutation to re-render

## 4. Streaming Reasoning UI

- [ ] 4.1 Create `js/streaming-reason.js` — render a chat-style interface with input box, send button, and message history
- [ ] 4.2 On submit: query param `question`, connect `EventSource('/api/reason/stream?question=' + encodeURIComponent(q))`
- [ ] 4.3 Parse SSE events: `token` → append text with typewriter effect (20 ms interval); `meta` → render confidence gauge (color-coded bar) + action buttons; `done` → close EventSource, enable input
- [ ] 4.4 Add depth selector (fast/standard/deep dropdown) next to the input box
- [ ] 4.5 Handle errors: show error message in chat bubble for failed connections or API errors
- [ ] 4.6 Integrate into the reason page replacing the simple form

## 5. Version Timeline UI

- [ ] 5.1 Create `js/version-timeline.js` — fetch `GET /api/versions`, render vertical timeline with tag, description, timestamp
- [ ] 5.2 Implement expandable diff: on click, fetch diff via `GET /api/versions/diff?from={prev.tag}&to={tag}`, show ADD/MODIFY/DEPRECATE grouped by object type
- [ ] 5.3 Implement rollback button per version entry: confirmation modal → `POST /api/versions/{tag}/rollback` → notification → refresh timeline
- [ ] 5.4 Integrate into the health page alongside notification summary

## 6. CodeMirror Editor

- [ ] 6.1 Add CodeMirror 6 CDN scripts to `index.html` with JSON and SQL language support
- [ ] 6.2 Create `js/code-editor.js` — wrapper function `createEditor(element, value, language, onChange)` returning undo manager and value getter
- [ ] 6.3 Integrate into rule editor (condition JSON field), custom filters textarea, custom queries textarea
- [ ] 6.4 Implement fallback: if `typeof CodeMirror === 'undefined'`, render plain `<textarea>` with monospace font

## 7. Datasource Management UI

- [ ] 7.1 Create `js/datasource-manager.js` — render datasource table with columns: name, provider, status (connected icon), last scan at, drift badge, actions
- [ ] 7.2 Implement multi-step registration form: step 1 → provider selection (dropdown + description); step 2 → connection string + schema; step 3 → toggles (ScanViews, ScanProcedures, DriftScanEnabled) + custom filters/query editors (using CodeMirror)
- [ ] 7.3 Implement detail view: tabs for Configuration, Scan Results (tables/views/procedures), Custom Queries, Filters, Drift History
- [ ] 7.4 Implement "立即扫描" button → `POST /api/datasources/{id}/scan` → show results
- [ ] 7.5 Implement "重新加载插件" → `POST /api/datasources/plugins/reload` → refresh provider list
- [ ] 7.6 Implement delete with confirmation dialog
- [ ] 7.7 Replace the existing builder page with the new datasource manager

## 8. Integration & Verification

- [ ] 8.1 Update `index.html` to include all new JS and CSS files
- [ ] 8.2 Verify all existing 6 pages still work after JS/CSS restructuring
- [ ] 8.3 Verify dark mode toggle persists and applies without FOUC
- [ ] 8.4 Verify responsive layout on 768 px and 375 px viewport widths
- [ ] 8.5 Verify CodeMirror loads from CDN and falls back to textarea on failure
- [ ] 8.6 Verify graph editor mutations create/update/delete entities correctly
- [ ] 8.7 Verify streaming reasoning connects to SSE and renders tokens
- [ ] 8.8 Verify version timeline loads diffs and rollback triggers correctly
- [ ] 8.9 Verify datasource registration, scan, and drift display work end-to-end
