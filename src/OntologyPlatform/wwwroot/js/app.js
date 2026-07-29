// ── SPA Router ──
const $ = (s, p = document) => (p ?? document).querySelector(s);
const $$ = (s, p) => Array.from((p ?? document).querySelectorAll(s));

function navigate(page) {
    $$('.nav-link').forEach(l => l.classList.remove('active'));
    const link = $(`[data-page="${page}"]`);
    if (link) link.classList.add('active');
    renderPage(page);
}

function initRouter() {
    window.addEventListener('hashchange', () => {
        const page = location.hash.slice(1) || 'dashboard';
        navigate(page);
    });
    const initial = location.hash.slice(1) || 'dashboard';
    navigate(initial);
}

// ── Toast ──
function toast(msg, type = 'info') {
    const el = document.createElement('div');
    el.className = `toast toast-${type}`;
    el.textContent = msg;
    $('#toast-container').appendChild(el);
    setTimeout(() => el.remove(), 3500);
}

// ── API helpers ──
async function api(url, opts = {}) {
    const res = await fetch(url, {
        headers: { 'Content-Type': 'application/json', ...opts.headers },
        ...opts
    });
    if (!res.ok) {
        const text = await res.text().catch(() => '');
        throw new Error(`${res.status}${text ? ': ' + text : ''}`);
    }
    const ct = res.headers.get('content-type') || '';
    return ct.includes('json') ? res.json() : res.text();
}

function showLoading(container) {
    container.innerHTML = '<div class="loading"><div class="spinner"></div>Loading...</div>';
}

async function apiGet(url) { return api(url); }
async function apiPost(url, body) { return api(url, { method: 'POST', body: JSON.stringify(body) }); }
async function apiDelete(url) { return api(url, { method: 'DELETE' }); }

// ── Render ──
function renderPage(page) {
    const content = $('#page-content');
    showLoading(content);
    const pages = { dashboard: renderDashboard, entities: renderEntities, reason: renderReason, datasources: renderDatasources, graph: renderGraph, mcp: renderMcp };
    (pages[page] || renderDashboard)(content);
}

// ════════════════════════════════════════════
// Dashboard
// ════════════════════════════════════════════
async function renderDashboard(el) {
    try {
        const health = await apiGet('/api/health');
        el.innerHTML = `
            <div class="page-header"><h1>Dashboard</h1></div>
            <div class="grid-3">
                <div class="card">
                    <div class="card-header">Neo4j</div>
                    <span class="badge badge-${health.components?.neo4j?.status === 'Healthy' ? 'ok' : 'err'}">
                        ${health.components?.neo4j?.status || 'Unknown'}
                    </span>
                    ${health.components?.neo4j?.description ? `<div class="text-sm text-muted mt-1">${health.components.neo4j.description}</div>` : ''}
                </div>
                <div class="card">
                    <div class="card-header">LLM</div>
                    <span class="badge badge-${health.components?.llm?.status === 'Healthy' ? 'ok' : 'err'}">
                        ${health.components?.llm?.status || 'Unknown'}
                    </span>
                    ${health.components?.llm?.description ? `<div class="text-sm text-muted mt-1">${health.components.llm.description}</div>` : ''}
                </div>
                <div class="card">
                    <div class="card-header">Audit Storage</div>
                    <span class="badge badge-${health.components?.auditStorage?.status === 'Healthy' ? 'ok' : 'err'}">
                        ${health.components?.auditStorage?.status || 'Unknown'}
                    </span>
                    ${health.components?.auditStorage?.description ? `<div class="text-sm text-muted mt-1">${health.components.auditStorage.description}</div>` : ''}
                </div>
            </div>
            <div class="card mt-2">
                <div class="card-header">System Status</div>
                <div class="text-sm text-muted">Overall: <span class="badge badge-${health.status === 'Healthy' ? 'ok' : 'warn'}">${health.status}</span></div>
                <div class="text-sm text-muted mt-1">Timestamp: ${new Date(health.timestamp || Date.now()).toLocaleString()}</div>
            </div>
        `;
    } catch (e) {
        // fallback: show error card
        el.innerHTML = `
            <div class="page-header"><h1>Dashboard</h1></div>
            <div class="card"><div class="card-header">Health Check</div>
            <div class="text-sm text-muted">Unable to reach health endpoint: ${e.message}</div></div>
        `;
    }
}

// ════════════════════════════════════════════
// Entities
// ════════════════════════════════════════════
async function renderEntities(el) {
    el.innerHTML = `
        <div class="page-header"><h1>Entity Types</h1></div>
        <div class="card">
            <div class="form-group">
                <label>Search</label>
                <input type="text" id="entity-search" placeholder="Search entity types..." oninput="filterEntities(this.value)">
            </div>
        </div>
        <div id="entity-list"></div>
    `;
    await loadEntities();
}

async function loadEntities() {
    const list = $('#entity-list');
    showLoading(list);
    try {
        const ents = await apiGet('/api/entities');
        renderEntityTable(ents);
    } catch (e) {
        list.innerHTML = `<div class="card"><div class="text-sm text-muted">Error loading entities: ${e.message}</div></div>`;
    }
}

let _allEntities = [];

function renderEntityTable(entities) {
    _allEntities = entities;
    const list = $('#entity-list');
    if (!entities || entities.length === 0) {
        list.innerHTML = '<div class="card"><div class="text-sm text-muted">No entity types found.</div></div>';
        return;
    }
    list.innerHTML = `
        <table><thead><tr>
            <th>Name</th><th>Description</th><th>Attributes</th><th>Rules</th><th></th>
        </tr></thead><tbody>
            ${entities.map(e => `<tr>
                <td><strong>${esc(e.name)}</strong></td>
                <td class="text-muted">${esc(e.description || '')}</td>
                <td>${(e.attributes || []).length}</td>
                <td>${(e.rules || []).length}</td>
                <td><button class="btn btn-primary btn-sm" onclick="showEntity('${esc(e.name)}')">View</button></td>
            </tr>`).join('')}
        </tbody></table>
    `;
}

window.filterEntities = function(val) {
    const filtered = _allEntities.filter(e =>
        (e.name || '').toLowerCase().includes(val.toLowerCase()) ||
        (e.description || '').toLowerCase().includes(val.toLowerCase())
    );
    renderEntityTable(filtered);
};

async function showEntity(name) {
    const el = $('#page-content');
    showLoading(el);
    try {
        const e = await apiGet(`/api/entities/${encodeURIComponent(name)}`);
        el.innerHTML = `
            <div class="page-header">
                <h1>${esc(e.name)}</h1>
                <button class="btn btn-sm" onclick="navigate('entities')">Back</button>
            </div>
            <div class="card">
                <div class="card-header">Description</div>
                <div class="text-sm">${esc(e.description || 'No description')}</div>
            </div>
            <div class="card">
                <div class="card-header">Attributes (${(e.attributes || []).length})</div>
                ${(e.attributes || []).length === 0 ? '<div class="text-sm text-muted">None</div>' : `
                <table><thead><tr><th>Name</th><th>Type</th><th>Required</th></tr></thead><tbody>
                    ${e.attributes.map(a => `<tr><td>${esc(a.name)}</td><td>${esc(a.dataType || 'string')}</td><td>${a.required ? 'Yes' : 'No'}</td></tr>`).join('')}
                </tbody></table>`}
            </div>
            <div class="card">
                <div class="card-header">Relationships (${(e.relationships || []).length})</div>
                ${(e.relationships || []).length === 0 ? '<div class="text-sm text-muted">None</div>' : `
                <table><thead><tr><th>Name</th><th>Source</th><th>Target</th></tr></thead><tbody>
                    ${e.relationships.map(r => `<tr><td>${esc(r.name)}</td><td>${esc(r.sourceType)}</td><td>${esc(r.targetType)}</td></tr>`).join('')}
                </tbody></table>`}
            </div>
            <div class="card">
                <div class="card-header">Business Rules (${(e.rules || []).length})</div>
                ${(e.rules || []).length === 0 ? '<div class="text-sm text-muted">None</div>' : `
                ${e.rules.map(r => `<div class="chain-step">${esc(r.name)}: ${esc(r.description || r.conditionNl || '')}</div>`).join('')}`}
            </div>
        `;
    } catch (err) {
        el.innerHTML = `<div class="card"><div class="text-sm text-muted">Error: ${err.message}</div></div>`;
    }
}

window.navigate = navigate;

// ════════════════════════════════════════════
// Reasoning Console
// ════════════════════════════════════════════
async function renderReason(el) {
    el.innerHTML = `
        <div class="page-header"><h1>Reasoning Console</h1></div>
        <div class="card">
            <div class="form-group">
                <label for="reason-question">Question</label>
                <textarea id="reason-question" rows="3" placeholder="Enter your business question..."></textarea>
            </div>
            <div class="flex gap-1" style="align-items:center;flex-wrap:wrap">
                <select id="reason-depth" style="width:auto">
                    <option value="">Standard</option>
                    <option value="fast">Fast</option>
                    <option value="deep">Deep</option>
                </select>
                <label style="display:flex;align-items:center;gap:.3rem;font-size:.85rem;margin:0">
                    <input type="checkbox" id="reason-stream" style="width:auto"> Stream
                </label>
                <label style="display:flex;align-items:center;gap:.3rem;font-size:.85rem;margin:0">
                    <input type="checkbox" id="reason-bypass" style="width:auto"> Bypass Cache
                </label>
                <button class="btn btn-primary" onclick="submitReason()">Reason</button>
            </div>
        </div>
        <div id="reason-result"></div>
    `;
}

window.submitReason = async function() {
    const q = $('#reason-question').value.trim();
    if (!q) { toast('Please enter a question', 'error'); return; }
    const result = $('#reason-result');
    const stream = $('#reason-stream').checked;
    const depth = $('#reason-depth').value;
    const bypass = $('#reason-bypass').checked;
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Reasoning...</div>';

    if (stream) {
        await streamReason(q, depth, bypass, result);
    } else {
        try {
            const data = await apiPost('/api/reason', { question: q, depth: depth || undefined, cache_bypass: bypass });
            renderReasonResult(data, result);
        } catch (e) {
            result.innerHTML = `<div class="card result-card"><div class="text-sm text-muted">Error: ${e.message}</div></div>`;
        }
    }
};

async function streamReason(question, depth, bypass, container) {
    const params = new URLSearchParams({ question });
    if (depth) params.set('depth', depth);
    if (bypass) params.set('cache_bypass', 'true');
    const url = `/api/reason/stream?${params}`;

    const resultDiv = document.createElement('div');
    resultDiv.className = 'card result-card';
    resultDiv.innerHTML = '<div class="card-header">Streaming Result</div><div id="stream-content"><span class="cursor-blink">|</span></div>';
    container.innerHTML = '';
    container.appendChild(resultDiv);

    const content = $('#stream-content');
    let fullText = '';
    let meta = {};

    try {
        const resp = await fetch(url);
        const reader = resp.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';

        while (true) {
            const { done, value } = await reader.read();
            if (done) break;
            buffer += decoder.decode(value, { stream: true });
            const lines = buffer.split('\n');
            buffer = lines.pop() || '';

            for (const line of lines) {
                if (!line.startsWith('data: ')) continue;
                const json = JSON.parse(line.slice(6));
                if (json.type === 'token') {
                    fullText += json.content || '';
                    content.innerHTML = `<span class="stream-token">${esc(fullText)}</span><span class="cursor-blink">|</span>`;
                } else if (json.type === 'meta') {
                    meta = json;
                } else if (json.type === 'done') {
                    meta = json;
                }
            }
        }
        // final
        if (meta.conclusion) {
            renderReasonResult(meta, container);
        } else {
            content.innerHTML = `<span class="stream-token">${esc(fullText)}</span>`;
        }
    } catch (e) {
        content.innerHTML = `<span class="text-sm text-muted">Stream error: ${e.message}</span>`;
    }
}

function renderReasonResult(data, container) {
    const cLevel = data.confidence_level || 'medium';
    const cColor = cLevel === 'high' ? 'var(--success)' : cLevel === 'medium' ? 'var(--warning)' : 'var(--danger)';
    const cWidth = Math.round((data.confidence || 0) * 100);

    container.innerHTML = `
        <div class="card result-card">
            <div class="card-header">Result</div>
            <div class="text-sm"><strong>Conclusion:</strong> ${esc(data.conclusion || '')}</div>
            <div class="mt-1"><strong>Confidence:</strong> ${(data.confidence || 0).toFixed(3)} (${cLevel})
                <div class="confidence-bar"><div class="confidence-fill" style="width:${cWidth}%;background:${cColor}"></div></div>
            </div>
            ${data.confidence_detail ? `
            <div class="text-sm text-muted mt-1">
                Reasoning: ${(data.confidence_detail.reasoningConfidence || 0).toFixed(2)} |
                Rules: ${(data.confidence_detail.ruleSupport || 0).toFixed(2)} |
                Freshness: ${(data.confidence_detail.dataFreshness || 0).toFixed(2)}
            </div>` : ''}
            ${data.reasoning_chain && data.reasoning_chain.length ? `
            <div class="mt-2"><strong>Reasoning Chain</strong>
                ${data.reasoning_chain.map((s, i) => `<div class="chain-step">${i + 1}. ${esc(s)}</div>`).join('')}
            </div>` : ''}
            ${data.actions && data.actions.length ? `
            <div class="mt-2"><strong>Actions</strong>
                ${data.actions.map(a => `<div class="action-item">
                    <strong>${esc(a.action || a.Action || '')}</strong>
                    ${a.target_entity || a.TargetEntity ? `→ ${esc(a.target_entity || a.TargetEntity)}` : ''}
                    ${a.params || a.Params ? `<div class="text-sm text-muted mt-1">${JSON.stringify(a.params || a.Params)}</div>` : ''}
                </div>`).join('')}
            </div>` : ''}
            <div class="text-sm text-muted mt-1">ID: ${data.decision_id || ''} | ${data.timestamp ? new Date(data.timestamp).toLocaleString() : ''}</div>
        </div>
    `;
}

// ════════════════════════════════════════════
// Datasources
// ════════════════════════════════════════════
async function renderDatasources(el) {
    el.innerHTML = `
        <div class="page-header">
            <h1>Datasources</h1>
            <button class="btn btn-primary" onclick="showAddDatasource()">+ Add</button>
        </div>
        <div id="ds-list"></div>
        <div id="ds-scan-result"></div>
    `;
    await loadDatasources();
}

async function loadDatasources() {
    const list = $('#ds-list');
    showLoading(list);
    try {
        const sources = await apiGet('/api/datasources');
        if (!sources || sources.length === 0) {
            list.innerHTML = '<div class="card"><div class="text-sm text-muted">No datasources configured.</div></div>';
            return;
        }
        list.innerHTML = `
            <table><thead><tr>
                <th>Name</th><th>Provider</th><th>Last Scan</th><th>Status</th><th></th>
            </tr></thead><tbody>
                ${sources.map(s => `<tr>
                    <td><strong>${esc(s.name)}</strong></td>
                    <td><span class="badge badge-ok">${esc(s.provider)}</span></td>
                    <td class="text-sm text-muted">${s.lastScanAt ? new Date(s.lastScanAt).toLocaleString() : 'Never'}</td>
                    <td>${s.enabled !== false ? '<span class="badge badge-ok">Enabled</span>' : '<span class="badge badge-warn">Disabled</span>'}</td>
                    <td>
                        <button class="btn btn-primary btn-sm" onclick="scanDatasource('${s.id}')">Scan</button>
                        <button class="btn btn-danger btn-sm" onclick="deleteDatasource('${s.id}')">Delete</button>
                    </td>
                </tr>`).join('')}
            </tbody></table>
        `;
    } catch (e) {
        list.innerHTML = `<div class="card"><div class="text-sm text-muted">Error: ${e.message}</div></div>`;
    }
}

window.showAddDatasource = function() {
    const list = $('#ds-list');
    list.insertAdjacentHTML('beforebegin', `
        <div class="card" id="ds-form">
            <div class="card-header">New Datasource</div>
            <div class="form-group">
                <label>Name</label>
                <input type="text" id="ds-name" placeholder="My Database">
            </div>
            <div class="form-group">
                <label>Provider</label>
                <select id="ds-provider">
                    <option value="postgres">PostgreSQL</option>
                    <option value="mysql">MySQL</option>
                    <option value="sqlserver">SQL Server</option>
                    <option value="oracle">Oracle</option>
                    <option value="mongodb">MongoDB</option>
                </select>
            </div>
            <div class="form-group">
                <label>Connection String</label>
                <input type="text" id="ds-conn" placeholder="Host=...;Database=...">
            </div>
            <button class="btn btn-primary" onclick="submitDatasource()">Save</button>
            <button class="btn btn-sm" onclick="document.getElementById('ds-form').remove()">Cancel</button>
        </div>
    `);
};

window.submitDatasource = async function() {
    const name = $('#ds-name').value.trim();
    const provider = $('#ds-provider').value;
    const conn = $('#ds-conn').value.trim();
    if (!name || !conn) { toast('Name and connection string required', 'error'); return; }
    try {
        await apiPost('/api/datasources', { name, provider, connectionString: conn });
        toast('Datasource created', 'success');
        $('#ds-form').remove();
        await loadDatasources();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

window.scanDatasource = async function(id) {
    const result = $('#ds-scan-result');
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Scanning...</div>';
    try {
        const data = await apiPost(`/api/datasources/${id}/scan`);
        result.innerHTML = `
            <div class="card">
                <div class="card-header">Scan Results</div>
                <div class="text-sm">Tables: ${data.scannedTables || 0} | Views: ${data.scannedViews || 0} | Procedures: ${data.scannedProcedures || 0}</div>
                <div class="text-sm text-muted mt-1">Entities suggested: ${(data.entities || []).length}</div>
                <div class="json-display mt-1">${esc(JSON.stringify(data, null, 2))}</div>
            </div>
        `;
        toast('Scan complete', 'success');
    } catch (e) {
        result.innerHTML = `<div class="card"><div class="text-sm text-muted">Scan error: ${e.message}</div></div>`;
    }
};

window.deleteDatasource = async function(id) {
    if (!confirm('Delete this datasource?')) return;
    try {
        await apiDelete(`/api/datasources/${id}`);
        toast('Datasource deleted', 'success');
        await loadDatasources();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

// ════════════════════════════════════════════
// Graph Viz
// ════════════════════════════════════════════
async function renderGraph(el) {
    el.innerHTML = `
        <div class="page-header"><h1>Ontology Graph</h1></div>
        <canvas id="graph-canvas"></canvas>
    `;
    await drawGraph();
}

async function drawGraph() {
    const canvas = $('#graph-canvas');
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    const rect = canvas.parentElement.getBoundingClientRect();
    canvas.width = canvas.clientWidth || 800;
    canvas.height = 600;

    try {
        const [entities, relationships] = await Promise.all([
            apiGet('/api/entities').catch(() => []),
            apiGet('/api/relationships').catch(() => [])
        ]);
        if (!entities || entities.length === 0) {
            ctx.fillStyle = '#8b8fa3';
            ctx.font = '14px sans-serif';
            ctx.textAlign = 'center';
            ctx.fillText('No entities found', canvas.width / 2, canvas.height / 2);
            return;
        }

        // simple force-directed layout
        const nodes = entities.map((e, i) => ({
            id: e.name, label: e.name,
            x: 100 + Math.random() * (canvas.width - 200),
            y: 100 + Math.random() * (canvas.height - 200),
            radius: 25 + Math.min(15, (e.attributes || []).length * 3)
        }));
        const edges = (relationships || []).map(r => ({
            from: r.sourceEntityType || r.sourceType,
            to: r.targetEntityType || r.targetType,
            label: r.name
        }));

        // simple iteration for layout
        for (let iter = 0; iter < 80; iter++) {
            for (const n of nodes) {
                // repulsion
                for (const other of nodes) {
                    if (other === n) continue;
                    const dx = n.x - other.x, dy = n.y - other.y;
                    const dist = Math.max(1, Math.sqrt(dx * dx + dy * dy));
                    const force = 5000 / (dist * dist);
                    n.x += (dx / dist) * force;
                    n.y += (dy / dist) * force;
                }
                // attraction along edges
                for (const e of edges) {
                    if (e.from !== n.id && e.to !== n.id) continue;
                    const target = nodes.find(no => no.id === (e.from === n.id ? e.to : e.from));
                    if (!target) continue;
                    const dx = target.x - n.x, dy = target.y - n.y;
                    const dist = Math.max(1, Math.sqrt(dx * dx + dy * dy));
                    n.x += (dx / dist) * 0.05;
                    n.y += (dy / dist) * 0.05;
                }
            }
            // center gravity
            for (const n of nodes) {
                n.x += (canvas.width / 2 - n.x) * 0.005;
                n.y += (canvas.height / 2 - n.y) * 0.005;
            }
        }

        // draw edges
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.strokeStyle = '#2a2d3a';
        ctx.lineWidth = 1.5;
        for (const e of edges) {
            const from = nodes.find(n => n.id === e.from);
            const to = nodes.find(n => n.id === e.to);
            if (!from || !to) continue;
            ctx.beginPath();
            ctx.moveTo(from.x, from.y);
            ctx.lineTo(to.x, to.y);
            ctx.stroke();
            // label midpoint
            const mx = (from.x + to.x) / 2, my = (from.y + to.y) / 2;
            ctx.fillStyle = '#8b8fa3';
            ctx.font = '11px sans-serif';
            ctx.textAlign = 'center';
            ctx.fillText(e.label, mx, my - 6);
        }

        // draw nodes
        for (const n of nodes) {
            ctx.beginPath();
            ctx.arc(n.x, n.y, n.radius, 0, Math.PI * 2);
            ctx.fillStyle = 'rgba(99,102,241,.15)';
            ctx.fill();
            ctx.strokeStyle = '#6366f1';
            ctx.lineWidth = 2;
            ctx.stroke();
            ctx.fillStyle = '#e1e4ed';
            ctx.font = '12px sans-serif';
            ctx.textAlign = 'center';
            ctx.fillText(n.label, n.x, n.y + 4);
        }

        // tooltip on hover
        let hoveredNode = null;
        canvas.onmousemove = function(ev) {
            const r = canvas.getBoundingClientRect();
            const mx2 = ev.clientX - r.left, my2 = ev.clientY - r.top;
            const found = nodes.find(n => Math.sqrt((n.x - mx2) ** 2 + (n.y - my2) ** 2) < n.radius);
            if (found) {
                if (hoveredNode !== found) {
                    hoveredNode = found;
                    canvas.title = found.label;
                }
                canvas.style.cursor = 'pointer';
            } else {
                hoveredNode = null;
                canvas.style.cursor = 'default';
            }
        };
    } catch (e) {
        ctx.fillStyle = '#ef4444';
        ctx.font = '14px sans-serif';
        ctx.textAlign = 'center';
        ctx.fillText(`Error: ${e.message}`, canvas.width / 2, canvas.height / 2);
    }
}

// ════════════════════════════════════════════
// MCP Playground
// ════════════════════════════════════════════
const MCP_TOOLS = [
    { name: 'ontology_get_entities', params: [] },
    { name: 'ontology_get_entity', params: [{ name: 'type', desc: 'Entity type name' }] },
    { name: 'ontology_get_relationships', params: [] },
    { name: 'ontology_get_rules', params: [{ name: 'entity_type', desc: 'Entity type (optional)' }] },
    { name: 'ontology_get_instances', params: [{ name: 'type', desc: 'Entity type name' }] },
    { name: 'ontology_get_instance', params: [{ name: 'type', desc: 'Entity type name' }, { name: 'id', desc: 'Instance ID' }] },
    { name: 'ontology_reason', params: [{ name: 'question', desc: 'Business question' }, { name: 'depth', desc: 'fast/standard/deep' }, { name: 'cache_bypass', desc: 'true/false' }] },
    { name: 'ontology_validate', params: [{ name: 'action', desc: 'Action to validate' }] },
    { name: 'ontology_explain', params: [{ name: 'entity_type', desc: 'Entity type name' }] },
    { name: 'ontology_search', params: [{ name: 'query', desc: 'Search query' }] },
    { name: 'ontology_inspect_drift', params: [] },
    { name: 'ontology_version_diff', params: [{ name: 'from_version', desc: 'Base version tag' }, { name: 'to_version', desc: 'Target version tag' }] },
    { name: 'ontology_batch_reason', params: [{ name: 'questions', desc: 'JSON array of questions' }] },
    { name: 'ontology_trace', params: [{ name: 'decision_id', desc: 'Decision ID to trace' }] },
];

async function renderMcp(el) {
    el.innerHTML = `
        <div class="page-header"><h1>MCP Playground</h1></div>
        <div class="card">
            <div class="form-group">
                <label>Tool</label>
                <select id="mcp-tool-select" onchange="onMcpToolChange()">
                    <option value="">Select a tool...</option>
                    ${MCP_TOOLS.map(t => `<option value="${t.name}">${t.name}</option>`).join('')}
                </select>
            </div>
            <div id="mcp-params"></div>
            <button class="btn btn-primary mt-1" onclick="executeMcpTool()" id="mcp-exec-btn" disabled>Execute</button>
        </div>
        <div id="mcp-result"></div>
    `;
}

window.onMcpToolChange = function() {
    const name = $('#mcp-tool-select').value;
    const tool = MCP_TOOLS.find(t => t.name === name);
    const params = $('#mcp-params');
    const btn = $('#mcp-exec-btn');
    if (!tool) { params.innerHTML = ''; btn.disabled = true; return; }
    btn.disabled = false;
    if (tool.params.length === 0) { params.innerHTML = '<div class="text-sm text-muted">No parameters required</div>'; return; }
    params.innerHTML = tool.params.map(p => `
        <div class="form-group">
            <label>${p.desc || p.name}</label>
            <input type="text" id="mcp-param-${p.name}" placeholder="${p.name}">
        </div>
    `).join('');
};

window.executeMcpTool = async function() {
    const name = $('#mcp-tool-select').value;
    const tool = MCP_TOOLS.find(t => t.name === name);
    if (!tool) return;
    const result = $('#mcp-result');
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Executing...</div>';

    const params = {};
    for (const p of tool.params) {
        const val = $(`#mcp-param-${p.name}`)?.value?.trim();
        if (val) params[p.name] = val;
    }

    try {
        // use HTTP endpoint for common tools, fallback to direct API for MCP-specific
        const mcpResult = await executeMcpViaHttp(name, params);
        result.innerHTML = `
            <div class="card"><div class="card-header">Result</div>
            <div class="json-display">${esc(JSON.stringify(mcpResult, null, 2))}</div></div>
        `;
    } catch (e) {
        result.innerHTML = `<div class="card"><div class="text-sm text-muted">Error: ${e.message}</div></div>`;
    }
};

async function executeMcpViaHttp(tool, params) {
    // use available HTTP APIs for common tools
    const toolApis = {
        ontology_get_entities: () => apiGet('/api/entities'),
        ontology_get_relationships: () => apiGet('/api/relationships'),
        ontology_get_instances: (p) => apiGet(`/api/instances/${encodeURIComponent(p.type || '')}`),
        ontology_reason: (p) => apiPost('/api/reason', { question: p.question, depth: p.depth || undefined, cache_bypass: p.cache_bypass === 'true' }),
        ontology_validate: (p) => apiPost('/api/validate', { action: p.action }),
        ontology_inspect_drift: () => apiGet('/api/drift'),
    };
    if (toolApis[tool]) return toolApis[tool](params);
    // fallback: use MCP SSE endpoint
    return { note: `Tool '${tool}' must be called via MCP client. Use an MCP client to connect to /mcp/` };
}

// ── Utilities ──
function esc(s) {
    if (!s) return '';
    const d = document.createElement('div');
    d.textContent = String(s);
    return d.innerHTML;
}

// ── Init ──
document.addEventListener('DOMContentLoaded', initRouter);
