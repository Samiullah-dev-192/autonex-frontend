const SERVICE_FEE = 5000;
const PRIORITY_FEE = 1500;
const invoiceList = document.getElementById("invoice-list");
const invoiceDetail = document.getElementById("invoice-detail");
const vehicleFilter = document.getElementById("invoice-vehicle");
const yearFilter = document.getElementById("invoice-year");
const requestedRepairId = new URLSearchParams(window.location.search).get("repair");
const currentUser = window.AutoNexApi?.currentUser();
let invoices = [];
let selectedInvoiceId = "";

function createElement(tag, className, text) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  return element;
}

function formatMoney(amount) {
  return `Rs. ${Number(amount).toLocaleString("en-PK")}`;
}

function formatDate(date) {
  return new Intl.DateTimeFormat("en", {
    day: "numeric",
    month: "short",
    year: "numeric"
  }).format(date);
}

function bookingStatusLabel(status) {
  const labels = {
    Pending: "Awaiting workshop approval",
    Accepted: "Booking accepted",
    CheckedIn: "Vehicle checked in",
    InProgress: "Repair in progress",
    AwaitingApproval: "Awaiting extra-work approval",
    ReadyForPickup: "Ready for pickup",
    Completed: "Completed"
  };
  return labels[status] || status;
}

function mapInvoice(invoice) {
  if (!invoice || typeof invoice.repairId !== "string" ||
      typeof invoice.invoiceNumber !== "string" ||
      typeof invoice.vehicleRegistration !== "string" ||
      !Array.isArray(invoice.parts)) {
    throw new Error("The API returned an invoice with an invalid format.");
  }

  const date = new Date(invoice.serviceDate);
  const total = Number(invoice.amount);
  if (Number.isNaN(date.getTime()) || !Number.isFinite(total) || total < 0) {
    throw new Error(`Invoice ${invoice.invoiceNumber} contains invalid date or amount data.`);
  }

  return {
    ...invoice,
    id: invoice.invoiceNumber,
    date,
    total,
    paid: invoice.isPaid === true,
    vehicle: {
      id: invoice.vehicleRegistration,
      make: invoice.vehicleMake,
      model: invoice.vehicleModel,
      year: invoice.vehicleYear,
      registration: invoice.vehicleRegistration
    }
  };
}

function visibleInvoices() {
  return invoices.filter(invoice =>
    (!vehicleFilter.value || invoice.vehicle.id === vehicleFilter.value) &&
    (!yearFilter.value || String(invoice.date.getFullYear()) === yearFilter.value)
  );
}

function renderFilters() {
  const previousVehicle = vehicleFilter.value;
  const previousYear = yearFilter.value;
  const vehicles = new Map();
  invoices.forEach(invoice => vehicles.set(invoice.vehicle.id, invoice.vehicle));

  vehicleFilter.replaceChildren(new Option("All vehicles", ""));
  vehicles.forEach(vehicle => {
    vehicleFilter.add(new Option(
      `${vehicle.make} ${vehicle.model} · ${vehicle.registration}`,
      vehicle.id
    ));
  });
  vehicleFilter.value = vehicles.has(previousVehicle) ? previousVehicle : "";

  const years = [...new Set(invoices.map(invoice => invoice.date.getFullYear()))]
    .sort((a, b) => b - a);
  yearFilter.replaceChildren(new Option("All years", ""));
  years.forEach(year => yearFilter.add(new Option(String(year), String(year))));
  yearFilter.value = years.includes(Number(previousYear)) ? previousYear : "";
}

function updateSummary() {
  const paidTotal = invoices.filter(invoice => invoice.paid)
    .reduce((sum, invoice) => sum + invoice.total, 0);
  const outstanding = invoices.filter(invoice => !invoice.paid)
    .reduce((sum, invoice) => sum + invoice.total, 0);
  document.getElementById("invoice-count").textContent = String(invoices.length);
  document.getElementById("invoice-paid-total").textContent = formatMoney(paidTotal);
  document.getElementById("invoice-outstanding-total").textContent = formatMoney(outstanding);
}

function renderList() {
  invoiceList.replaceChildren();
  const matches = visibleInvoices();
  if (!matches.length) {
    invoiceList.append(createElement("p", "invoice-empty", invoices.length
      ? "No invoices match these filters."
      : "No invoices yet. Confirm a service booking and its invoice will appear here."));
    renderDetail(null);
    return;
  }

  matches.forEach(invoice => {
    const button = createElement("button", `invoice-item${invoice.id === selectedInvoiceId ? " selected" : ""}`);
    button.type = "button";
    button.dataset.invoice = invoice.id;
    const top = createElement("span", "invoice-item-top");
    top.append(
      createElement("b", "", invoice.id),
      createElement("span", `pill ${invoice.paid ? "g" : "unpaid"}`, invoice.paid ? "Paid" : "Unpaid")
    );
    button.append(
      top,
      createElement("span", "", invoice.service || "General service"),
      createElement("small", "", `${formatDate(invoice.date)} · ${invoice.vehicle.make} ${invoice.vehicle.model}`),
      createElement("small", "", bookingStatusLabel(invoice.bookingStatus)),
      createElement("strong", "", formatMoney(invoice.total))
    );
    invoiceList.append(button);
  });

  if (!matches.some(invoice => invoice.id === selectedInvoiceId)) {
    selectedInvoiceId = matches[0].id;
  }
  renderListSelection();
}

function renderListSelection() {
  invoiceList.querySelectorAll("[data-invoice]").forEach(button => {
    button.classList.toggle("selected", button.dataset.invoice === selectedInvoiceId);
  });
  renderDetail(invoices.find(invoice => invoice.id === selectedInvoiceId) || null);
}

function renderDetail(invoice) {
  invoiceDetail.replaceChildren();
  if (!invoice) {
    invoiceDetail.append(createElement("p", "invoice-empty", "Select an invoice to view its details."));
    return;
  }

  invoiceDetail.dataset.printInvoice = "true";
  const head = createElement("div", "invoice-detail-head");
  const heading = createElement("div");
  heading.append(
    createElement("span", "eyebrow", "AUTONEX SERVICE INVOICE"),
    createElement("h2", "", `Invoice ${invoice.id}`),
    createElement("p", "", `${formatDate(invoice.date)} · ${bookingStatusLabel(invoice.bookingStatus)}`)
  );
  head.append(heading, createElement("span", `pill ${invoice.paid ? "g" : "unpaid"}`,
    invoice.paid ? "PAID" : "UNPAID"));

  const customer = createElement("div", "invoice-customer");
  const customerDetails = createElement("div");
  customerDetails.append(
    createElement("small", "", "Customer"),
    createElement("strong", "", invoice.customerName),
    createElement("small", "", invoice.customerEmail)
  );
  const vehicleDetails = createElement("div");
  vehicleDetails.append(
    createElement("small", "", "Vehicle"),
    createElement("strong", "", `${invoice.vehicle.make} ${invoice.vehicle.model} ${invoice.vehicle.year} · ${invoice.vehicle.registration}`)
  );
  customer.append(customerDetails, vehicleDetails);

  const lines = createElement("div", "invoice-lines");
  const header = createElement("div", "invoice-line invoice-line-heading");
  header.append(createElement("span", "", "Description"), createElement("span", "", "Amount"));
  lines.append(header);
  const addLine = (description, amount) => {
    const row = createElement("div", "invoice-line");
    row.append(createElement("span", "", description), createElement("strong", "", formatMoney(amount)));
    lines.append(row);
  };

  const partsTotal = invoice.parts.reduce((sum, part) =>
    sum + Number(part.price) * (Number(part.quantity) || 1), 0);
  const extraWorkTotal = invoice.approvalStatus === "Approved"
    ? Number(invoice.extraWorkAmount || 0)
    : 0;
  const serviceTotal = invoice.total - partsTotal -
    (invoice.isPriority ? PRIORITY_FEE : 0) - extraWorkTotal;
  if (serviceTotal >= 0) {
    addLine(invoice.service || "General service", serviceTotal);
    if (invoice.isPriority) addLine("Priority Express fee", PRIORITY_FEE);
    invoice.parts.forEach(part => {
      const quantity = Number(part.quantity) || 1;
      addLine(`${part.name} × ${quantity} at ${formatMoney(part.price)} each`,
        Number(part.price) * quantity);
    });
    if (extraWorkTotal > 0) {
      addLine(invoice.extraWorkDescription || "Approved additional work", extraWorkTotal);
    }
  } else {
    addLine(`${invoice.service || "Service"} estimate (including selected parts)`, invoice.total);
  }

  const total = createElement("div", "invoice-total");
  total.append(
    createElement("span", invoice.paid ? "Total paid" : "Amount due"),
    createElement("strong", "", formatMoney(invoice.total))
  );
  lines.append(total);

  const actions = createElement("div", "invoice-actions");
  actions.append(Object.assign(createElement("button", "btn", "Print / Save as PDF"), {
    type: "button",
    id: "print-invoice"
  }));
  const thanks = createElement("div", "invoice-thanks");
  thanks.append(
    createElement("strong", "", "Thank you for choosing AutoNex."),
    createElement("span", "", `Booking status: ${bookingStatusLabel(invoice.bookingStatus)}. Final charges may change if you approve additional work.`)
  );
  invoiceDetail.append(head, customer, lines, actions, thanks);
}

async function loadInvoices() {
  invoiceList.replaceChildren(createElement("p", "invoice-empty", "Loading your invoices..."));
  try {
    const response = await window.AutoNexApi.request("invoices");
    if (!Array.isArray(response)) {
      throw new Error("The API returned an invalid invoice list.");
    }
    invoices = response.map(mapInvoice);
    const requestedInvoice = invoices.find(invoice => invoice.repairId === requestedRepairId);
    if (requestedInvoice) selectedInvoiceId = requestedInvoice.id;
    renderFilters();
    updateSummary();
    renderList();
  } catch (error) {
    const message = error instanceof Error ? error.message : "Invoice data could not be loaded.";
    invoiceList.replaceChildren(createElement("p", "invoice-error", message));
    invoiceDetail.replaceChildren(createElement("p", "invoice-error", message));
  }
}

invoiceList.addEventListener("click", event => {
  const button = event.target.closest("[data-invoice]");
  if (!button) return;
  selectedInvoiceId = button.dataset.invoice;
  renderListSelection();
});

vehicleFilter.addEventListener("change", renderList);
yearFilter.addEventListener("change", renderList);

invoiceDetail.addEventListener("click", event => {
  if (event.target.closest("#print-invoice")) window.print();
});

if (currentUser?.role === "Customer") {
  loadInvoices();
} else {
  window.location.replace("login.html?next=invoices.html");
}
