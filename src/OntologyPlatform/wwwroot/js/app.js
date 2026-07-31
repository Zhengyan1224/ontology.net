// ── PathBase (auto-detect from URL) ──
const PATH_BASE = window.location.pathname.replace(/\/index\.html$/, '').replace(/\/$/, '');

// ── SPA Router ──
const $ = (s, p = document) => (p ?? document).querySelector(s);
const $$ = (s, p) => Array.from((p ?? document).querySelectorAll(s));

function closeModal(id) {
    const el = document.getElementById(id);
    if (el) el.remove();
}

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

// ── Auth ──
function getToken() { return localStorage.getItem('jwt_token'); }

function setToken(t) {
    if (t) localStorage.setItem('jwt_token', t); else localStorage.removeItem('jwt_token');
    updateAuthUI();
}

function isLoggedIn() { return !!getToken(); }

function updateAuthUI() {
    const btn = $('#auth-btn');
    if (!btn) return;
    btn.textContent = isLoggedIn() ? 'Logout' : 'Login';
}

async function doLogin(username, password) {
    const data = await fetch(PATH_BASE + '/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, password })
    }).then(r => { if (!r.ok) throw new Error('Login failed'); return r.json(); });
    setToken(data.token);
    toast('Logged in', 'success');
    renderPage(location.hash.slice(1) || 'dashboard');
}

// ── API helpers ──
async function api(url, opts = {}) {
    const token = getToken();
    const headers = { 'Content-Type': 'application/json', ...opts.headers };
    if (token) headers['Authorization'] = 'Bearer ' + token;
    const res = await fetch(PATH_BASE + url, { headers, ...opts });
    if (res.status === 401) {
        setToken(null);
        showLoginModal();
        throw new Error('Unauthorized');
    }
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

function showLoginModal() {
    const overlay = document.createElement('div');
    overlay.id = 'login-overlay';
    overlay.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.6);display:flex;align-items:center;justify-content:center;z-index:9999';
    overlay.innerHTML = `
        <div class="card" style="width:360px;padding:2rem">
            <h2 style="margin:0 0 1rem">Login</h2>
            <div class="form-group"><label>Username</label><input type="text" id="login-user" value="admin"></div>
            <div class="form-group"><label>Password</label><input type="password" id="login-pass" value="admin123"></div>
            <button class="btn btn-primary" onclick="submitLogin()">Login</button>
        </div>
    `;
    document.body.appendChild(overlay);
    document.getElementById('login-user')?.focus();
}

window.submitLogin = async function() {
    const u = document.getElementById('login-user')?.value?.trim();
    const p = document.getElementById('login-pass')?.value?.trim();
    if (!u || !p) return;
    try {
        await doLogin(u, p);
        document.getElementById('login-overlay')?.remove();
    } catch (e) {
        toast('Login failed: ' + e.message, 'error');
    }
};

window.toggleAuth = function() {
    if (isLoggedIn()) {
        const existing = document.getElementById('profile-overlay');
        if (existing) existing.remove();
        const overlay = document.createElement('div');
        overlay.id = 'profile-overlay';
        overlay.style.cssText = 'position:fixed;inset:0;background:rgba(0,0,0,.6);display:flex;align-items:center;justify-content:center;z-index:9999';
        overlay.innerHTML = `
            <div class="card" style="width:360px;padding:2rem">
                <h2 style="margin:0 0 1rem">Profile</h2>
                <div class="form-group"><label>Current Password</label><input type="password" id="pf-old-pass" placeholder="Current password"></div>
                <div class="form-group"><label>New Password</label><input type="password" id="pf-new-pass" placeholder="Enter new password"></div>
                <div class="form-group"><label>Confirm Password</label><input type="password" id="pf-confirm-pass" placeholder="Confirm new password"></div>
                <div class="flex gap-1" style="align-items:center">
                    <button class="btn btn-primary" onclick="changePassword()">Change Password</button>
                    <button class="btn btn-danger" onclick="setToken(null);document.getElementById('profile-overlay')?.remove();toast('Logged out','info');renderPage(location.hash.slice(1)||'dashboard')">Logout</button>
                    <button class="btn" onclick="this.closest('#profile-overlay').remove()">Cancel</button>
                </div>
            </div>
        `;
        document.body.appendChild(overlay);
    } else {
        showLoginModal();
    }
};

window.changePassword = async function() {
    const oldPass = document.getElementById('pf-old-pass')?.value?.trim();
    const newPass = document.getElementById('pf-new-pass')?.value?.trim();
    const confirmPass = document.getElementById('pf-confirm-pass')?.value?.trim();
    if (!oldPass) { toast('Enter current password', 'error'); return; }
    if (!newPass || newPass.length < 4) { toast('Password must be at least 4 characters', 'error'); return; }
    if (newPass !== confirmPass) { toast('Passwords do not match', 'error'); return; }
    try {
        await api('/api/auth/password', { method: 'PUT', body: JSON.stringify({ old_password: oldPass, new_password: newPass }) });
        toast('Password changed', 'success');
        document.getElementById('profile-overlay')?.remove();
    } catch (e) {
        toast('Error: ' + e.message, 'error');
    }
};

// ── Render ──
function renderPage(page) {
    const content = $('#page-content');
    showLoading(content);
    const pages = { dashboard: renderDashboard, entities: renderEntities, reason: renderReason, datasources: renderDatasources, graph: renderGraph, chat: renderChat, mcp: renderMcp };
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
            <div class="form-row" style="display:flex;gap:1rem">
                <div class="form-group" style="flex:1">
                    <label>Search</label>
                    <input type="text" id="entity-search" placeholder="Search entity types..." oninput="filterEntities(this.value)">
                </div>
                <div class="form-group" style="width:220px">
                    <label>Group</label>
                    <select id="entity-group-filter" onchange="filterByGroup()">
                        <option value="">All groups</option>
                    </select>
                </div>
            </div>
        </div>
        <div id="entity-list"></div>
        <div id="relationship-list"></div>
    `;
    const groups = await apiGet('/api/datasources/groups').catch(() => []);
    const sel = $('#entity-group-filter');
    groups.forEach(g => {
        const opt = document.createElement('option');
        opt.value = g; opt.textContent = g;
        sel.appendChild(opt);
    });
    await loadEntities();
    await loadRelationships();
}

async function loadRelationships() {
    const list = $('#relationship-list');
    try {
        const rels = await apiGet('/api/relationships');
        if (!rels || rels.length === 0) { list.innerHTML = ''; return; }
        list.innerHTML = `
            <div class="card">
                <div class="card-header">Relationships <button class="btn btn-sm" onclick="showRelationshipForm()" style="float:right">+ New</button></div>
                <table><thead><tr><th>Name</th><th>Source → Target</th><th>Group</th><th></th></tr></thead><tbody>
                    ${rels.map(r => `<tr>
                        <td><strong>${esc(r.name)}</strong></td>
                        <td>${esc(r.source_entity_type)} → ${esc(r.target_entity_type)}</td>
                        <td class="text-sm">${r.data_group ? esc(r.data_group) : '<span class="text-muted">—</span>'}</td>
                        <td>
                            <button class="btn btn-sm" onclick="showRelationshipForm('${esc(r.name)}')">Edit</button>
                            <button class="btn btn-sm btn-danger" onclick="deleteRelationship('${esc(r.name)}')">Delete</button>
                        </td>
                    </tr>`).join('')}
                </tbody></table>
            </div>
        `;
    } catch (e) {
        list.innerHTML = '';
    }
}

window.showRelationshipForm = async function(name) {
    const existing = document.getElementById('rel-form');
    if (existing) existing.remove();
    let rel = { name: '', description: '', source_entity_type: '', target_entity_type: '', source_label: '', target_label: '' };
    if (name) {
        try { rel = await apiGet(`/api/relationships/${encodeURIComponent(name)}`); } catch (e) { toast('Error loading relationship', 'error'); return; }
    }
    const entities = await apiGet('/api/entity-types').catch(() => []);
    const entityOpts = entities.map(e => `<option value="${esc(e.name)}"${rel.source_entity_type === e.name ? ' selected' : ''}>${esc(e.name)}</option>`).join('');
    const targetOpts = entities.map(e => `<option value="${esc(e.name)}"${rel.target_entity_type === e.name ? ' selected' : ''}>${esc(e.name)}</option>`).join('');
    const html = `
        <div class="modal-overlay" id="rel-form">
            <div class="modal">
                <h3>${name ? 'Edit' : 'New'} Relationship</h3>
                <div class="form-group"><label>Name</label><input id="rel-name" value="${esc(rel.name)}" ${name ? 'readonly' : ''}></div>
                <div class="form-group"><label>Description</label><textarea id="rel-desc" rows="2">${esc(rel.description || '')}</textarea></div>
                <div class="form-group"><label>Source Entity</label><select id="rel-source">${entityOpts}</select></div>
                <div class="form-group"><label>Target Entity</label><select id="rel-target">${targetOpts}</select></div>
                <div class="form-group"><label>Source Label</label><input id="rel-source-label" value="${esc(rel.source_label || '')}"></div>
                <div class="form-group"><label>Target Label</label><input id="rel-target-label" value="${esc(rel.target_label || '')}"></div>
                <div class="flex gap-1 mt-1">
                    <button class="btn btn-primary" onclick="saveRelationship('${esc(rel.name)}')">Save</button>
                    <button class="btn" onclick="closeModal('rel-form')">Cancel</button>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', html);
};

window.saveRelationship = async function(name) {
    const data = {
        name: $('#rel-name').value,
        description: $('#rel-desc').value,
        source_entity_type: $('#rel-source').value,
        target_entity_type: $('#rel-target').value,
        source_label: $('#rel-source-label').value || null,
        target_label: $('#rel-target-label').value || null
    };
    try {
        if (name) {
            await api(`/api/relationships/${encodeURIComponent(name)}`, { method: 'PUT', body: JSON.stringify(data) });
        } else {
            await api('/api/relationships', { method: 'POST', body: JSON.stringify(data) });
        }
        toast('Relationship saved', 'success');
        closeModal('rel-form');
        await loadRelationships();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

window.deleteRelationship = async function(name) {
    if (!confirm(`Delete relationship "${name}"?`)) return;
    try {
        await api(`/api/relationships/${encodeURIComponent(name)}`, { method: 'DELETE' });
        toast('Relationship deleted', 'success');
        await loadRelationships();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

let _allEntities = [];
let _currentGroup = '';

window.filterByGroup = function() {
    _currentGroup = $('#entity-group-filter').value;
    loadEntities();
};

async function loadEntities() {
    const list = $('#entity-list');
    showLoading(list);
    try {
        const url = _currentGroup ? `/api/entity-types?group=${encodeURIComponent(_currentGroup)}` : '/api/entity-types';
        const ents = await apiGet(url);
        renderEntityTable(ents);
    } catch (e) {
        list.innerHTML = `<div class="card"><div class="text-sm text-muted">Error loading entities: ${e.message}</div></div>`;
    }
}

function renderEntityTable(entities) {
    _allEntities = entities;
    const list = $('#entity-list');
    if (!entities || entities.length === 0) {
        list.innerHTML = '<div class="card"><div class="text-sm text-muted">No entity types found.</div></div>';
        return;
    }
    list.innerHTML = `
        <table><thead><tr>
            <th>Name</th><th>Description</th><th>Group</th><th>Attributes</th><th>Rules</th><th></th>
        </tr></thead><tbody>
            ${entities.map(e => `<tr>
                <td><strong>${esc(e.name)}</strong></td>
                <td class="text-muted">${esc(e.description || '')}</td>
                <td class="text-sm">${e.data_group ? esc(e.data_group) : '<span class="text-muted">—</span>'}</td>
                <td>${(e.attributes || []).length}</td>
                <td>${(e.rules || []).length}</td>
                <td>
                    <button class="btn btn-primary btn-sm" onclick="showEntity('${esc(e.name)}')">View</button>
                    <button class="btn btn-sm" onclick="showEntityForm('${esc(e.name)}')">Edit</button>
                    <button class="btn btn-sm btn-danger" onclick="deleteEntity('${esc(e.name)}')">Delete</button>
                </td>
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
        const e = await apiGet(`/api/entity-types/${encodeURIComponent(name)}`);
        const ruleNames = e.rules || [];
        let rulesHtml = '';
        if (ruleNames.length > 0) {
            const allRules = await apiGet(`/api/rules?entity=${encodeURIComponent(e.name)}`).catch(() => []);
            rulesHtml = allRules.length > 0 ? `
                <table><thead><tr><th>Name</th><th>Condition</th><th>Action</th><th>Priority</th><th>State</th><th></th></tr></thead><tbody>
                    ${allRules.map(r => `<tr>
                        <td><strong>${esc(r.name)}</strong></td>
                        <td class="text-muted">${esc(r.condition_nl || '')}</td>
                        <td class="text-muted">${esc(r.action_nl || '')}</td>
                        <td>${r.priority || 100}</td>
                        <td class="text-sm">${esc(r.state || 'draft')}</td>
                        <td>
                            <button class="btn btn-sm" onclick="showRuleForm('${esc(r.name)}','${esc(e.name)}')">Edit</button>
                            <button class="btn btn-sm btn-danger" onclick="deleteRule('${esc(r.name)}','${esc(e.name)}')">Delete</button>
                        </td>
                    </tr>`).join('')}
                </tbody></table>` : '<div class="text-sm text-muted">No rules found.</div>';
        } else {
            rulesHtml = '<div class="text-sm text-muted">None</div>';
        }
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
                    ${e.attributes.map(a => `<tr><td>${esc(a.name)}</td><td>${esc(a.data_type || 'string')}</td><td>${a.required ? 'Yes' : 'No'}</td></tr>`).join('')}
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
                <div class="card-header">Business Rules (${ruleNames.length}) <button class="btn btn-sm" onclick="showRuleForm(null,'${esc(e.name)}')" style="float:right">+ New Rule</button></div>
                ${rulesHtml}
            </div>
        `;
    } catch (err) {
        el.innerHTML = `<div class="card"><div class="text-sm text-muted">Error: ${err.message}</div></div>`;
    }
}

window.showEntityForm = async function(name) {
    const existing = document.getElementById('entity-form');
    if (existing) existing.remove();
    let entity = { name: '', description: '', domain: '', parent_entity_type: '', attributes: [] };
    if (name) {
        try { entity = await apiGet(`/api/entity-types/${encodeURIComponent(name)}`); } catch (e) { toast('Error loading entity', 'error'); return; }
    }
    const attrsHtml = (entity.attributes || []).map((a, i) => `
        <div class="form-row" style="display:flex;gap:.5rem;margin-bottom:.3rem;align-items:center">
            <input class="attr-name" value="${esc(a.name)}" placeholder="Name" style="flex:2;width:auto;min-width:120px">
            <select class="attr-type" style="width:auto"><option value="string"${a.data_type === 'string' ? ' selected' : ''}>string</option><option value="integer"${a.data_type === 'integer' ? ' selected' : ''}>integer</option><option value="boolean"${a.data_type === 'boolean' ? ' selected' : ''}>boolean</option><option value="float"${a.data_type === 'float' ? ' selected' : ''}>float</option><option value="date"${a.data_type === 'date' ? ' selected' : ''}>date</option><option value="text"${a.data_type === 'text' ? ' selected' : ''}>text</option></select>
            <label style="display:flex;align-items:center;gap:.2rem;white-space:nowrap;font-size:.8rem;margin:0"><input type="checkbox" class="attr-req" ${a.required ? 'checked' : ''} style="width:auto">Req</label>
            <button class="btn btn-sm btn-danger" onclick="this.parentElement.remove()" style="width:auto">×</button>
        </div>`).join('');
    const html = `
        <div class="modal-overlay" id="entity-form">
            <div class="modal">
                <h3>${name ? 'Edit' : 'New'} Entity Type</h3>
                <div class="form-group"><label>Name</label><input id="ef-name" value="${esc(entity.name)}" ${name ? 'readonly' : ''}></div>
                <div class="form-group"><label>Description</label><textarea id="ef-desc" rows="2">${esc(entity.description || '')}</textarea></div>
                <div class="form-group"><label>Domain</label><input id="ef-domain" value="${esc(entity.domain || '')}"></div>
                <div class="form-group"><label>Parent Entity Type</label><input id="ef-parent" value="${esc(entity.parent_entity_type || '')}"></div>
                <div class="form-group">
                    <label>Attributes</label>
                    <div id="ef-attrs">${attrsHtml}</div>
                    <button class="btn btn-sm" onclick="addEntityAttr()" style="margin-top:.3rem">+ Add Attribute</button>
                </div>
                <div class="flex gap-1 mt-1">
                    <button class="btn btn-primary" onclick="saveEntity('${esc(entity.name)}')">Save</button>
                    <button class="btn" onclick="closeModal('entity-form')">Cancel</button>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', html);
};

window.addEntityAttr = function() {
    const div = document.createElement('div');
    div.className = 'form-row';
    div.style.cssText = 'display:flex;gap:.5rem;margin-bottom:.3rem;align-items:center';
    div.innerHTML = `
        <input class="attr-name" placeholder="Name" style="flex:2;width:auto;min-width:120px">
        <select class="attr-type" style="width:auto"><option value="string">string</option><option value="integer">integer</option><option value="boolean">boolean</option><option value="float">float</option><option value="date">date</option><option value="text">text</option></select>
        <label style="display:flex;align-items:center;gap:.2rem;white-space:nowrap;font-size:.8rem;margin:0"><input type="checkbox" class="attr-req" style="width:auto">Req</label>
        <button class="btn btn-sm btn-danger" onclick="this.parentElement.remove()" style="width:auto">×</button>
    `;
    document.getElementById('ef-attrs').appendChild(div);
};

window.saveEntity = async function(name) {
    const attrEls = document.querySelectorAll('#ef-attrs .form-row');
    const attributes = Array.from(attrEls).map(row => ({
        name: row.querySelector('.attr-name').value,
        data_type: row.querySelector('.attr-type').value,
        required: row.querySelector('.attr-req').checked
    })).filter(a => a.name);
    const data = {
        name: document.getElementById('ef-name').value,
        description: document.getElementById('ef-desc').value,
        domain: document.getElementById('ef-domain').value || null,
        parent_entity_type: document.getElementById('ef-parent').value || null,
        attributes
    };
    try {
        if (name) {
            await api(`/api/entity-types/${encodeURIComponent(name)}`, { method: 'PUT', body: JSON.stringify(data) });
        } else {
            await api('/api/entity-types', { method: 'POST', body: JSON.stringify(data) });
        }
        toast('Entity saved', 'success');
        closeModal('entity-form');
        await loadEntities();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

window.deleteEntity = async function(name) {
    if (!confirm(`Delete entity type "${name}"? This will soft-delete it.`)) return;
    try {
        await api(`/api/entity-types/${encodeURIComponent(name)}`, { method: 'DELETE' });
        toast('Entity deleted', 'success');
        await loadEntities();
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

window.showRuleForm = async function(name, entityName) {
    const existing = document.getElementById('rule-form');
    if (existing) existing.remove();
    let rule = { name: '', condition_nl: '', action_nl: '', applies_to_entity_types: [], priority: 100, state: 'draft' };
    if (name) {
        try {
            rule = await apiGet(`/api/rules/${encodeURIComponent(name)}`);
        } catch (e) { toast('Error loading rule', 'error'); return; }
    }
    const appliedEntities = rule.applies_to_entity_types || (entityName ? [entityName] : []);
    const html = `
        <div class="modal-overlay" id="rule-form">
            <div class="modal">
                <h3>${name ? 'Edit' : 'New'} Business Rule</h3>
                <div class="form-group"><label>Name</label><input id="rf-name" value="${esc(rule.name)}" ${name ? 'readonly' : ''}></div>
                <div class="form-group"><label>Condition (Natural Language)</label><textarea id="rf-cond" rows="3" placeholder="e.g. Customer age must be greater than 18">${esc(rule.condition_nl || '')}</textarea></div>
                <div class="form-group"><label>Action (Natural Language)</label><textarea id="rf-act" rows="3" placeholder="e.g. Reject the order and notify compliance">${esc(rule.action_nl || '')}</textarea></div>
                <div class="form-group"><label>Applies To Entities (comma-separated)</label><input id="rf-entities" value="${esc(appliedEntities.join(', '))}" placeholder="Customer, Order"></div>
                <div class="form-group"><label>Priority (lower = higher)</label><input id="rf-priority" type="number" value="${rule.priority || 100}"></div>
                <div class="form-group"><label>State</label><select id="rf-state">
                    <option value="draft"${(rule.state || 'draft') === 'draft' ? ' selected' : ''}>draft</option>
                    <option value="active"${rule.state === 'active' ? ' selected' : ''}>active</option>
                    <option value="deprecated"${rule.state === 'deprecated' ? ' selected' : ''}>deprecated</option>
                </select></div>
                <div class="flex gap-1 mt-1">
                    <button class="btn btn-primary" onclick="saveRule('${esc(name || '')}','${esc(entityName || '')}')">Save</button>
                    <button class="btn" onclick="closeModal('rule-form')">Cancel</button>
                </div>
            </div>
        </div>
    `;
    document.body.insertAdjacentHTML('beforeend', html);
};

window.saveRule = async function(name, entityName) {
    const entities = document.getElementById('rf-entities').value.split(',').map(s => s.trim()).filter(Boolean);
    const data = {
        name: document.getElementById('rf-name').value,
        condition_nl: document.getElementById('rf-cond').value,
        action_nl: document.getElementById('rf-act').value,
        applies_to_entity_types: entities,
        priority: parseInt(document.getElementById('rf-priority').value) || 100,
        state: document.getElementById('rf-state').value
    };
    try {
        if (name) {
            await api(`/api/rules/${encodeURIComponent(name)}`, { method: 'PUT', body: JSON.stringify(data) });
        } else {
            await api('/api/rules', { method: 'POST', body: JSON.stringify(data) });
        }
        toast('Rule saved', 'success');
        closeModal('rule-form');
        if (entityName) showEntity(entityName);
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

window.deleteRule = async function(name, entityName) {
    if (!confirm(`Delete rule "${name}"?`)) return;
    try {
        await api(`/api/rules/${encodeURIComponent(name)}`, { method: 'DELETE' });
        toast('Rule deleted', 'success');
        if (entityName) showEntity(entityName);
    } catch (e) {
        toast(`Error: ${e.message}`, 'error');
    }
};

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
let _allDataSources = [];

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
        _allDataSources = await apiGet('/api/datasources');
        if (!_allDataSources || _allDataSources.length === 0) {
            list.innerHTML = '<div class="card"><div class="text-sm text-muted">No datasources configured.</div></div>';
            return;
        }
        list.innerHTML = `
            <table><thead><tr>
                <th>Name</th><th>Provider</th><th>Group</th><th>Last Scan</th><th>Status</th><th></th>
            </tr></thead><tbody>
                ${_allDataSources.map(s => `<tr>
                    <td><strong>${esc(s.name)}</strong></td>
                    <td><span class="badge badge-ok">${esc(s.provider)}</span></td>
                    <td class="text-sm">${s.group ? esc(s.group) : '<span class="text-muted">—</span>'}</td>
                    <td class="text-sm text-muted">${s.last_scan_at ? new Date(s.last_scan_at).toLocaleString() : 'Never'}</td>
                    <td><span class="badge badge-ok">Enabled</span></td>
                    <td>
                        <button class="btn btn-primary btn-sm" onclick="scanDatasource('${s.id}')">Scan</button>
                        <button class="btn btn-sm" onclick="editDatasource('${s.id}')">Edit</button>
                        <button class="btn btn-danger btn-sm" onclick="deleteDatasource('${s.id}')">Delete</button>
                    </td>
                </tr>`).join('')}
            </tbody></table>
        `;
    } catch (e) {
        list.innerHTML = `<div class="card"><div class="text-sm text-muted">Error: ${e.message}</div></div>`;
    }
}

window.editDatasource = async function(id) {
    try {
        const source = await apiGet(`/api/datasources/${id}`);
        console.log('editDatasource source:', JSON.stringify(source));
        showAddDatasource(source, id);
    } catch (e) {
        console.log('editDatasource fetch failed:', e.message);
        const cached = _allDataSources.find(s => s.id === id);
        if (cached) { console.log('editDatasource using cached:', JSON.stringify(cached)); showAddDatasource(cached, id); return; }
        toast('Failed to load datasource: ' + e.message, 'error');
    }
};

window.showAddDatasource = function(existing) {
    const list = $('#ds-list');
    const isEdit = !!existing;
    const e = existing || {};

    // remove existing form if any
    const old = document.getElementById('ds-form');
    if (old) old.remove();

    function field(tag, id, label, placeholder, extra) {
        const g = document.createElement('div');
        g.className = 'form-group';
        const lb = document.createElement('label');
        lb.innerHTML = label;
        g.appendChild(lb);
        const el = document.createElement(tag);
        el.id = id;
        if (placeholder) el.placeholder = placeholder;
        if (extra) Object.assign(el, extra);
        g.appendChild(el);
        return g;
    }
    function checkbox(id, label, checked) {
        const lb = document.createElement('label');
        lb.className = 'form-group';
        lb.style.cssText = 'flex-direction:row;align-items:center;gap:.5rem';
        const cb = document.createElement('input');
        cb.type = 'checkbox';
        cb.id = id;
        if (checked) cb.checked = true;
        lb.appendChild(cb);
        lb.appendChild(document.createTextNode(label));
        return lb;
    }
    function fieldset(legend, children) {
        const fs = document.createElement('fieldset');
        fs.style.cssText = 'border:1px solid #2a2d3a;border-radius:4px;padding:1rem;margin-bottom:1rem';
        const lg = document.createElement('legend');
        lg.style.cssText = 'padding:0 .5rem;font-weight:600';
        lg.textContent = legend;
        fs.appendChild(lg);
        children.forEach(c => fs.appendChild(c));
        return fs;
    }

    const form = document.createElement('div');
    form.className = 'card';
    form.id = 'ds-form';

    const hdr = document.createElement('div');
    hdr.className = 'card-header';
    hdr.textContent = isEdit ? 'Edit Datasource' : 'New Datasource';
    form.appendChild(hdr);

    // Basic
    const nameField = field('input', 'ds-name', 'Name', 'My Database');
    if (isEdit) nameField.querySelector('input').value = e.name || '';

    const provField = field('select', 'ds-provider', 'Provider');
    const sel = provField.querySelector('select');
    ['postgres','mysql','sqlserver','oracle','mongodb','sqlite'].forEach(p => {
        const opt = document.createElement('option');
        opt.value = p; opt.textContent = {postgres:'PostgreSQL',mysql:'MySQL',sqlserver:'SQL Server',oracle:'Oracle',mongodb:'MongoDB',sqlite:'SQLite'}[p];
        if (isEdit && p === e.provider) opt.selected = true;
        sel.appendChild(opt);
    });

    const connField = field('input', 'ds-conn', 'Connection String', 'Host=...;Database=');
    if (isEdit) connField.querySelector('input').value = e.connection_string || '';

    const grpField = field('input', 'ds-group', 'Group', 'e.g. ecommerce, hr');
    if (isEdit) grpField.querySelector('input').value = e.group || '';

    form.appendChild(fieldset('Basic', [nameField, provField, connField, grpField]));

    // Schema Filtering
    const schemaField = field('input', 'ds-schema', 'Schema', 'public');
    if (isEdit) schemaField.querySelector('input').value = e.schema || '';

    const incField = field('input', 'ds-include', 'Include Tables', 'users, orders');
    if (isEdit) incField.querySelector('input').value = (e.include_tables || []).join(', ');

    const excField = field('input', 'ds-exclude', 'Exclude Tables', 'temp_*, log_*');
    if (isEdit) excField.querySelector('input').value = (e.exclude_tables || []).join(', ');

    form.appendChild(fieldset('Schema Filtering', [schemaField, incField, excField]));

    // Scan Options
    form.appendChild(fieldset('Scan Options', [
        checkbox('ds-views', 'Scan Views', isEdit && e.scan_views),
        checkbox('ds-procedures', 'Scan Procedures', isEdit && e.scan_procedures),
        checkbox('ds-drift', 'Drift Scan Enabled', isEdit ? e.drift_scan_enabled !== false : true)
    ]));

    // Advanced
    const filtField = field('input', 'ds-filters', 'Custom Filters', 'deleted_at IS NULL');
    if (isEdit) filtField.querySelector('input').value = e.custom_filters || '';

    const qField = field('textarea', 'ds-queries', 'Custom Queries');
    if (isEdit) qField.querySelector('textarea').value = e.custom_queries ? JSON.stringify(e.custom_queries, null, 2) : '';

    form.appendChild(fieldset('Advanced', [filtField, qField]));

    // Buttons
    const btnRow = document.createElement('div');
    btnRow.style.cssText = 'display:flex;gap:.5rem';

    const saveBtn = document.createElement('button');
    saveBtn.className = 'btn btn-primary';
    saveBtn.textContent = 'Save';
    saveBtn.onclick = () => submitDatasource(isEdit ? e.id : '');
    btnRow.appendChild(saveBtn);

    const cancelBtn = document.createElement('button');
    cancelBtn.className = 'btn btn-sm';
    cancelBtn.textContent = 'Cancel';
    cancelBtn.onclick = () => form.remove();
    btnRow.appendChild(cancelBtn);

    form.appendChild(btnRow);

    list.parentNode.insertBefore(form, list);
};

window.submitDatasource = async function(id) {
    const name = $('#ds-name').value.trim();
    const provider = $('#ds-provider').value;
    const conn = $('#ds-conn').value.trim();
    const group = $('#ds-group').value.trim() || null;
    const schema = $('#ds-schema').value.trim() || null;
    const includeTables = $('#ds-include').value.split(',').map(s => s.trim()).filter(Boolean);
    const excludeTables = $('#ds-exclude').value.split(',').map(s => s.trim()).filter(Boolean);
    const scanViews = $('#ds-views').checked;
    const scanProcedures = $('#ds-procedures').checked;
    const driftScanEnabled = $('#ds-drift').checked;
    const customFilters = $('#ds-filters').value.trim() || null;
    let customQueries = null;
    try {
        const q = $('#ds-queries').value.trim();
        if (q) customQueries = JSON.parse(q);
    } catch { toast('Custom Queries must be valid JSON', 'error'); return; }
    if (!name || !conn) { toast('Name and connection string required', 'error'); return; }
    try {
        const body = { name, provider, connection_string: conn, group, schema, include_tables: includeTables.length ? includeTables : null, exclude_tables: excludeTables.length ? excludeTables : null, scan_views: scanViews, scan_procedures: scanProcedures, drift_scan_enabled: driftScanEnabled, custom_filters: customFilters, custom_queries: customQueries };
        if (id) body.id = id;
        const method = id ? 'PUT' : 'POST';
        await api(id ? `/api/datasources/${id}` : '/api/datasources', { method, body: JSON.stringify(body) });
        toast(id ? 'Datasource updated' : 'Datasource created', 'success');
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
                <div class="mt-1"><button class="btn btn-primary" onclick="suggestDatasource('${id}')">Suggest Entities</button></div>
                <div class="json-display mt-1">${esc(JSON.stringify(data, null, 2))}</div>
            </div>
        `;
        toast('Scan complete', 'success');
    } catch (e) {
        result.innerHTML = `<div class="card"><div class="text-sm text-muted">Scan error: ${e.message}</div></div>`;
    }
};

window.suggestDatasource = async function(id) {
    const result = $('#ds-scan-result');
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Suggesting entities via LLM...</div>';
    try {
        const data = await apiPost(`/api/datasources/${id}/suggest`);
        result.innerHTML = `
            <div class="card">
                <div class="card-header">Suggestions from LLM</div>
                <div class="text-sm">Entities: ${(data.entities || []).length} | Relationships: ${(data.relationships || []).length}</div>
                <div class="mt-1 flex gap-1">
                    <button class="btn btn-primary" onclick="applySuggest('${id}', 'append')">Apply (Append)</button>
                    <button class="btn btn-danger" onclick="applySuggest('${id}', 'replace')">Apply (Replace Group)</button>
                </div>
                <div class="json-display mt-1">${esc(JSON.stringify(data, null, 2))}</div>
            </div>
        `;
        toast('Suggestions ready', 'success');
    } catch (e) {
        result.innerHTML = `<div class="card"><div class="text-sm text-muted">Suggest error: ${e.message}</div></div>`;
    }
};

window.applySuggest = async function(id, mode) {
    const msg = mode === 'replace'
        ? 'Replace mode: all existing entities and relationships with this data group will be deleted before applying. Continue?'
        : 'Apply these suggestions to the ontology? This will create new entity types and relationships.';
    if (!confirm(msg)) return;
    const result = $('#ds-scan-result');
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Applying...</div>';
    try {
        const data = await apiPost(`/api/datasources/${id}/suggest/apply${mode === 'replace' ? '?mode=replace' : ''}`);
        result.innerHTML = `
            <div class="card">
                <div class="card-header">Applied to Ontology</div>
                <div class="text-sm">${(data.applied || []).length} items created</div>
                <div class="json-display mt-1">${esc(JSON.stringify(data, null, 2))}</div>
            </div>
        `;
        toast('Applied successfully', 'success');
    } catch (e) {
        result.innerHTML = `<div class="card"><div class="text-sm text-muted">Apply error: ${e.message}</div></div>`;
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
let _graphGroup = '';

async function renderGraph(el) {
    el.innerHTML = `
        <div class="page-header"><h1>Ontology Graph</h1></div>
        <div class="card">
            <div class="form-group" style="width:220px">
                <label>Group</label>
                <select id="graph-group-filter" onchange="_graphGroup=this.value;drawGraph()">
                    <option value="">All groups</option>
                </select>
            </div>
        </div>
        <canvas id="graph-canvas"></canvas>
    `;
    const groups = await apiGet('/api/datasources/groups').catch(() => []);
    const sel = $('#graph-group-filter');
    groups.forEach(g => {
        const opt = document.createElement('option');
        opt.value = g; opt.textContent = g;
        sel.appendChild(opt);
    });
    await drawGraph();
}

async function drawGraph() {
    const canvas = $('#graph-canvas');
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    const rect = canvas.parentElement.getBoundingClientRect();
    canvas.width = canvas.clientWidth || 800;
    canvas.height = 600;

    // ---- transform state ----
    let offsetX = 0, offsetY = 0, scale = 1;
    let nodes = [], edges = [];
    let dragNode = null, panning = false, dragStartX, dragStartY, dragOrigX, dragOrigY;
    let hoveredNode = null;

    function screenToCanvas(sx, sy) {
        return {
            x: (sx - canvas.width / 2 - offsetX) / scale + canvas.width / 2,
            y: (sy - canvas.height / 2 - offsetY) / scale + canvas.height / 2
        };
    }

    function findNode(sx, sy) {
        const p = screenToCanvas(sx, sy);
        return nodes.find(n => Math.sqrt((n.x - p.x) ** 2 + (n.y - p.y) ** 2) < n.radius * 1.5) || null;
    }

    function redraw() {
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.save();
        ctx.translate(offsetX + canvas.width / 2, offsetY + canvas.height / 2);
        ctx.scale(scale, scale);
        ctx.translate(-canvas.width / 2, -canvas.height / 2);

        // edges
        ctx.strokeStyle = '#2a2d3a';
        ctx.lineWidth = 1.5 / scale;
        ctx.font = `${Math.max(8, 11 / scale)}px sans-serif`;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'bottom';
        for (const e of edges) {
            const from = nodes.find(n => n.id === e.from);
            const to = nodes.find(n => n.id === e.to);
            if (!from || !to) continue;
            ctx.beginPath();
            ctx.moveTo(from.x, from.y);
            ctx.lineTo(to.x, to.y);
            ctx.stroke();
            const mx = (from.x + to.x) / 2, my = (from.y + to.y) / 2;
            ctx.fillStyle = '#8b8fa3';
            ctx.fillText(e.label, mx, my - 4 / scale);
        }

        // nodes
        for (const n of nodes) {
            ctx.beginPath();
            ctx.arc(n.x, n.y, n.radius, 0, Math.PI * 2);
            ctx.fillStyle = n === dragNode ? 'rgba(99,102,241,.35)' : 'rgba(99,102,241,.15)';
            ctx.fill();
            ctx.strokeStyle = n === dragNode ? '#818cf8' : '#6366f1';
            ctx.lineWidth = n === dragNode ? 3 / scale : 2 / scale;
            ctx.stroke();
            ctx.fillStyle = '#e1e4ed';
            ctx.font = `${Math.max(8, 12 / scale)}px sans-serif`;
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.fillText(n.label, n.x, n.y);
        }

        ctx.restore();
    }

    async function loadGraph() {
        try {
            const eg = _graphGroup ? `?group=${encodeURIComponent(_graphGroup)}` : '';
            const rg = _graphGroup ? `?group=${encodeURIComponent(_graphGroup)}` : '';
            const [entities, relationships] = await Promise.all([
                apiGet(`/api/entity-types${eg}`).catch(() => []),
                apiGet(`/api/relationships${rg}`).catch(() => [])
            ]);
            if (!entities || entities.length === 0) {
                ctx.fillStyle = '#8b8fa3';
                ctx.font = '14px sans-serif';
                ctx.textAlign = 'center';
                ctx.textBaseline = 'middle';
                ctx.clearRect(0, 0, canvas.width, canvas.height);
                ctx.fillText('No entities found', canvas.width / 2, canvas.height / 2);
                return;
            }

            nodes = entities.map((e, i) => ({
                id: e.name, label: e.name,
                x: 100 + Math.random() * (canvas.width - 200),
                y: 100 + Math.random() * (canvas.height - 200),
                radius: 25 + Math.min(15, (e.attributes || []).length * 3)
            }));
            edges = (relationships || []).map(r => ({
                from: r.source_entity_type,
                to: r.target_entity_type,
                label: r.name
            }));

            // force-directed layout
            for (let iter = 0; iter < 80; iter++) {
                for (const n of nodes) {
                    for (const other of nodes) {
                        if (other === n) continue;
                        const dx = n.x - other.x, dy = n.y - other.y;
                        const dist = Math.max(1, Math.sqrt(dx * dx + dy * dy));
                        const force = 5000 / (dist * dist);
                        n.x += (dx / dist) * force;
                        n.y += (dy / dist) * force;
                    }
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
                for (const n of nodes) {
                    n.x += (canvas.width / 2 - n.x) * 0.005;
                    n.y += (canvas.height / 2 - n.y) * 0.005;
                }
            }

            offsetX = 0; offsetY = 0; scale = 1;
            redraw();
        } catch (e) {
            ctx.fillStyle = '#ef4444';
            ctx.font = '14px sans-serif';
            ctx.textAlign = 'center';
            ctx.textBaseline = 'middle';
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            ctx.fillText(`Error: ${e.message}`, canvas.width / 2, canvas.height / 2);
        }
    }

    // ---- attach events ----
    canvas.onwheel = function(ev) {
        ev.preventDefault();
        const r = canvas.getBoundingClientRect();
        const mx = ev.clientX - r.left, my = ev.clientY - r.top;
        const zoom = ev.deltaY < 0 ? 1.12 : 1 / 1.12;
        const newScale = Math.max(0.2, Math.min(5, scale * zoom));
        // zoom toward cursor
        offsetX = mx - (mx - offsetX) * (newScale / scale);
        offsetY = my - (my - offsetY) * (newScale / scale);
        scale = newScale;
        redraw();
    };

    canvas.onmousedown = function(ev) {
        const r = canvas.getBoundingClientRect();
        const mx = ev.clientX - r.left, my = ev.clientY - r.top;
        const found = findNode(mx, my);
        if (found) {
            dragNode = found;
            dragStartX = mx; dragStartY = my;
            dragOrigX = found.x; dragOrigY = found.y;
            canvas.style.cursor = 'grabbing';
        } else {
            panning = true;
            dragStartX = mx; dragStartY = my;
            dragOrigX = offsetX; dragOrigY = offsetY;
            canvas.style.cursor = 'grabbing';
        }
    };

    canvas.onmousemove = function(ev) {
        const r = canvas.getBoundingClientRect();
        const mx = ev.clientX - r.left, my = ev.clientY - r.top;
        if (dragNode) {
            const orig = screenToCanvas(dragStartX, dragStartY);
            const cur = screenToCanvas(mx, my);
            dragNode.x = dragOrigX + (cur.x - orig.x);
            dragNode.y = dragOrigY + (cur.y - orig.y);
            redraw();
        } else if (panning) {
            offsetX = dragOrigX + (mx - dragStartX);
            offsetY = dragOrigY + (my - dragStartY);
            redraw();
        } else {
            const found = findNode(mx, my);
            if (found !== hoveredNode) {
                hoveredNode = found;
                canvas.title = found ? found.label : '';
            }
            canvas.style.cursor = found ? 'grab' : 'default';
        }
    };

    canvas.onmouseup = canvas.onmouseleave = function() {
        if (dragNode) {
            dragNode = null;
            canvas.style.cursor = 'default';
            redraw();
        }
        if (panning) {
            panning = false;
            canvas.style.cursor = 'default';
        }
    };

    await loadGraph();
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

// ════════════════════════════════════════════
// Chat (LLM Graph Editor)
// ════════════════════════════════════════════
async function renderChat(el) {
    el.innerHTML = `
        <div class="page-header"><h1>Chat Graph Editor</h1></div>
        <div class="card">
            <p class="text-sm text-muted" style="margin-bottom:1rem">Describe what you want to change in the ontology — add entities, relationships, rules, or modify existing ones.</p>
            <div id="chat-messages" style="max-height:400px;overflow-y:auto;margin-bottom:.75rem"></div>
            <div class="flex gap-1">
                <input type="text" id="chat-input" placeholder="e.g. Add a Product entity with name, price attributes" style="flex:1" onkeydown="if(event.key==='Enter') sendChatMessage()">
                <button class="btn btn-primary" onclick="sendChatMessage()">Send</button>
            </div>
        </div>
        <div id="chat-result"></div>
    `;
    addChatMessage('assistant', 'Hi! I can help you edit the ontology graph. Try something like:\n\n' +
        '• "Add a Product entity with attributes: name (text), price (decimal)"\n' +
        '• "Create a relationship: Customer places Order"\n' +
        '• "Delete the entity OldEntity"\n' +
        '• "Add a rule: if order total > 10000, require manager approval"');
}

window.addChatMessage = function(role, text) {
    const container = $('#chat-messages');
    if (!container) return;
    const div = document.createElement('div');
    div.style.cssText = 'padding:.5rem .75rem;margin-bottom:.5rem;border-radius:var(--radius);font-size:.875rem;' +
        (role === 'user' ? 'background:var(--primary);color:#fff;text-align:right' : 'background:var(--surface);border:1px solid var(--border)');
    div.textContent = (role === 'user' ? 'You: ' : 'AI: ') + text;
    container.appendChild(div);
    container.scrollTop = container.scrollHeight;
};

window.sendChatMessage = async function() {
    const input = $('#chat-input');
    const msg = input?.value?.trim();
    if (!msg) return;
    input.value = '';
    addChatMessage('user', msg);
    const result = $('#chat-result');
    result.innerHTML = '<div class="loading"><div class="spinner"></div>Processing...</div>';
    try {
        const data = await apiPost('/api/chat/graph', { message: msg });
        result.innerHTML = '';
        if (data.reply) addChatMessage('assistant', data.reply);
        if (data.applied && data.applied.length) {
            const list = data.applied.map(a => '<li>' + esc(a) + '</li>').join('');
            addChatMessage('assistant', '✅ Changes applied:\n' + data.applied.join('\n'));
        }
        if (data.errors && data.errors.length) {
            addChatMessage('assistant', '❌ Errors:\n' + data.errors.join('\n'));
        }
    } catch (e) {
        result.innerHTML = '';
        addChatMessage('assistant', 'Error: ' + e.message);
    }
};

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
        ontology_get_entities: () => apiGet('/api/entity-types'),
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
document.addEventListener('DOMContentLoaded', () => {
    updateAuthUI();
    if (!isLoggedIn()) showLoginModal();
    initRouter();
});
