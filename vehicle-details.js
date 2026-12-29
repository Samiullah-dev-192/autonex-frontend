const STORAGE_KEY = "autonex.vehicles.v1";
const defaultVehicles = [
  {
    id: "corolla",
    make: "Toyota",
    model: "Corolla",
    year: "2020",
    registration: "LEC 20 1183",
    lastService: "12 Aug 2026",
    imageKey: "corolla",
    history: [],
    repair: false,
    appointments: []
  },
  {
    id: "cultus",
    make: "Suzuki",
    model: "Cultus",
    year: "2021",
    registration: "LEE 21 1034",
    lastService: "No service recorded",
    imageKey: "cultus",
    history: [],
    repair: false,
    appointments: []
  }
];

const imagePaths = {
  corolla: document.body.dataset.corollaImage,
  cultus: document.body.dataset.cultusImage,
  generic: document.body.dataset.fallbackImage
};
const repairHref = document.body.dataset.repairHref;
const bookingHref = document.body.dataset.bookingHref;
const vehicleImage = document.getElementById("vehicle-image");
const vehicleDialog = document.getElementById("vehicle-dialog");
const dialogTitle = document.getElementById("vehicle-dialog-title");
const dialogMessage = document.getElementById("vehicle-dialog-message");
const managedVehicles = document.getElementById("managed-vehicles");
const deleteVehicleMessage = document.getElementById("delete-vehicle-message");
const addVehicleForm = vehicleDialog.querySelector(".vehicle-form");
const dialogViews = [...vehicleDialog.querySelectorAll("[data-dialog-view]")];
let vehicles = defaultVehicles.map(vehicle => ({ ...vehicle }));
let selectedVehicleId = vehicles[0].id;
let pendingDeleteId = null;
let storageMessage = "";
let garageMigrated = false;

function isVehicle(value) {
  return value && typeof value.id === "string" &&
    typeof value.make === "string" && typeof value.model === "string" &&
    typeof value.year === "string" && typeof value.registration === "string" &&
    typeof value.lastService === "string" && Array.isArray(value.history) &&
    Array.isArray(value.appointments) &&
    ["corolla", "cultus", "generic"].includes(value.imageKey);
}

try {
  const savedGarage = localStorage.getItem(STORAGE_KEY);
  if (savedGarage) {
    const savedState = JSON.parse(savedGarage);
    if (!savedState || !Array.isArray(savedState.vehicles) || !savedState.vehicles.every(isVehicle)) {
      throw new Error("Saved garage data has an invalid format.");
    }
    vehicles = savedState.vehicles;
    const corolla = vehicles.find(vehicle => vehicle.id === "corolla");
    vehicles.forEach(vehicle => {
      if (vehicle.repair === true) {
        vehicle.repair = false;
        garageMigrated = true;
      }
    });
    if (corolla) {
      const sampleHistory = [
        ["Oil & filter change", "Rs. 4,200", "12 Aug 2026"],
        ["AC service", "Rs. 5,800", "3 Mar 2026"],
        ["Battery replacement", "Rs. 11,500", "18 Nov 2025"]
      ];
      const sampleAppointments = [
        ["15 MAY 2026", "Wheel alignment", "10:00 AM", "General service"],
        ["28 MAY 2026", "AC deep cleaning", "02:30 PM", "Cooling system"]
      ];
      const history = corolla.history.filter(entry =>
        !sampleHistory.some(sample => sample.every((value, index) => entry[index] === value))
      );
      const appointments = corolla.appointments.filter(entry =>
        !sampleAppointments.some(sample => sample.every((value, index) => entry[index] === value))
      );
      garageMigrated = garageMigrated || history.length !== corolla.history.length ||
        appointments.length !== corolla.appointments.length;
      corolla.history = history;
      corolla.appointments = appointments;
    }
    vehicles.forEach(vehicle => {
      const appointments = vehicle.appointments.filter(entry =>
        String(entry[1]).trim().toLowerCase() !== "brake service"
      );
      if (appointments.length !== vehicle.appointments.length) {
        vehicle.appointments = appointments;
        garageMigrated = true;
      }
    });
    if (vehicles.some(vehicle => vehicle.id === savedState.selectedVehicleId)) {
      selectedVehicleId = savedState.selectedVehicleId;
    } else {
      selectedVehicleId = vehicles[0]?.id || null;
    }
  }
} catch (error) {
  storageMessage = "Saved vehicle data could not be read. The default vehicles are loaded; changes may not persist.";
}

function makeElement(tag, className, text) {
  const element = document.createElement(tag);
  if (className) element.className = className;
  if (text !== undefined) element.textContent = text;
  return element;
}

function vehicleName(vehicle) {
  return `${vehicle.make} ${vehicle.model} - ${vehicle.year}`;
}

function showDialogView(view) {
  dialogViews.forEach(section => {
    section.hidden = section.dataset.dialogView !== view;
  });
  dialogTitle.textContent = view === "add" ? "Add a vehicle" :
    view === "delete" ? "Remove vehicle" : "Manage vehicles";
  if (!vehicleDialog.open) vehicleDialog.showModal();
  if (view === "add") addVehicleForm.elements.make.focus();
}

function persistGarage() {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ vehicles, selectedVehicleId }));
    storageMessage = "";
    return true;
  } catch (error) {
    storageMessage = "The browser could not save your garage. Your changes will last only until this page is closed.";
    return false;
  }
}

function renderManager() {
  managedVehicles.replaceChildren();
  if (storageMessage) dialogMessage.textContent = storageMessage;
  dialogMessage.hidden = !storageMessage;

  if (!vehicles.length) {
    managedVehicles.append(makeElement("p", "empty-garage", "No vehicles saved yet."));
    return;
  }

  vehicles.forEach(vehicle => {
    const item = makeElement("div", "managed-vehicle");
    const details = makeElement("div", "managed-vehicle-details");
    details.append(
      makeElement("strong", "", vehicleName(vehicle)),
      makeElement("span", "", vehicle.registration)
    );
    const removeButton = makeElement("button", "btn ghost", "Remove");
    removeButton.type = "button";
    removeButton.dataset.removeVehicle = vehicle.id;
    item.append(details, removeButton);
    managedVehicles.append(item);
  });
}

function renderChips() {
  const chips = document.getElementById("vehicle-chips");
  chips.replaceChildren();
  vehicles.forEach(vehicle => {
    const button = makeElement("button", "chip", vehicle.model);
    button.type = "button";
    button.dataset.vehicle = vehicle.id;
    button.setAttribute("aria-pressed", "false");
    chips.append(button);
  });

  const addButton = makeElement("button", "chip add", "+ Add vehicle");
  addButton.id = "add-vehicle";
  addButton.type = "button";
  addButton.addEventListener("click", openAddForm);
  chips.append(addButton);
}

function renderRepair(vehicle) {
  const card = document.getElementById("active-repair-card");
  card.replaceChildren(makeElement("h2", "", "Active repair"));
  const repair = vehicle?.repair && typeof vehicle.repair === "object" ? vehicle.repair : null;

  if (!repair) {
    card.append(makeElement("p", "vehicle-card-copy", "No active repair for this vehicle."));
    if (vehicle) {
      const bookingLink = Object.assign(makeElement("a", "btn w", "Book a service"), {
        href: `${bookingHref}?vehicle=${encodeURIComponent(vehicle.id)}`
      });
      card.append(bookingLink);
    }
    return;
  }

  const statusLabels = {
    checked_in: "Vehicle checked in",
    in_progress: "Repair in progress",
    awaiting_approval: "Waiting for your approval",
    ready_for_pickup: "Ready for pickup",
    completed: "Repair completed"
  };
  const stage = Number(repair.stage);
  const totalStages = Number(repair.totalStages);
  card.append(
    makeElement("span", "tag", statusLabels[repair.status] || "ACTIVE REPAIR"),
    makeElement("p", "vehicle-card-copy",
      `${repair.service || "Service"}${Number.isInteger(stage) && Number.isInteger(totalStages)
        ? ` · Stage ${stage} of ${totalStages}`
        : ""}`)
  );
  if (Number.isInteger(stage) && Number.isInteger(totalStages) && totalStages > 0) {
    const progress = makeElement("div", "bar");
    for (let index = 1; index <= Math.min(totalStages, 20); index += 1) {
      progress.append(makeElement("i", index < stage ? "d" : index === stage ? "h" : ""));
    }
    card.append(progress);
  }
  if (repair.estimatedCompletion) {
    card.append(makeElement("p", "vehicle-repair-eta", `Est. completion ${repair.estimatedCompletion}`));
  }
  if (repair.mechanic) {
    card.append(makeElement("p", "vehicle-repair-eta", `Mechanic: ${repair.mechanic}`));
  }
  card.append(Object.assign(makeElement("a", "btn w", "Track repair"), { href: repairHref }));
}

function renderVehicle(vehicleId) {
  const vehicle = vehicles.find(item => item.id === vehicleId);
  const details = document.querySelector(".veh");
  const emptyState = document.getElementById("vehicle-empty-state");
  details.hidden = !vehicle;
  emptyState.hidden = Boolean(vehicle);
  selectedVehicleId = vehicle?.id || null;

  document.querySelectorAll("[data-vehicle]").forEach(button => {
    const selected = button.dataset.vehicle === selectedVehicleId;
    button.classList.toggle("on", selected);
    button.setAttribute("aria-pressed", String(selected));
  });

  if (!vehicle) {
    renderRepair(null);
    return;
  }

  document.getElementById("vehicle-title").textContent = vehicleName(vehicle);
  document.getElementById("vehicle-plate").textContent = vehicle.registration;
  document.getElementById("vehicle-make").textContent = vehicle.make;
  document.getElementById("vehicle-model").textContent = vehicle.model;
  document.getElementById("vehicle-year").textContent = vehicle.year;
  document.getElementById("vehicle-registration").textContent = vehicle.registration;
  document.getElementById("vehicle-last-service").textContent = vehicle.lastService;

  const image = imagePaths[vehicle.imageKey] || imagePaths.generic;
  vehicleImage.onerror = () => {
    vehicleImage.onerror = null;
    vehicleImage.src = imagePaths.generic;
    vehicleImage.alt = `${vehicle.make} ${vehicle.model} photo unavailable`;
  };
  vehicleImage.src = image;
  vehicleImage.alt = vehicle.imageKey === "generic" ? "Generic car illustration" :
    vehicle.imageKey === "cultus" ? "Suzuki Cultus" : "Toyota Corolla sedan";

  renderRepair(vehicle);
}

function openAddForm() {
  addVehicleForm.reset();
  showDialogView("add");
}

function formatLastService(value) {
  if (!value) return "No service recorded";
  const [year, month, day] = value.split("-").map(Number);
  return new Intl.DateTimeFormat("en-GB", { day: "numeric", month: "short", year: "numeric" })
    .format(new Date(year, month - 1, day));
}

document.getElementById("edit-vehicle").addEventListener("click", () => {
  renderManager();
  showDialogView("manager");
});
document.getElementById("add-vehicle").addEventListener("click", openAddForm);
document.querySelector("[data-open-add]").addEventListener("click", openAddForm);
document.querySelector("[data-dialog-close]").addEventListener("click", () => vehicleDialog.close());
document.querySelector("[data-back-manager]").addEventListener("click", () => {
  addVehicleForm.reset();
  renderManager();
  showDialogView("manager");
});

document.getElementById("vehicle-chips").addEventListener("click", event => {
  const button = event.target.closest("[data-vehicle]");
  if (button) {
    renderVehicle(button.dataset.vehicle);
    persistGarage();
  }
});

managedVehicles.addEventListener("click", event => {
  const button = event.target.closest("[data-remove-vehicle]");
  if (!button) return;
  pendingDeleteId = button.dataset.removeVehicle;
  const vehicle = vehicles.find(item => item.id === pendingDeleteId);
  if (!vehicle) return;
  deleteVehicleMessage.textContent = `Delete ${vehicleName(vehicle)} (${vehicle.registration})?`;
  showDialogView("delete");
});

document.querySelector("[data-keep-vehicle]").addEventListener("click", () => {
  pendingDeleteId = null;
  renderManager();
  showDialogView("manager");
});

document.querySelector("[data-delete-vehicle]").addEventListener("click", () => {
  if (!pendingDeleteId) return;
  const wasSelected = pendingDeleteId === selectedVehicleId;
  vehicles = vehicles.filter(vehicle => vehicle.id !== pendingDeleteId);
  pendingDeleteId = null;
  if (wasSelected) selectedVehicleId = vehicles[0]?.id || null;
  renderChips();
  renderVehicle(selectedVehicleId);
  persistGarage();
  renderManager();
  dialogMessage.textContent = storageMessage || "Vehicle deleted.";
  dialogMessage.hidden = false;
  showDialogView("manager");
});

addVehicleForm.addEventListener("submit", event => {
  event.preventDefault();
  if (!addVehicleForm.reportValidity()) return;

  const formData = new FormData(addVehicleForm);
  const registration = String(formData.get("registration")).trim().toUpperCase();
  if (vehicles.some(vehicle => vehicle.registration.toUpperCase() === registration)) {
    const registrationInput = addVehicleForm.elements.registration;
    registrationInput.setCustomValidity("A vehicle with this registration is already in your garage.");
    registrationInput.reportValidity();
    registrationInput.addEventListener("input", () => registrationInput.setCustomValidity(""), { once: true });
    return;
  }

  const make = String(formData.get("make")).trim();
  const model = String(formData.get("model")).trim();
  const year = String(formData.get("year")).trim();
  const vehicle = {
    id: `vehicle-${Date.now()}`,
    make,
    model,
    year,
    registration,
    lastService: formatLastService(String(formData.get("lastService"))),
    imageKey: "generic",
    history: [],
    repair: false,
    appointments: []
  };

  vehicles.push(vehicle);
  selectedVehicleId = vehicle.id;
  renderChips();
  renderVehicle(vehicle.id);
  persistGarage();
  renderManager();
  addVehicleForm.reset();
  showDialogView("manager");
});

document.querySelectorAll("[data-open-add]").forEach(button => {
  if (button !== document.querySelector("[data-open-add]")) {
    button.addEventListener("click", openAddForm);
  }
});

window.addEventListener("storage", event => {
  if (event.key !== STORAGE_KEY || !event.newValue) return;
  try {
    const savedState = JSON.parse(event.newValue);
    if (!savedState || !Array.isArray(savedState.vehicles) || !savedState.vehicles.every(isVehicle)) {
      throw new Error("Saved garage data has an invalid format.");
    }
    vehicles = savedState.vehicles;
    selectedVehicleId = vehicles.some(vehicle => vehicle.id === selectedVehicleId)
      ? selectedVehicleId
      : vehicles.some(vehicle => vehicle.id === savedState.selectedVehicleId)
        ? savedState.selectedVehicleId
        : vehicles[0]?.id || null;
    renderChips();
    renderVehicle(selectedVehicleId);
  } catch (error) {
    storageMessage = "Customer repair data changed but could not be read. Reload My vehicles to try again.";
  }
});

renderChips();
renderVehicle(selectedVehicleId);
if (!storageMessage && garageMigrated) persistGarage();
