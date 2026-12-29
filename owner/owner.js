if (sessionStorage.getItem("autonex-admin-auth") !== "true" ||
    window.AutoNexApi.currentUser()?.role !== "Admin") {
  window.location.replace("login.html");
}

const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, character => ({
  "&": "&amp;",
  "<": "&lt;",
  ">": "&gt;",
  '"': "&quot;",
  "'": "&#39;"
})[character]);
const money = value => `Rs. ${Number(value || 0).toLocaleString("en-PK")}`;
const state = { route: "dashboard", search: "", bookingFilter: "All", bookingSort: "queue" };
const currentMonth = new Date();
state.financeMonth = `${currentMonth.getFullYear()}-${String(currentMonth.getMonth() + 1).padStart(2, "0")}`;
let apiRepairJobs = [];
let apiMechanics = [];
let apiInventoryItems = [];
let apiDataStatus = "loading";
let apiDataError = "";
let apiRequestSequence = 0;
let apiInventoryStatus = "idle";
let apiInventoryError = "";
let inventoryRequestSequence = 0;
let inventoryEditingId = "";
let inventoryRestockingId = "";
let financeData = null;
let financeStatus = "idle";
let financeError = "";
let financeRequestSequence = 0;
let undoState = null;
let undoStatus = "loading";
let undoError = "";
let adminSearchTimer;
let toastTimer;

const content = document.getElementById("page-content");
const toast = document.getElementById("toast");
const statusClass = status => `status-${String(status).toLowerCase().replace(/[^a-z0-9]+/g, "-")}`;
const statusLabel = status => String(status).replace(/([a-z])([A-Z])/g, "$1 $2");
const statusTag = status => `<span class="status ${statusClass(status)}">${escapeHtml(statusLabel(status))}</span>`;
const pageHeading = (title, description, actions = "") => `
  <div class="page-heading">
    <div><span class="eyebrow">AUTONEX WORKSHOP</span><h1>${escapeHtml(title)}</h1><p>${escapeHtml(description)}</p></div>
    <div class="heading-actions">${actions}</div>
  </div>`;
const metricCard = (label, value, note, icon) => `
  <article class="metric-card"><div class="metric-top"><span>${escapeHtml(label)}</span><span class="metric-icon">${icon}</span></div>
  <div class="metric-value">${escapeHtml(value)}</div><div class="metric-note">${escapeHtml(note)}</div></article>`;
const panelHeader = (title, subtitle = "", action = "") => `
  <div class="panel-header"><div><h2>${escapeHtml(title)}</h2>${subtitle ? `<p>${escapeHtml(subtitle)}</p>` : ""}</div>${action}</div>`;
const isActiveRepair = job => ["Accepted", "CheckedIn", "InProgress", "ReadyForPickup", "AwaitingApproval"].includes(job.status);
const isTerminalRepair = job => ["Rejected", "Completed"].includes(job.status);
const repairDate = value => {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? "Date unavailable" : date.toLocaleString();
};
const matchesSearch = (...values) => values.join(" ").toLowerCase().includes(state.search.trim().toLowerCase());
const filteredJobs = () => apiRepairJobs.filter(job =>
  matchesSearch(job.customerName, job.customerEmail, job.vehicleMake, job.vehicleModel,
    job.vehicleYear, job.vehicleRegistration, job.service, job.status));
const currentUser = window.AutoNexApi.currentUser();
const initials = String(currentUser?.name || "Admin").split(/\s+/).map(part => part[0]).join("").slice(0, 2).toUpperCase();
document.querySelectorAll("[data-admin-name]").forEach(node => { node.textContent = currentUser?.name || "Admin"; });
document.querySelectorAll("[data-admin-role]").forEach(node => { node.textContent = currentUser?.role || "Admin"; });
document.querySelectorAll("[data-admin-initials]").forEach(node => { node.textContent = initials; });

function renderUnavailable(message) {
  return `<section class="panel"><div class="empty-state">${escapeHtml(message)}</div></section>`;
}

function renderLoading() {
  return `${pageHeading("Workshop data", "Loading current bookings and mechanic records from the AutoNex API.")}${renderUnavailable("Connecting to the repair system…")}`;
}

function renderApiError() {
  return `${pageHeading("Workshop data", "The admin panel could not retrieve current repair records.")}<section class="panel"><div class="api-repair-error">${escapeHtml(apiDataError)}</div><button class="button button-dark" type="button" data-action="retry-api">Retry connection</button></section>`;
}

function undoControl() {
  const unavailable = undoStatus !== "ready" || !undoState?.canUndo;
  const description = undoStatus === "error"
    ? `Undo status unavailable: ${undoError}`
    : undoState?.canUndo
      ? `Undo: ${undoState.description}`
      : "No reversible admin action is available.";
  return `<button class="button button-light" type="button" data-action="undo-admin" title="${escapeHtml(description)}"${unavailable ? " disabled" : ""}>↶ Undo last change</button>`;
}

function bookingRow(job) {
  const decision = job.status === "Pending"
    ? `<div class="table-actions">
        <button class="button button-dark button-small" type="button" data-api-decision="${job.id}" data-accept="true">Accept</button>
        <button class="button button-danger button-small" type="button" data-api-decision="${job.id}" data-accept="false">Reject</button>
      </div>`
    : statusTag(job.status);
  return `<tr>
    <td><span class="cell-title">${escapeHtml(job.vehicleRegistration)}</span><span class="cell-sub">${job.isPriority ? statusTag("Priority Express") : "Normal"}</span></td>
    <td><span class="cell-title">${escapeHtml(job.customerName)}</span><span class="cell-sub">${escapeHtml(job.customerEmail)}</span></td>
    <td><span class="cell-title">${escapeHtml(`${job.vehicleMake} ${job.vehicleModel} · ${job.vehicleYear}`)}</span><span class="cell-sub">${escapeHtml(job.service)}</span></td>
    <td>${escapeHtml(repairDate(job.serviceDate))}</td><td>${money(job.estimate)}</td><td>${decision}</td>
  </tr>`;
}

function renderDashboard() {
  const pending = apiRepairJobs.filter(job => job.status === "Pending");
  const active = apiRepairJobs.filter(isActiveRepair);
  const assignedMechanicIds = new Set(active.map(job => job.mechanicId).filter(Boolean));
  const latest = pending.slice(0, 5);
  const mechanics = apiMechanics.filter(mechanic => mechanic.isActive).slice(0, 4);
  const pendingRows = latest.map(job => `<tr>
    <td><span class="cell-title">${escapeHtml(job.customerName)}</span><span class="cell-sub">${escapeHtml(`${job.vehicleMake} ${job.vehicleModel} · ${job.vehicleRegistration}`)}</span></td>
    <td>${escapeHtml(job.service)}</td><td>${job.isPriority ? statusTag("Priority Express") : "Normal"}</td>
  </tr>`).join("");
  const mechanicCards = mechanics.map(mechanic => {
    const assigned = active.filter(job => job.mechanicId === mechanic.id);
    return `<div class="worker-card"><span class="worker-avatar">${escapeHtml(String(mechanic.name).split(/\s+/).map(part => part[0]).join("").slice(0, 2).toUpperCase())}</span>
      <div class="worker-card-info"><strong>${escapeHtml(mechanic.name)}</strong><small>${escapeHtml(mechanic.specialty)} · ${assigned.length ? `${assigned.length} active repair${assigned.length === 1 ? "" : "s"}` : "No active assignments"}</small></div>
      ${statusTag(assigned.length ? "Assigned" : "Available")}</div>`;
  }).join("");
  return `${pageHeading("Workshop overview", "Live repair requests and mechanic assignments.", `<a class="button button-dark" href="#bookings">Review bookings</a>`)}
    <section class="metric-grid">
      ${metricCard("Pending bookings", pending.length, "Awaiting your decision", "▣")}
      ${metricCard("Active repairs", active.length, "Accepted or currently in progress", "⚙")}
      ${metricCard("Active mechanics", apiMechanics.filter(mechanic => mechanic.isActive).length, `${assignedMechanicIds.size} assigned to active repairs`, "♙")}
      ${metricCard("Priority requests", pending.filter(job => job.isPriority).length, "Pending express bookings", "⚡")}
    </section>
    <section class="dashboard-grid">
      <article class="panel">${panelHeader("Pending bookings", `${pending.length} awaiting a decision`, `<a class="text-link" href="#bookings">View all →</a>`)}
        ${pendingRows ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Customer / vehicle</th><th>Service</th><th>Type</th></tr></thead><tbody>${pendingRows}</tbody></table></div>` : `<div class="empty-state">No pending bookings. New customer requests will appear here.</div>`}
      </article>
      <article class="panel">${panelHeader("Mechanics", `${apiMechanics.filter(mechanic => mechanic.isActive).length} active in the API roster`)}
        ${mechanicCards || `<div class="empty-state">No mechanics have been added to the workshop roster yet.</div>`}
      </article>
    </section>
    <section class="panel">${panelHeader("Current repair activity", `${active.length} active repair${active.length === 1 ? "" : "s"}`, `<a class="text-link" href="#repairs">Open Repairs →</a>`)}
      ${active.length ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Vehicle</th><th>Customer</th><th>Status</th><th>Mechanic</th></tr></thead><tbody>${active.slice(0, 8).map(job => `<tr><td><span class="cell-title">${escapeHtml(`${job.vehicleMake} ${job.vehicleModel} · ${job.vehicleRegistration}`)}</span><span class="cell-sub">${escapeHtml(job.service)}</span></td><td>${escapeHtml(job.customerName)}</td><td>${statusTag(job.status)}</td><td>${escapeHtml(job.mechanicName || "Not assigned")}</td></tr>`).join("")}</tbody></table></div>` : `<div class="empty-state">Accepted customer bookings and repair progress will appear here.</div>`}
    </section>`;
}

function renderBookings() {
  const allJobs = apiRepairJobs.filter(job => state.bookingFilter === "All" ||
    (state.bookingFilter === "Priority Express" ? job.isPriority : job.status === state.bookingFilter));
  const jobs = allJobs.filter(job => matchesSearch(job.customerName, job.customerEmail,
    job.vehicleMake, job.vehicleModel, job.vehicleRegistration, job.service, job.status));
  const pending = apiRepairJobs.filter(job => job.status === "Pending");
  const active = apiRepairJobs.filter(isActiveRepair);
  const filters = ["All", "Pending", "Accepted", "InProgress", "Completed", "Rejected", "Priority Express"];
  const sortOptions = [
    ["queue", "Priority queue / normal FIFO"],
    ["time", "Booking time · Bubble sort"],
    ["estimate", "Estimate · Merge sort"]
  ];
  return `${pageHeading("Bookings", "Customer service requests from the connected repair system. Accept or reject pending requests here.", `<a class="button button-light" href="#repairs">Manage repairs</a>`)}
    <section class="booking-summary">
      <div class="summary-tile"><span>Pending requests</span><strong>${pending.length}</strong></div>
      <div class="summary-tile"><span>Active repairs</span><strong>${active.length}</strong></div>
      <div class="summary-tile"><span>All requests</span><strong>${apiRepairJobs.length}</strong></div>
      <div class="summary-tile"><span>Priority pending</span><strong>${pending.filter(job => job.isPriority).length}</strong></div>
    </section>
    <section class="panel">
      <div class="filter-bar"><div class="filter-tabs">${filters.map(filter => `<button class="${state.bookingFilter === filter ? "active" : ""}" type="button" data-action="booking-filter" data-value="${filter}">${filter === "All" ? `All (${apiRepairJobs.length})` : escapeHtml(statusLabel(filter))}</button>`).join("")}</div>
        <label class="field"><span>Booking order</span><select class="select-control" data-booking-sort>${sortOptions.map(([value, label]) => `<option value="${value}"${state.bookingSort === value ? " selected" : ""}>${escapeHtml(label)}</option>`).join("")}</select></label>
      </div>
      ${jobs.length ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Vehicle</th><th>Customer</th><th>Vehicle / service</th><th>Date &amp; time</th><th>Estimate</th><th>Status / action</th></tr></thead><tbody>${jobs.map(bookingRow).join("")}</tbody></table></div>` : `<div class="empty-state">${apiRepairJobs.length ? "No customer requests match this filter or search." : "No customer bookings yet. Requests submitted from Book a service will appear here."}</div>`}
    </section>`;
}

function renderRepairs() {
  const jobs = filteredJobs();
  const mechanicForm = `<form class="panel api-mechanic-form" data-api-mechanic>
    <strong>Add a mechanic to the shared workshop roster</strong>
    <label class="field"><span>Name</span><input class="input-control" name="name" required minlength="2" maxlength="100" placeholder="Mechanic name"></label>
    <label class="field"><span>Specialty</span><input class="input-control" name="specialty" required minlength="2" maxlength="100" placeholder="e.g. General mechanic"></label>
    <button class="button button-dark" type="submit">Add mechanic</button>
  </form>`;
  const cards = jobs.map(job => {
    const parts = (job.parts || []).map(part =>
      `${escapeHtml(part.name).toUpperCase()} × ${part.quantity || 1} · ${money(part.price * (part.quantity || 1))}`).join(" | ");
    const decisionButtons = job.status === "Pending"
      ? `<div class="repair-admin-actions">
          <button class="button button-dark" type="button" data-api-decision="${job.id}" data-accept="true">Accept booking</button>
          <button class="button button-danger" type="button" data-api-decision="${job.id}" data-accept="false">Reject booking</button>
        </div>`
      : "";
    const assignment = !["Pending", "Rejected", "Completed"].includes(job.status)
      ? `<form class="repair-admin-form" data-api-assignment="${job.id}">
          <label class="field"><span>Assign mechanic</span><select class="select-control" name="mechanicId" required>
            <option value="">Choose mechanic</option>
            ${apiMechanics.filter(mechanic => mechanic.isActive).map(mechanic => `<option value="${mechanic.id}"${mechanic.id === job.mechanicId ? " selected" : ""}>${escapeHtml(mechanic.name)} · ${escapeHtml(mechanic.specialty)}</option>`).join("")}
          </select></label><button class="button button-dark" type="submit">Save assignment</button>
        </form>`
      : "";
    const canProgress = !["Pending", "Rejected", "Completed", "AwaitingApproval"].includes(job.status);
    const progress = canProgress
      ? `<form class="repair-admin-form" data-api-progress="${job.id}">
          <label class="field"><span>Status</span><select class="select-control" name="status">
            ${["CheckedIn", "InProgress", "ReadyForPickup", "Completed"].map(status => `<option value="${status}"${status === job.status ? " selected" : ""}>${escapeHtml(statusLabel(status))}</option>`).join("")}
          </select></label>
          <label class="field"><span>Progress stage</span><select class="select-control" name="progressStage">
            ${Array.from({ length: 9 }, (_, i) => i + 1).map(stage => `<option value="${stage}"${stage === job.progressStage ? " selected" : ""}>Stage ${stage} of 9</option>`).join("")}
          </select></label>
          <label class="field"><span>Estimated completion</span><input class="input-control" name="estimatedCompletion" type="datetime-local"></label>
          <label class="field"><span>Customer-visible update</span><input class="input-control" name="update" required maxlength="300" placeholder="e.g. Inspection completed"></label>
          <button class="button button-dark" type="submit">Save repair update</button>
        </form>`
      : "";
    const extraWork = job.status === "InProgress"
      ? `<form class="repair-admin-form" data-api-extra-work="${job.id}">
          <label class="field"><span>Additional work</span><input class="input-control" name="description" required maxlength="160"></label>
          <label class="field"><span>Extra cost (Rs.)</span><input class="input-control" name="amount" type="number" min="0.01" step="0.01" required></label>
          <label class="field repair-admin-note"><span>Reason for customer</span><input class="input-control" name="note" required maxlength="500"></label>
          <button class="button button-yellow" type="submit">Request customer approval</button>
        </form>`
      : "";
    const history = (job.history || []).map(item =>
      `<span>${escapeHtml(repairDate(item.createdAt))} · ${escapeHtml(item.message)}</span>`).join("");
    const approvalNotice = job.approvalStatus
      ? `<div class="repair-admin-alert">Extra work ${escapeHtml(job.approvalStatus.toLowerCase())}${job.extraWorkDescription ? `: ${escapeHtml(job.extraWorkDescription)} · ${money(job.extraWorkAmount)}` : ""}</div>`
      : "";
    return `<article class="panel repair-admin-card" data-repair-id="${job.id}">
      <div class="repair-admin-head"><div><span class="eyebrow">${escapeHtml(job.vehicleRegistration)} · ${escapeHtml(job.customerEmail)}</span>
        <h2>${escapeHtml(job.vehicleMake)} ${escapeHtml(job.vehicleModel)} · ${escapeHtml(job.vehicleYear)}</h2>
        <p>${escapeHtml(job.customerName)} · ${escapeHtml(job.service)} · ${escapeHtml(repairDate(job.serviceDate))}${job.isPriority ? " · PRIORITY EXPRESS" : ""}</p></div>
        ${statusTag(job.status)}
      </div>
      <p class="repair-admin-parts">${parts || "NO ADDITIONAL PARTS"} · ESTIMATE ${money(job.estimate)} · FINAL ${money(job.finalCost)}</p>
      ${job.mechanicName ? `<p class="repair-admin-parts">ASSIGNED MECHANIC · ${escapeHtml(job.mechanicName)}</p>` : ""}
      ${approvalNotice}
      ${history ? `<div class="repair-admin-timeline"><strong>Customer-visible history</strong>${history}</div>` : ""}
      ${decisionButtons}${assignment}${progress}${extraWork}
    </article>`;
  }).join("");
  return `${pageHeading("Repairs", "Review customer bookings, assign mechanics, publish progress, and request approval for extra work.", undoControl())}${mechanicForm}<section class="repair-admin-list">${cards || `<section class="panel"><div class="empty-state">${apiRepairJobs.length ? "No bookings match your search." : "No customer repair bookings yet. When a customer submits a booking, it will appear here."}</div></section>`}</section>`;
}

function renderWorkers() {
  const mechanics = apiMechanics.filter(mechanic => matchesSearch(mechanic.name, mechanic.specialty));
  const activeRepairs = apiRepairJobs.filter(isActiveRepair);
  const assignedIds = new Set(activeRepairs.map(job => job.mechanicId).filter(Boolean));
  const addForm = `<form class="panel api-mechanic-form" data-api-mechanic>
    <strong>Add a mechanic</strong>
    <label class="field"><span>Name</span><input class="input-control" name="name" required minlength="2" maxlength="100" placeholder="Mechanic name"></label>
    <label class="field"><span>Specialty</span><input class="input-control" name="specialty" required minlength="2" maxlength="100" placeholder="e.g. General mechanic"></label>
    <button class="button button-dark" type="submit">Add mechanic</button>
  </form>`;
  const rows = mechanics.map(mechanic => {
    const assigned = activeRepairs.filter(job => job.mechanicId === mechanic.id);
    const assignedJobs = assigned.length
      ? assigned.map(job => `${job.vehicleMake} ${job.vehicleModel} · ${job.vehicleRegistration}`).join(", ")
      : "No active repair assigned";
    return `<article class="panel worker-row">
      <div class="worker-mini"><span class="worker-avatar">${escapeHtml(String(mechanic.name).split(/\s+/).map(part => part[0]).join("").slice(0, 2).toUpperCase())}</span>
        <span><strong>${escapeHtml(mechanic.name)}</strong><small>${escapeHtml(mechanic.specialty)}</small></span></div>
      <div class="worker-stat"><small>Roster status</small>${statusTag(mechanic.isActive ? "Active" : "Inactive")}</div>
      <div class="worker-stat"><small>Repair assignment</small>${escapeHtml(assignedJobs)}</div>
      <div class="worker-stat"><small>Active repairs</small>${assigned.length}</div>
    </article>`;
  }).join("");
  return `${pageHeading("Mechanics", "Workshop roster and assignments from the repair system.")}${addForm}
    <section class="metric-grid">
      ${metricCard("Mechanics", apiMechanics.length, "Saved in the workshop roster", "♙")}
      ${metricCard("Active mechanics", apiMechanics.filter(mechanic => mechanic.isActive).length, "Available for repair assignment", "✓")}
      ${metricCard("Assigned mechanics", assignedIds.size, "With at least one active repair", "⚙")}
      ${metricCard("Unassigned repairs", activeRepairs.filter(job => !job.mechanicId).length, "Active jobs needing a mechanic", "◷")}
    </section>
    <section class="worker-list">${rows || `<section class="panel"><div class="empty-state">${apiMechanics.length ? "No mechanics match your search." : "No mechanics in the roster yet. Add a mechanic above or from Repairs."}</div></section>`}</section>`;
}

function renderInventory() {
  if (apiInventoryStatus === "loading" || apiInventoryStatus === "idle") {
    return `${pageHeading("Inventory", "Manage the parts and quantities customers can request when booking a service.")}${renderUnavailable("Loading saved workshop inventory…")}`;
  }
  if (apiInventoryStatus === "error") {
    return `${pageHeading("Inventory", "Manage the parts and quantities customers can request when booking a service.")}<section class="panel"><div class="api-repair-error">${escapeHtml(apiInventoryError)}</div><button class="button button-dark" type="button" data-action="retry-inventory">Retry inventory</button></section>`;
  }

  const activeItems = apiInventoryItems.filter(item => item.isActive);
  const lowStock = activeItems.filter(item => item.quantity <= 5).length;
  const editing = apiInventoryItems.find(item => item.id === inventoryEditingId);
  const restocking = apiInventoryItems.find(item => item.id === inventoryRestockingId);
  const rowMarkup = apiInventoryItems
    .filter(item => matchesSearch(item.name, item.description))
    .map(item => `<tr>
      <td><span class="cell-title">${escapeHtml(item.name)}</span><span class="cell-sub">${escapeHtml(item.description || "No description")}</span></td>
      <td>${money(item.price)}</td>
      <td>${item.averageCost > 0 ? money(item.averageCost) : item.quantity > 0 ? '<span class="stock-low">Not set</span>' : "—"}</td>
      <td><strong class="${item.quantity <= 5 ? "stock-low" : ""}">${item.quantity}</strong></td>
      <td>${statusTag(item.isActive ? item.quantity === 0 ? "Low Stock" : "In Stock" : "Inactive")}</td>
      <td><div class="table-actions">
        <button class="button button-light button-small" type="button" data-inventory-restock="${item.id}">Restock</button>
        <button class="button button-light button-small" type="button" data-inventory-edit="${item.id}">Edit</button>
        <button class="button ${item.isActive ? "button-danger" : "button-dark"} button-small" type="button" data-inventory-toggle="${item.id}" data-active="${!item.isActive}">${item.isActive ? "Hide" : "Show"}</button>
      </div></td>
    </tr>`).join("");
  const form = `<form class="panel inventory-form-panel" data-api-inventory="${editing?.id || ""}">
      <div class="panel-header"><div><h2>${editing ? "Edit inventory item" : "Add inventory item"}</h2><p>Set customer prices here. Record stock purchases separately to track cost and profit.</p></div></div>
      <div class="form-grid">
        <label class="field"><span>Item name</span><input class="input-control" name="name" required maxlength="120" value="${escapeHtml(editing?.name || "")}" placeholder="e.g. Brake pads"></label>
        <label class="field"><span>Unit price (Rs.)</span><input class="input-control" name="price" type="number" min="0.01" max="1000000" step="0.01" required value="${editing ? editing.price : ""}"></label>
        <label class="field"><span>Customer visibility</span><select class="select-control" name="isActive"><option value="true"${!editing || editing.isActive ? " selected" : ""}>Available for booking</option><option value="false"${editing && !editing.isActive ? " selected" : ""}>Hidden from booking</option></select></label>
        ${editing ? `<div class="finance-note">Available stock: <strong>${editing.quantity}</strong> · Average purchase cost: <strong>${editing.averageCost > 0 ? money(editing.averageCost) : "Not set"}</strong> per unit. Use Restock to record incoming stock and its cost.</div>
          ${editing.quantity > 0 && !editing.averageCost ? `<label class="field full"><span>Opening average purchase cost per unit (Rs.)</span><input class="input-control" name="openingUnitCost" type="number" min="0.01" max="1000000" step="0.01"><small>Enter the known cost for existing stock. This sets its cost basis without adding a new purchase to this month's expenses.</small></label>` : ""}` : `
          <label class="field"><span>Initial stock quantity</span><input class="input-control" name="quantity" type="number" min="0" max="1000000" step="1" value="0"></label>
          <label class="field"><span>Purchase cost per unit (Rs.)</span><input class="input-control" name="unitCost" type="number" min="0.01" max="1000000" step="0.01"><small>Required if you enter an initial stock quantity.</small></label>`}
        <label class="field full"><span>Description (optional)</span><textarea class="textarea-control" name="description" maxlength="500" placeholder="Item details">${escapeHtml(editing?.description || "")}</textarea></label>
      </div>
      <div class="heading-actions"><button class="button button-dark" type="submit">${editing ? "Save changes" : "Add to inventory"}</button>${editing ? '<button class="button button-light" type="button" data-inventory-cancel>Cancel edit</button>' : ""}</div>
    </form>`;
  const restockForm = restocking ? `<form class="panel inventory-form-panel" data-api-restock="${restocking.id}">
      <div class="panel-header"><div><h2>Record stock purchase · ${escapeHtml(restocking.name)}</h2><p>Purchase totals are tracked separately; only the cost of parts used on accepted bookings reduces profit.</p></div></div>
      <div class="form-grid">
        <label class="field"><span>Quantity received</span><input class="input-control" name="quantity" type="number" min="1" max="1000000" step="1" required></label>
        <label class="field"><span>Purchase cost per unit (Rs.)</span><input class="input-control" name="unitCost" type="number" min="0.01" max="1000000" step="0.01" required></label>
        <label class="field"><span>Purchase date</span><input class="input-control" name="purchasedAt" type="date" value="${new Date().toISOString().slice(0, 10)}" required></label>
      </div>
      <div class="heading-actions"><button class="button button-dark" type="submit">Record purchase and add stock</button><button class="button button-light" type="button" data-restock-cancel>Cancel</button></div>
    </form>` : "";
  return `${pageHeading("Inventory", "Add workshop parts, set prices and quantities, and control what customers can book.", undoControl())}
    <section class="metric-grid">
      ${metricCard("Inventory items", apiInventoryItems.length, "Saved in the workshop catalog", "▤")}
      ${metricCard("Available items", activeItems.length, "Visible to customers", "✓")}
      ${metricCard("Units in stock", activeItems.reduce((sum, item) => sum + item.quantity, 0), "Available quantity across active items", "▣")}
      ${metricCard("Low stock", lowStock, "Five or fewer units available", "◷")}
    </section>
    ${form}${restockForm}
    <section class="panel" style="margin-top:14px">
      <div class="panel-header"><div><h2>Workshop stock</h2><p>Customers can only request active items with available units.</p></div></div>
      ${rowMarkup ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Item</th><th>Customer price</th><th>Avg. purchase cost</th><th>Available quantity</th><th>Status</th><th>Actions</th></tr></thead><tbody>${rowMarkup}</tbody></table></div>` : `<div class="empty-state">${apiInventoryItems.length && state.search.trim() ? "No inventory items match your search." : "No inventory yet. Add your first item above."}</div>`}
    </section>`;
}

function renderExpenses() {
  if (financeStatus === "loading" || financeStatus === "idle") {
    return `${pageHeading("Expenses", "Accepted booking estimates, stock costs, salaries, and operating expenses.", `<label class="finance-month-field">Reporting month<input id="finance-month" type="month" value="${escapeHtml(state.financeMonth)}"></label>`)}${renderUnavailable("Loading finance records…")}`;
  }
  if (financeStatus === "error") {
    return `${pageHeading("Expenses", "Accepted booking estimates, stock costs, salaries, and operating expenses.", `<label class="finance-month-field">Reporting month<input id="finance-month" type="month" value="${escapeHtml(state.financeMonth)}"></label>`)}<section class="panel"><div class="api-repair-error">${escapeHtml(financeError)}</div><button class="button button-dark" type="button" data-action="retry-finance">Retry finance data</button></section>`;
  }

  const data = financeData;
  const mechanics = apiMechanics.filter(mechanic => mechanic.isActive);
  const expenseRows = data.expenses.map(expense => `<tr>
    <td>${escapeHtml(repairDate(expense.expenseDate))}</td>
    <td>${escapeHtml(expense.category)}</td>
    <td><span class="cell-title">${escapeHtml(expense.description)}</span>${expense.mechanicName ? `<span class="cell-sub">${escapeHtml(expense.mechanicName)}</span>` : ""}</td>
    <td>${money(expense.amount)}</td>
    <td><button class="button button-danger button-small" type="button" data-finance-delete="${expense.id}">Delete</button></td>
  </tr>`).join("");
  const purchaseRows = data.purchases.map(purchase => `<tr>
    <td>${escapeHtml(repairDate(purchase.purchasedAt))}</td>
    <td>${escapeHtml(purchase.itemName)}</td>
    <td>${purchase.quantity}</td>
    <td>${money(purchase.unitCost)}</td>
    <td>${money(purchase.totalCost)}</td>
  </tr>`).join("");
  const bookingRows = data.acceptedBookings.map(booking => `<tr>
    <td>${escapeHtml(repairDate(booking.acceptedAt))}</td>
    <td><span class="cell-title">${escapeHtml(booking.customerName)}</span><span class="cell-sub">${escapeHtml(booking.vehicleRegistration)} · ${escapeHtml(booking.service)}</span></td>
    <td>${money(booking.estimate)}</td>
    <td>${money(booking.partsCost)}</td>
    <td>${money(booking.grossProfit)}</td>
  </tr>`).join("");
  const categories = ["Mechanic salary", "Rent", "Utilities", "Maintenance", "Marketing", "Other"];
  const form = `<form class="panel expense-form" data-finance-expense>
      <div class="panel-header"><div><h2>Record a paid expense</h2><p>Enter salary payments, rent, utilities, maintenance, marketing, or another workshop cost.</p></div></div>
      <div class="form-grid">
        <label class="field"><span>Category</span><select class="select-control" name="category" data-finance-category required>${categories.map(category => `<option value="${category}">${escapeHtml(category)}</option>`).join("")}</select></label>
        <label class="field"><span>Amount (Rs.)</span><input class="input-control" name="amount" type="number" min="0.01" max="10000000" step="0.01" required></label>
        <label class="field"><span>Paid date</span><input class="input-control" name="expenseDate" type="date" value="${new Date().toISOString().slice(0, 10)}" required></label>
        <label class="field"><span>Mechanic (for salary)</span><select class="select-control" name="mechanicId" data-finance-mechanic required><option value="">Select a mechanic</option>${mechanics.map(mechanic => `<option value="${mechanic.id}">${escapeHtml(mechanic.name)}</option>`).join("")}</select></label>
        <label class="field full"><span>Description</span><input class="input-control" name="description" maxlength="200" required placeholder="e.g. December salary or electricity bill"></label>
      </div>
      <div class="heading-actions"><button class="button button-dark" type="submit">Save expense</button></div>
    </form>`;
  return `${pageHeading("Expenses", "Monthly finance overview. Income is the estimate of accepted bookings; salary and other expenses are recorded when paid.", `<label class="finance-month-field">Reporting month<input id="finance-month" type="month" value="${escapeHtml(state.financeMonth)}"></label>`)}
    <section class="metric-grid finance-metrics">
      ${metricCard("Accepted booking income", money(data.bookingRevenue), `${data.acceptedBookingCount} accepted bookings`, "↗")}
      ${metricCard("Stock purchases", money(data.stockPurchases), "New stock received this month", "▤")}
      ${metricCard("Parts cost used", money(data.costOfGoodsSold), "Cost of parts in accepted bookings", "⚙")}
      ${metricCard("Operating expenses", money(data.operatingExpenses), "Salary and other paid costs", "−")}
      ${metricCard("Estimated net profit", money(data.netProfit), "Income less parts cost and operating expenses", "✓")}
    </section>
    <p class="finance-note">Stock purchases are shown separately and are not subtracted twice: profit subtracts the average purchase cost of parts on accepted bookings. Accepted booking income is an estimate, not proof of payment. Older bookings use their booking date when no acceptance date was recorded. Existing stock and older bookings may have no cost history, so enter an opening stock cost in Inventory; old parts costs cannot be reconstructed exactly.</p>
    ${form}
    <section class="dashboard-grid finance-tables">
      <article class="panel">${panelHeader("Operating expenses", "Paid salaries and other workshop costs")}
        ${expenseRows ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Date</th><th>Category</th><th>Description</th><th>Amount</th><th></th></tr></thead><tbody>${expenseRows}</tbody></table></div>` : `<div class="empty-state">No operating expenses recorded for this month.</div>`}
      </article>
      <article class="panel">${panelHeader("Stock purchases", "Recorded when inventory is first stocked or restocked")}
        ${purchaseRows ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Date</th><th>Item</th><th>Qty</th><th>Unit cost</th><th>Total</th></tr></thead><tbody>${purchaseRows}</tbody></table></div>` : `<div class="empty-state">No stock purchases recorded for this month. Add stock from the Inventory page.</div>`}
      </article>
    </section>
    <section class="panel finance-bookings">${panelHeader("Accepted bookings", "Estimate, parts cost, and gross profit")}
      ${bookingRows ? `<div class="data-table-wrap"><table class="data-table"><thead><tr><th>Accepted</th><th>Customer / vehicle</th><th>Estimate</th><th>Parts cost</th><th>Gross profit</th></tr></thead><tbody>${bookingRows}</tbody></table></div>` : `<div class="empty-state">No accepted bookings for this month.</div>`}
    </section>`;
}

const renderers = {
  dashboard: renderDashboard,
  bookings: renderBookings,
  repairs: renderRepairs,
  workers: renderWorkers,
  inventory: renderInventory,
  expenses: renderExpenses
};
const titles = {
  dashboard: "Dashboard",
  bookings: "Bookings",
  repairs: "Repairs",
  workers: "Mechanics",
  inventory: "Inventory",
  expenses: "Expenses"
};
const apiRoutes = new Set(["dashboard", "bookings", "repairs", "workers"]);

function render() {
  state.route = location.hash.slice(1) in renderers ? location.hash.slice(1) : "dashboard";
  document.title = `${titles[state.route]} | AutoNex Workshop`;
  document.querySelectorAll("[data-route]").forEach(link => {
    const active = link.dataset.route === state.route;
    link.classList.toggle("active", active);
    if (active) link.setAttribute("aria-current", "page");
    else link.removeAttribute("aria-current");
  });
  document.getElementById("pending-count").textContent = apiDataStatus === "ready"
    ? apiRepairJobs.filter(job => job.status === "Pending").length
    : "—";
  if (apiRoutes.has(state.route) && apiDataStatus === "loading") content.innerHTML = renderLoading();
  else if (apiRoutes.has(state.route) && apiDataStatus === "error") content.innerHTML = renderApiError();
  else content.innerHTML = renderers[state.route]();
  const search = document.getElementById("global-search");
  if (search.value !== state.search) search.value = state.search;
}

async function loadAdminData() {
  const sequence = ++apiRequestSequence;
  if (apiDataStatus !== "ready") {
    apiDataStatus = "loading";
    render();
  }
  try {
    const params = new URLSearchParams({ sortBy: state.bookingSort });
    if (state.search.trim()) params.set("search", state.search.trim());
    const [jobs, mechanics] = await Promise.all([
      window.AutoNexApi.request(`admin/repairs?${params}`),
      window.AutoNexApi.request("admin/repairs/mechanics")
    ]);
    if (sequence !== apiRequestSequence) return;
    apiRepairJobs = jobs;
    apiMechanics = mechanics;
    apiDataError = "";
    apiDataStatus = "ready";
  } catch (error) {
    if (sequence !== apiRequestSequence) return;
    apiDataError = `${error.message} Check that the API is running and sign in again.`;
    apiDataStatus = "error";
  }
  render();
  await loadUndoStatus();
}

async function loadUndoStatus() {
  try {
    undoState = await window.AutoNexApi.request("admin/undo");
    undoStatus = "ready";
    undoError = "";
  } catch (error) {
    undoState = null;
    undoStatus = "error";
    undoError = error.message || "The admin undo status could not be loaded.";
  }
  if (state.route === "repairs" || state.route === "inventory") render();
}

async function loadAdminInventory() {
  const sequence = ++inventoryRequestSequence;
  apiInventoryStatus = "loading";
  apiInventoryError = "";
  render();
  try {
    const items = await window.AutoNexApi.request("admin/inventory");
    if (sequence !== inventoryRequestSequence) return;
    apiInventoryItems = items;
    apiInventoryStatus = "ready";
  } catch (error) {
    if (sequence !== inventoryRequestSequence) return;
    apiInventoryError = `${error.message} Check the API connection and sign in again.`;
    apiInventoryStatus = "error";
  }
  render();
  await loadUndoStatus();
}

async function loadFinance() {
  const sequence = ++financeRequestSequence;
  financeStatus = "loading";
  financeError = "";
  render();
  try {
    const [year, month] = state.financeMonth.split("-").map(Number);
    financeData = await window.AutoNexApi.request(
      `admin/finance/summary?year=${year}&month=${month}`);
    if (sequence !== financeRequestSequence) return;
    financeStatus = "ready";
  } catch (error) {
    if (sequence !== financeRequestSequence) return;
    financeError = `${error.message} Check the API connection and sign in again.`;
    financeStatus = "error";
  }
  render();
}

function notify(message) {
  toast.textContent = message;
  toast.classList.add("visible");
  window.clearTimeout(toastTimer);
  toastTimer = window.setTimeout(() => toast.classList.remove("visible"), 3000);
}

content.addEventListener("click", async event => {
  const retry = event.target.closest('[data-action="retry-api"]');
  if (retry) {
    await loadAdminData();
    return;
  }
  const retryInventory = event.target.closest('[data-action="retry-inventory"]');
  if (retryInventory) {
    await loadAdminInventory();
    return;
  }
  const retryFinance = event.target.closest('[data-action="retry-finance"]');
  if (retryFinance) {
    await loadFinance();
    return;
  }
  const undoButton = event.target.closest('[data-action="undo-admin"]');
  if (undoButton) {
    if (!undoState?.canUndo || !window.confirm(`Undo this action?\n${undoState.description}`)) return;
    undoButton.disabled = true;
    try {
      const result = await window.AutoNexApi.request("admin/undo", { method: "POST" });
      notify(result.message);
      if (state.route === "inventory") await loadAdminInventory();
      else await loadAdminData();
    } catch (error) {
      notify(error.message);
      await loadUndoStatus();
    }
    return;
  }
  const cancelEdit = event.target.closest("[data-inventory-cancel]");
  if (cancelEdit) {
    inventoryEditingId = "";
    render();
    return;
  }
  const cancelRestock = event.target.closest("[data-restock-cancel]");
  if (cancelRestock) {
    inventoryRestockingId = "";
    render();
    return;
  }
  const editItem = event.target.closest("[data-inventory-edit]");
  if (editItem) {
    inventoryEditingId = editItem.dataset.inventoryEdit;
    render();
    return;
  }
  const restockItem = event.target.closest("[data-inventory-restock]");
  if (restockItem) {
    inventoryRestockingId = restockItem.dataset.inventoryRestock;
    render();
    return;
  }
  const toggleItem = event.target.closest("[data-inventory-toggle]");
  if (toggleItem) {
    const item = apiInventoryItems.find(candidate => candidate.id === toggleItem.dataset.inventoryToggle);
    if (!item) return;
    toggleItem.disabled = true;
    try {
      await window.AutoNexApi.request(`admin/inventory/${item.id}`, {
        method: "PUT",
        body: {
          name: item.name,
          description: item.description,
          price: item.price,
          isActive: toggleItem.dataset.active === "true"
        }
      });
      notify(`Inventory item ${toggleItem.dataset.active === "true" ? "made available" : "hidden"} for customers.`);
      await loadAdminInventory();
    } catch (error) {
      toggleItem.disabled = false;
      notify(error.message);
    }
    return;
  }
  const deleteExpense = event.target.closest("[data-finance-delete]");
  if (deleteExpense) {
    if (!window.confirm("Delete this expense record?")) return;
    deleteExpense.disabled = true;
    try {
      await window.AutoNexApi.request(`admin/finance/expenses/${deleteExpense.dataset.financeDelete}`, {
        method: "DELETE"
      });
      notify("Expense record deleted.");
      await loadFinance();
    } catch (error) {
      deleteExpense.disabled = false;
      notify(error.message);
    }
    return;
  }
  const filter = event.target.closest('[data-action="booking-filter"]');
  if (filter) {
    state.bookingFilter = filter.dataset.value;
    render();
    return;
  }
  const button = event.target.closest("[data-api-decision]");
  if (!button) return;
  button.disabled = true;
  try {
    await window.AutoNexApi.request(`admin/repairs/${button.dataset.apiDecision}/decision`, {
      method: "POST",
      body: { accept: button.dataset.accept === "true", note: null }
    });
    notify(`Booking ${button.dataset.accept === "true" ? "accepted" : "rejected"}.`);
    await loadAdminData();
  } catch (error) {
    button.disabled = false;
    notify(error.message);
  }
});

content.addEventListener("submit", async event => {
  const form = event.target;
  const mechanicForm = form.closest("[data-api-mechanic]");
  const assignmentForm = form.closest("[data-api-assignment]");
  const progressForm = form.closest("[data-api-progress]");
  const extraWorkForm = form.closest("[data-api-extra-work]");
  const inventoryForm = form.closest("[data-api-inventory]");
  const restockForm = form.closest("[data-api-restock]");
  const financeExpenseForm = form.closest("[data-finance-expense]");
  if (!mechanicForm && !assignmentForm && !progressForm && !extraWorkForm &&
      !inventoryForm && !restockForm && !financeExpenseForm) return;
  event.preventDefault();
  const submit = form.querySelector('button[type="submit"]');
  if (submit) submit.disabled = true;
  const values = Object.fromEntries(new FormData(form).entries());
  try {
    if (inventoryForm) {
      const itemId = inventoryForm.dataset.apiInventory;
      const body = {
        name: String(values.name).trim(),
        description: String(values.description || "").trim(),
        price: Number(values.price),
        isActive: String(values.isActive) === "true"
      };
      if (!itemId) {
        body.quantity = Number(values.quantity || 0);
        body.unitCost = String(values.unitCost || "").trim()
          ? Number(values.unitCost)
          : null;
      } else if (String(values.openingUnitCost || "").trim()) {
        body.openingUnitCost = Number(values.openingUnitCost);
      }
      await window.AutoNexApi.request(itemId ? `admin/inventory/${itemId}` : "admin/inventory", {
        method: itemId ? "PUT" : "POST",
        body
      });
      inventoryEditingId = "";
      notify(itemId ? "Inventory item updated." : "Inventory item added.");
      await loadAdminInventory();
      return;
    } else if (restockForm) {
      await window.AutoNexApi.request(`admin/inventory/${restockForm.dataset.apiRestock}/purchases`, {
        method: "POST",
        body: {
          quantity: Number(values.quantity),
          unitCost: Number(values.unitCost),
          purchasedAt: new Date(`${values.purchasedAt}T12:00:00`).toISOString()
        }
      });
      inventoryRestockingId = "";
      notify("Stock purchase recorded and inventory quantity updated.");
      await loadAdminInventory();
      return;
    } else if (financeExpenseForm) {
      await window.AutoNexApi.request("admin/finance/expenses", {
        method: "POST",
        body: {
          category: values.category,
          description: String(values.description).trim(),
          amount: Number(values.amount),
          expenseDate: new Date(`${values.expenseDate}T12:00:00`).toISOString(),
          mechanicId: values.mechanicId || null
        }
      });
      notify("Paid expense recorded.");
      await loadFinance();
      return;
    } else if (mechanicForm) {
      await window.AutoNexApi.request("admin/repairs/mechanics", {
        method: "POST",
        body: { name: String(values.name).trim(), specialty: String(values.specialty).trim() }
      });
      notify("Mechanic added to the shared workshop roster.");
    } else if (assignmentForm) {
      await window.AutoNexApi.request(`admin/repairs/${assignmentForm.dataset.apiAssignment}/assignment`, {
        method: "POST",
        body: { mechanicId: values.mechanicId }
      });
      notify("Mechanic assignment saved.");
    } else if (progressForm) {
      await window.AutoNexApi.request(`admin/repairs/${progressForm.dataset.apiProgress}/progress`, {
        method: "POST",
        body: {
          status: values.status,
          progressStage: Number(values.progressStage),
          estimatedCompletion: values.estimatedCompletion
            ? new Date(values.estimatedCompletion).toISOString()
            : null,
          update: String(values.update).trim()
        }
      });
      notify("Repair status and customer timeline updated.");
    } else if (extraWorkForm) {
      await window.AutoNexApi.request(`admin/repairs/${extraWorkForm.dataset.apiExtraWork}/extra-work`, {
        method: "POST",
        body: {
          description: String(values.description).trim(),
          amount: Number(values.amount),
          note: String(values.note).trim()
        }
      });
      notify("Additional-work approval request sent to the customer.");
    }
    await loadAdminData();
  } catch (error) {
    notify(error.message);
    if (submit) submit.disabled = false;
  }
});

content.addEventListener("change", event => {
  if (event.target.matches("[data-booking-sort]")) {
    state.bookingSort = event.target.value;
    loadAdminData();
    return;
  }
  if (event.target.id === "finance-month" && event.target.value) {
    state.financeMonth = event.target.value;
    loadFinance();
    return;
  }
  if (event.target.matches("[data-finance-category]")) {
    const mechanicSelect = content.querySelector("[data-finance-mechanic]");
    if (mechanicSelect) mechanicSelect.required = event.target.value === "Mechanic salary";
  }
});

document.getElementById("global-search").addEventListener("input", event => {
  state.search = event.target.value;
  render();
  if (state.route === "bookings" || state.route === "repairs") {
    window.clearTimeout(adminSearchTimer);
    adminSearchTimer = window.setTimeout(() => loadAdminData(), 250);
  }
});

document.getElementById("mobile-menu").addEventListener("click", () => {
  document.querySelector(".sidebar").classList.toggle("open");
});

document.getElementById("admin-logout").addEventListener("click", () => {
  sessionStorage.removeItem("autonex-admin-auth");
  window.AutoNexApi.clearSession();
  window.location.replace("login.html");
});

document.querySelector(".side-nav").addEventListener("click", event => {
  if (event.target.closest("a")) document.querySelector(".sidebar").classList.remove("open");
});

window.addEventListener("hashchange", () => {
  render();
  if (state.route === "inventory") loadAdminInventory();
  if (state.route === "expenses") loadFinance();
});
render();
loadAdminData();
if (location.hash.slice(1) === "inventory") loadAdminInventory();
if (location.hash.slice(1) === "expenses") loadFinance();
