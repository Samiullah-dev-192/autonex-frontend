(() => {
const accountPanel = document.getElementById("api-account");
const searchForm = document.getElementById("repair-search-form");
const searchInput = document.getElementById("repair-search-input");
const vehicleResults = document.getElementById("repair-vehicle-results");
const repairDetail = document.getElementById("repair-detail");
let repairJobs = [];
let selectedRegistration = "";
let loadingSequence = 0;

function node(tag, className, text) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  return element;
}

function formatMoney(value) {
  return `Rs. ${Number(value || 0).toLocaleString("en-PK")}`;
}

function statusLabel(status) {
  return ({
    Pending: "Awaiting workshop review",
    Accepted: "Booking accepted",
    Rejected: "Booking declined",
    CheckedIn: "Vehicle checked in",
    InProgress: "Repair in progress",
    AwaitingApproval: "Waiting for your approval",
    ReadyForPickup: "Ready for pickup",
    Completed: "Repair completed"
  })[status] || status;
}

function vehicleKey(job) {
  return job.vehicleRegistration.toUpperCase();
}

function vehiclesFromJobs() {
  const vehicles = new Map();
  repairJobs.forEach(job => {
    if (!vehicles.has(vehicleKey(job))) vehicles.set(vehicleKey(job), job);
  });
  return [...vehicles.values()];
}

function renderVehicleResults() {
  vehicleResults.replaceChildren();
  const user = window.AutoNexApi.currentUser();
  if (!user || user.role !== "Customer") {
    vehicleResults.append(node("p", "repair-empty",
      "Sign in with a customer account above to view your repairs."));
    return;
  }
  const query = searchInput.value.trim().toLocaleLowerCase();
  const vehicles = vehiclesFromJobs().filter(job =>
    `${job.vehicleMake} ${job.vehicleModel} ${job.vehicleYear} ${job.vehicleRegistration}`
      .toLocaleLowerCase().includes(query));
  if (!vehicles.length) {
    vehicleResults.append(node("p", "repair-empty",
      repairJobs.length ? "No vehicles match that search." : "No repair bookings are linked to this account yet."));
    return;
  }
  vehicles.forEach(job => {
    const button = node("button", "repair-vehicle-option");
    button.type = "button";
    button.dataset.registration = vehicleKey(job);
    button.setAttribute("aria-pressed", String(vehicleKey(job) === selectedRegistration));
    const details = node("span", "repair-vehicle-option-details");
    details.append(
      node("strong", "", `${job.vehicleMake} ${job.vehicleModel} (${job.vehicleYear})`),
      node("small", "", job.vehicleRegistration)
    );
    const hasActive = repairJobs.some(candidate =>
      vehicleKey(candidate) === vehicleKey(job) &&
      !["Completed", "Rejected"].includes(candidate.status));
    button.append(details, node("span", hasActive ? "repair-vehicle-state active" : "repair-vehicle-state",
      hasActive ? "Active repair" : "No active repair"));
    vehicleResults.append(button);
  });
}

function renderJob(job) {
  const article = node("article", "repair-booking");
  const heading = node("div", "heading-row");
  heading.append(
    node("strong", "repair-booking-title", job.service.toUpperCase()),
    node("span", `repair-status repair-status-${job.status.toLowerCase()}`, statusLabel(job.status))
  );
  article.append(heading);
  article.append(node("span", "", new Intl.DateTimeFormat("en", {
    weekday: "short", day: "numeric", month: "short", year: "numeric",
    hour: "numeric", minute: "2-digit"
  }).format(new Date(job.serviceDate))));
  if (job.isPriority) article.append(node("small", "", "Priority Express booking"));
  if (job.mechanicName) article.append(node("small", "", `Assigned mechanic: ${job.mechanicName}`));

  if (job.parts?.length) {
    const parts = node("div", "repair-booking-parts");
    job.parts.forEach(part =>
      parts.append(node("strong", "", `${part.name} × ${part.quantity || 1} · ${formatMoney(part.price * (part.quantity || 1))}`)));
    article.append(parts);
  }
  article.append(node("strong", "repair-booking-total",
    `ESTIMATED TOTAL · ${formatMoney(job.finalCost)}`));

  if (job.progressStage > 0) {
    article.append(node("span", "repair-stage-label",
      `Repair stage ${job.progressStage} of ${job.totalStages}`));
  }
  if (job.estimatedCompletion) {
    article.append(node("span", "", `Estimated completion: ${new Date(job.estimatedCompletion).toLocaleString()}`));
  }

  if (job.status === "AwaitingApproval") {
    const approval = node("div", "approval-box");
    approval.append(
      node("strong", "", `Additional work: ${job.extraWorkDescription || "Workshop recommendation"}`),
      node("p", "", `${formatMoney(job.extraWorkAmount)} · ${job.extraWorkNote || ""}`)
    );
    const actions = node("div", "repair-booking-actions");
    [["true", "Approve extra work"], ["false", "Decline"]].forEach(([value, label]) => {
      const button = node("button", "repair-action", label);
      button.type = "button";
      button.dataset.approvalRepair = job.id;
      button.dataset.approve = value;
      actions.append(button);
    });
    approval.append(actions);
    article.append(approval);
  }

  if (job.history?.length) {
    const timeline = node("div", "timeline");
    job.history.forEach(item => {
      const row = node("div", "timeline-item");
      row.append(
        node("span", "bullet"),
        node("span", "label", item.message),
        node("span", "time", new Date(item.createdAt).toLocaleString())
      );
      timeline.append(row);
    });
    article.append(timeline);
  }

  return article;
}

function renderSelectedVehicle() {
  repairDetail.replaceChildren();
  const job = repairJobs.find(item => vehicleKey(item) === selectedRegistration);
  if (!job) {
    repairDetail.append(node("p", "repair-empty", "Select one of your booked vehicles to see its repair updates."));
    return;
  }
  repairDetail.append(
    node("div", "eyebrow", "VEHICLE REPAIR HISTORY"),
    node("h2", "repair-detail-title", `${job.vehicleMake} ${job.vehicleModel} · ${job.vehicleYear}`),
    node("p", "muted", job.vehicleRegistration)
  );
  const bookings = repairJobs.filter(item => vehicleKey(item) === selectedRegistration);
  const section = node("section", "repair-bookings");
  section.append(node("h3", "", "Service bookings"));
  bookings.forEach(item => section.append(renderJob(item)));
  repairDetail.append(section);
}

async function loadRepairs() {
  const sequence = ++loadingSequence;
  const user = window.AutoNexApi.currentUser();
  if (!user || user.role !== "Customer") {
    repairJobs = [];
    renderVehicleResults();
    renderSelectedVehicle();
    return;
  }
  vehicleResults.replaceChildren(node("p", "repair-empty", "Loading repair bookings..."));
  try {
    repairJobs = await window.AutoNexApi.request("repairs");
    if (sequence !== loadingSequence) return;
    const requestedId = new URLSearchParams(location.search).get("repair");
    const requestedJob = repairJobs.find(job => job.id === requestedId);
    selectedRegistration = requestedJob
      ? vehicleKey(requestedJob)
      : vehiclesFromJobs().some(item => vehicleKey(item) === selectedRegistration)
        ? selectedRegistration
        : vehiclesFromJobs()[0] ? vehicleKey(vehiclesFromJobs()[0]) : "";
    renderVehicleResults();
    renderSelectedVehicle();
  } catch (error) {
    if (sequence !== loadingSequence) return;
    vehicleResults.replaceChildren(node("p", "repair-error",
      `${error.message} Check that the AutoNex API is running, then sign in again.`));
    repairDetail.replaceChildren(node("p", "repair-error", error.message));
    window.AutoNexApi.mountAccount(accountPanel, loadRepairs);
  }
}

searchForm.addEventListener("submit", event => {
  event.preventDefault();
  renderVehicleResults();
});
searchInput.addEventListener("input", renderVehicleResults);
vehicleResults.addEventListener("click", event => {
  const button = event.target.closest("[data-registration]");
  if (!button) return;
  selectedRegistration = button.dataset.registration;
  renderVehicleResults();
  renderSelectedVehicle();
});
repairDetail.addEventListener("click", async event => {
  const button = event.target.closest("[data-approval-repair]");
  if (!button) return;
  button.disabled = true;
  try {
    await window.AutoNexApi.request(`repairs/${button.dataset.approvalRepair}/approval`, {
      method: "POST",
      body: { approve: button.dataset.approve === "true" }
    });
    await loadRepairs();
  } catch (error) {
    button.disabled = false;
    window.alert(error.message);
  }
});
window.AutoNexApi.mountAccount(accountPanel, loadRepairs);
loadRepairs();
})();
