const CATEGORIES = [
  { value: "SalesforceAccess", label: "Salesforce Access", color: "var(--series-blue)" },
  { value: "PolicyException", label: "Policy Exception", color: "var(--series-green)" },
  { value: "ClaimsSupport", label: "Claims Support", color: "var(--series-magenta)" },
  { value: "ItHardware", label: "IT Hardware", color: "var(--series-yellow)" },
  { value: "TrainingRequest", label: "Training Request", color: "var(--series-aqua)" },
  { value: "Other", label: "Other", color: "var(--series-orange)" },
];

const PRIORITIES = [
  { value: "Low", label: "Low" },
  { value: "Medium", label: "Medium" },
  { value: "High", label: "High" },
  { value: "Urgent", label: "Urgent" },
];

const STATUSES = [
  { value: "New", label: "New" },
  { value: "InProgress", label: "In Progress" },
  { value: "OnHold", label: "On Hold" },
  { value: "Resolved", label: "Resolved" },
  { value: "Closed", label: "Closed" },
];

const categoryLabel = (v) => CATEGORIES.find((c) => c.value === v)?.label ?? v;
const priorityLabel = (v) => PRIORITIES.find((p) => p.value === v)?.label ?? v;
const statusLabel = (v) => STATUSES.find((s) => s.value === v)?.label ?? v;

const el = (id) => document.getElementById(id);

const state = {
  requests: [],
  filters: { status: "", category: "", priority: "", search: "" },
};

function populateSelect(select, options, includeBlank, blankLabel) {
  select.innerHTML = "";
  if (includeBlank) {
    const opt = document.createElement("option");
    opt.value = "";
    opt.textContent = blankLabel;
    select.appendChild(opt);
  }
  for (const o of options) {
    const opt = document.createElement("option");
    opt.value = o.value;
    opt.textContent = o.label;
    select.appendChild(opt);
  }
}

function initSelects() {
  populateSelect(el("filter-status"), STATUSES, true, "All statuses");
  populateSelect(el("filter-category"), CATEGORIES, true, "All categories");
  populateSelect(el("filter-priority"), PRIORITIES, true, "All priorities");
  populateSelect(el("form-category"), CATEGORIES, false);
  populateSelect(el("form-priority"), PRIORITIES, false);
  populateSelect(el("form-status"), STATUSES, false);
}

async function api(path, options) {
  const res = await fetch(`/api${path}`, {
    headers: { "Content-Type": "application/json" },
    ...options,
  });
  if (!res.ok) {
    const text = await res.text().catch(() => "");
    throw new Error(text || `Request failed (${res.status})`);
  }
  if (res.status === 204) return null;
  return res.json();
}

function showToast(message) {
  const toast = el("toast");
  toast.textContent = message;
  toast.classList.remove("hidden");
  setTimeout(() => toast.classList.add("hidden"), 2600);
}

function buildQuery() {
  const params = new URLSearchParams();
  if (state.filters.status) params.set("status", state.filters.status);
  if (state.filters.category) params.set("category", state.filters.category);
  if (state.filters.priority) params.set("priority", state.filters.priority);
  if (state.filters.search) params.set("search", state.filters.search);
  const qs = params.toString();
  return qs ? `?${qs}` : "";
}

async function loadRequests() {
  const tbody = el("requests-body");
  tbody.innerHTML = `<tr><td colspan="8" class="empty-state">Loading requests…</td></tr>`;
  try {
    state.requests = await api(`/requests${buildQuery()}`);
    renderTable();
  } catch (err) {
    tbody.innerHTML = `<tr><td colspan="8" class="empty-state">Failed to load requests: ${err.message}</td></tr>`;
  }
}

async function loadStats() {
  try {
    const stats = await api("/requests/stats");
    el("stat-total").textContent = stats.total;
    const open = (stats.byStatus["New"] || 0) + (stats.byStatus["InProgress"] || 0) + (stats.byStatus["OnHold"] || 0);
    el("stat-open").textContent = open;
    el("stat-urgent").textContent = stats.byPriority["Urgent"] || 0;
    const resolved = (stats.byStatus["Resolved"] || 0) + (stats.byStatus["Closed"] || 0);
    el("stat-resolved").textContent = resolved;
    renderCategoryChart(stats.byCategory, stats.total);
  } catch (err) {
    showToast(`Failed to load statistics: ${err.message}`);
  }
}

function renderCategoryChart(byCategory, total) {
  const container = el("category-chart");
  container.innerHTML = "";
  const max = Math.max(1, ...CATEGORIES.map((c) => byCategory[c.value] || 0));

  for (const cat of CATEGORIES) {
    const count = byCategory[cat.value] || 0;
    const row = document.createElement("div");
    row.className = "bar-row";

    const name = document.createElement("span");
    name.className = "bar-name";
    name.textContent = cat.label;

    const track = document.createElement("div");
    track.className = "bar-track";
    const fill = document.createElement("div");
    fill.className = "bar-fill";
    fill.style.width = `${(count / max) * 100}%`;
    fill.style.background = cat.color;
    track.appendChild(fill);

    const countEl = document.createElement("span");
    countEl.className = "bar-count";
    countEl.textContent = count;

    row.append(name, track, countEl);
    container.appendChild(row);
  }

  container.setAttribute("aria-label", `Bar chart of ${total} requests by category`);
}

function priorityClass(v) {
  return `priority-${v.toLowerCase()}`;
}

function renderTable() {
  const tbody = el("requests-body");
  tbody.innerHTML = "";

  if (state.requests.length === 0) {
    tbody.innerHTML = `<tr><td colspan="8" class="empty-state">No requests match the current filters.</td></tr>`;
    return;
  }

  for (const r of state.requests) {
    const tr = document.createElement("tr");

    tr.innerHTML = `
      <td class="subject-cell"><strong>${escapeHtml(r.subject)}</strong><span>${escapeHtml(r.description).slice(0, 80)}${r.description.length > 80 ? "…" : ""}</span></td>
      <td>${escapeHtml(r.agentName)}</td>
      <td>${escapeHtml(r.countyOffice)}</td>
      <td>${categoryLabel(r.category)}</td>
      <td><span class="pill ${priorityClass(r.priority)}"><span class="pill-dot"></span>${priorityLabel(r.priority)}</span></td>
      <td><span class="pill status-pill">${statusLabel(r.status)}</span></td>
      <td>${new Date(r.updatedAt).toLocaleDateString()}</td>
      <td class="row-actions"><button class="btn-link" data-edit="${r.id}">Edit</button></td>
    `;

    tbody.appendChild(tr);
  }

  tbody.querySelectorAll("[data-edit]").forEach((btn) => {
    btn.addEventListener("click", () => openModal(Number(btn.dataset.edit)));
  });
}

function escapeHtml(str) {
  const div = document.createElement("div");
  div.textContent = str ?? "";
  return div.innerHTML;
}

function openModal(id) {
  const modal = el("request-modal");
  const isEdit = Boolean(id);
  el("modal-title").textContent = isEdit ? "Edit Request" : "New Request";
  el("form-id").value = id ?? "";
  el("form-delete").classList.toggle("hidden", !isEdit);
  el("form-status-wrap").classList.toggle("hidden", !isEdit);
  el("form-assignedTo-wrap").classList.toggle("hidden", !isEdit);
  el("form-resolutionNotes-wrap").classList.toggle("hidden", !isEdit);

  if (isEdit) {
    const r = state.requests.find((x) => x.id === id);
    el("form-agentName").value = r.agentName;
    el("form-countyOffice").value = r.countyOffice;
    el("form-subject").value = r.subject;
    el("form-description").value = r.description;
    el("form-category").value = r.category;
    el("form-priority").value = r.priority;
    el("form-status").value = r.status;
    el("form-assignedTo").value = r.assignedTo ?? "";
    el("form-resolutionNotes").value = r.resolutionNotes ?? "";
  } else {
    el("request-form").reset();
    el("form-category").value = CATEGORIES[0].value;
    el("form-priority").value = "Medium";
  }

  modal.classList.remove("hidden");
}

function closeModal() {
  el("request-modal").classList.add("hidden");
}

async function handleSubmit(e) {
  e.preventDefault();
  const id = el("form-id").value;
  const payload = {
    agentName: el("form-agentName").value.trim(),
    countyOffice: el("form-countyOffice").value.trim(),
    subject: el("form-subject").value.trim(),
    description: el("form-description").value.trim(),
    category: el("form-category").value,
    priority: el("form-priority").value,
  };

  try {
    if (id) {
      payload.status = el("form-status").value;
      payload.assignedTo = el("form-assignedTo").value.trim() || null;
      payload.resolutionNotes = el("form-resolutionNotes").value.trim() || null;
      await api(`/requests/${id}`, { method: "PUT", body: JSON.stringify(payload) });
      showToast("Request updated");
    } else {
      await api("/requests", { method: "POST", body: JSON.stringify(payload) });
      showToast("Request created");
    }
    closeModal();
    await Promise.all([loadRequests(), loadStats()]);
  } catch (err) {
    showToast(`Save failed: ${err.message}`);
  }
}

async function handleDelete() {
  const id = el("form-id").value;
  if (!id) return;
  if (!confirm("Delete this request? This cannot be undone.")) return;
  try {
    await api(`/requests/${id}`, { method: "DELETE" });
    showToast("Request deleted");
    closeModal();
    await Promise.all([loadRequests(), loadStats()]);
  } catch (err) {
    showToast(`Delete failed: ${err.message}`);
  }
}

function wireEvents() {
  el("new-request-btn").addEventListener("click", () => openModal(null));
  el("modal-close").addEventListener("click", closeModal);
  el("form-cancel").addEventListener("click", closeModal);
  el("request-modal").addEventListener("click", (e) => {
    if (e.target.id === "request-modal") closeModal();
  });
  el("request-form").addEventListener("submit", handleSubmit);
  el("form-delete").addEventListener("click", handleDelete);

  let searchTimeout;
  el("filter-search").addEventListener("input", (e) => {
    clearTimeout(searchTimeout);
    searchTimeout = setTimeout(() => {
      state.filters.search = e.target.value;
      loadRequests();
    }, 300);
  });
  el("filter-status").addEventListener("change", (e) => {
    state.filters.status = e.target.value;
    loadRequests();
  });
  el("filter-category").addEventListener("change", (e) => {
    state.filters.category = e.target.value;
    loadRequests();
  });
  el("filter-priority").addEventListener("change", (e) => {
    state.filters.priority = e.target.value;
    loadRequests();
  });
}

initSelects();
wireEvents();
loadRequests();
loadStats();
