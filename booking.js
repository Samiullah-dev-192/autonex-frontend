const BASE = 5000;
const currentUser = window.AutoNexApi?.currentUser();
if (window.AutoNexApi && (!currentUser || currentUser.role !== "Customer")) {
  const loginPath = document.body.dataset.customerLogin;
  if (loginPath) window.location.replace(`${loginPath}?next=book-service.html`);
}
const PRIORITY_FEE = 1500;
const NORMAL_WAIT_DAYS = 10;
const PRIORITY_NOTICE_DAYS = 1;
const GARAGE_STORAGE_KEY = "autonex.vehicles.v1";
const requestedVehicleId = new URLSearchParams(window.location.search).get("vehicle");
const defaultVehicles = [
  {
    id: "corolla", make: "Toyota", model: "Corolla", year: "2020",
    registration: "LEC 20 1183", lastService: "12 Aug 2026",
    imageKey: "corolla", history: [], repair: false, appointments: []
  },
  {
    id: "cultus", make: "Suzuki", model: "Cultus", year: "2021",
    registration: "LEE 21 1034", lastService: "No service recorded",
    imageKey: "cultus", history: [], repair: false, appointments: []
  }
];
const monthNames = new Intl.DateTimeFormat("en", { month: "long", year: "numeric" });
const today = new Date();
today.setHours(0, 0, 0, 0);

const calendar = document.getElementById("cal");
const monthLabel = document.getElementById("monthLabel");
const availabilityNote = document.getElementById("availabilityNote");
const slotAvailabilityNote = document.getElementById("slotAvailabilityNote");
const slotButtons = [...document.querySelectorAll(".slot")];
const previousMonthButton = document.getElementById("previousMonth");
const nextMonthButton = document.getElementById("nextMonth");
const feeRow = document.getElementById("feeRow");
const total = document.getElementById("total");
const serviceTypes = document.getElementById("types");
const vehicleSelect = document.getElementById("bookingVehicle");
const vehiclePrompt = document.getElementById("vehiclePrompt");
const bookingMessage = document.getElementById("bookingMessage");
const confirmBookingButton = document.getElementById("confirmBooking");
const viewAppointmentsLink = document.getElementById("viewVehicleAppointments");
const viewBookingInvoiceLink = document.getElementById("viewBookingInvoice");
const partsSearch = document.getElementById("partsSearch");
const partsResults = document.getElementById("partsResults");
const selectedPartsContainer = document.getElementById("selectedParts");
const partsBreakdown = document.getElementById("partsBreakdown");
const weekdayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
let selectedType = "normal";
let selectedService = null;
let serviceStatus = "loading";
let serviceError = "";
let selectedDate = null;
let displayedMonth = new Date(today.getFullYear(), today.getMonth(), 1);
let unavailableSlots = new Set();
let slotAvailabilityStatus = "loading";
let slotAvailabilityError = "";
let garage = { vehicles: defaultVehicles, selectedVehicleId: "corolla" };
let garageError = "";
let bookingConfirmed = false;
let selectedParts = [];
let garageMigrated = false;
let inventoryItems = [];
let inventoryStatus = "loading";
let inventoryError = "";

function formatPrice(amount) {
  return `Rs. ${amount.toLocaleString("en-US")}`;
}

function bookingTotal() {
  return (selectedService?.basePrice ?? BASE) + (selectedType === "priority" ? PRIORITY_FEE : 0) +
    selectedParts.reduce((sum, part) => sum + part.price * part.quantity, 0);
}

function updateTotal() {
  const serviceRow = document.querySelector(".sum > .row");
  if (selectedService && serviceRow) {
    const labels = serviceRow.querySelectorAll("span");
    labels[0].textContent = selectedService.name;
    labels[1].textContent = formatPrice(selectedService.basePrice);
  }
  total.textContent = formatPrice(bookingTotal()).toUpperCase();
}

async function loadServiceCatalog() {
  try {
    const services = await window.AutoNexApi.request("services/catalog", { auth: false });
    if (!Array.isArray(services) || !services.length ||
        services.some(service => !service.id || !service.name || !Number.isFinite(Number(service.basePrice)))) {
      throw new Error("The service catalog returned an invalid response.");
    }
    selectedService = services.find(service => service.id === "general-service") || services[0];
    serviceStatus = "ready";
    serviceError = "";
    updateTotal();
  } catch (error) {
    selectedService = null;
    serviceStatus = "error";
    serviceError = error.message || "Available services could not be loaded.";
    showBookingMessage(serviceError, true);
  }
}

function isVehicle(value) {
  return value && typeof value.id === "string" &&
    typeof value.make === "string" && typeof value.model === "string" &&
    typeof value.year === "string" && typeof value.registration === "string" &&
    typeof value.lastService === "string" && Array.isArray(value.history) &&
    Array.isArray(value.appointments) &&
    ["corolla", "cultus", "generic"].includes(value.imageKey);
}

try {
  const savedGarage = localStorage.getItem(GARAGE_STORAGE_KEY);
  if (savedGarage) {
    const savedState = JSON.parse(savedGarage);
    if (!savedState || !Array.isArray(savedState.vehicles) || !savedState.vehicles.every(isVehicle)) {
      throw new Error("Saved vehicle data has an invalid format.");
    }
    garage = savedState;
    garage.vehicles.forEach(vehicle => {
      if (vehicle.repair === true) {
        vehicle.repair = false;
        garageMigrated = true;
      }
    });
    const corolla = garage.vehicles.find(vehicle => vehicle.id === "corolla");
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
    garage.vehicles.forEach(vehicle => {
      const appointments = vehicle.appointments.filter(entry =>
        String(entry[1]).trim().toLowerCase() !== "brake service"
      );
      if (appointments.length !== vehicle.appointments.length) {
        vehicle.appointments = appointments;
        garageMigrated = true;
      }
    });
    if (!garage.vehicles.some(vehicle => vehicle.id === garage.selectedVehicleId)) {
      garage.selectedVehicleId = garage.vehicles[0]?.id || null;
    }
    if (garageMigrated) localStorage.setItem(GARAGE_STORAGE_KEY, JSON.stringify(garage));
  }
} catch (error) {
  garage = { vehicles: [], selectedVehicleId: null };
  garageError = "Saved vehicle data could not be read. Please reopen My vehicles before booking.";
}

function renderVehicleOptions() {
  vehicleSelect.replaceChildren();
  if (garageError || !garage.vehicles.length) {
    const option = new Option(garageError ? "Vehicle list unavailable" : "No vehicles in your garage", "");
    option.disabled = true;
    option.selected = true;
    vehicleSelect.append(option);
    vehicleSelect.disabled = true;
    vehiclePrompt.hidden = false;
    confirmBookingButton.disabled = true;
    showBookingMessage(garageError || "Add a vehicle in My vehicles before confirming a service booking.", true);
    return;
  }

  garage.vehicles.forEach(vehicle => {
    vehicleSelect.add(new Option(
      `${vehicle.make} ${vehicle.model} (${vehicle.year}) · ${vehicle.registration}`,
      vehicle.id
    ));
  });
  const requestedVehicleExists = garage.vehicles.some(vehicle => vehicle.id === requestedVehicleId);
  vehicleSelect.value = requestedVehicleExists
    ? requestedVehicleId
    : garage.vehicles.some(vehicle => vehicle.id === garage.selectedVehicleId)
      ? garage.selectedVehicleId
      : garage.vehicles[0].id;
  garage.selectedVehicleId = vehicleSelect.value;
  vehiclePrompt.hidden = true;
}

function showBookingMessage(message, isError = false) {
  bookingMessage.textContent = message;
  bookingMessage.dataset.error = String(isError);
  bookingMessage.hidden = false;
}

async function loadInventory() {
  inventoryStatus = "loading";
  renderPartResults();
  try {
    const items = await window.AutoNexApi.request("inventory/catalog", { auth: false });
    if (!Array.isArray(items)) throw new Error("The inventory catalog returned an invalid response.");
    inventoryItems = items;
    inventoryStatus = "ready";
    inventoryError = "";
    selectedParts = selectedParts.map(part => {
      const current = inventoryItems.find(item => item.id === part.inventoryItemId);
      return {
        ...part,
        price: current?.price ?? part.price,
        availableQuantity: current?.quantity ?? 0
      };
    });
  } catch (error) {
    inventoryStatus = "error";
    inventoryError = error.message || "Inventory could not be loaded.";
  }
  renderPartResults();
  renderSelectedParts();
}

function renderSelectedParts() {
  selectedPartsContainer.replaceChildren();
  selectedParts.forEach(part => {
    const chip = document.createElement("span");
    chip.className = "selected-part";
    const name = document.createElement("span");
    name.className = "selected-part-name";
    name.textContent = `${part.name} · ${formatPrice(part.price)} each`;
    const quantity = document.createElement("input");
    quantity.type = "number";
    quantity.min = "1";
    quantity.max = String(part.availableQuantity);
    quantity.value = String(part.quantity);
    quantity.dataset.partQuantity = part.inventoryItemId;
    quantity.setAttribute("aria-label", `Quantity for ${part.name}; ${part.availableQuantity} available`);
    const remove = document.createElement("button");
    remove.type = "button";
    remove.textContent = "×";
    remove.setAttribute("aria-label", `Remove ${part.name}`);
    remove.dataset.removePart = part.inventoryItemId;
    chip.append(name, quantity, remove);
    selectedPartsContainer.append(chip);
  });
  partsBreakdown.replaceChildren();
  selectedParts.forEach(part => {
    const row = document.createElement("div");
    row.className = "row selected-part-row";
    const name = document.createElement("span");
    name.textContent = `${part.name} × ${part.quantity}`;
    const price = document.createElement("span");
    price.textContent = formatPrice(part.price * part.quantity);
    row.append(name, price);
    partsBreakdown.append(row);
  });
  updateTotal();
}

function renderPartResults() {
  partsResults.replaceChildren();
  if (inventoryStatus === "loading") {
    const loading = document.createElement("p");
    loading.className = "parts-empty";
    loading.textContent = "Loading workshop inventory…";
    partsResults.append(loading);
    return;
  }
  if (inventoryStatus === "error") {
    const error = document.createElement("p");
    error.className = "parts-empty";
    error.textContent = `Workshop inventory is unavailable: ${inventoryError}`;
    partsResults.append(error);
    return;
  }

  const query = partsSearch.value.trim().toLocaleLowerCase();

  const matchingParts = inventoryItems.filter(part =>
    (!query || part.name.toLocaleLowerCase().includes(query)) &&
    !selectedParts.some(selected => selected.inventoryItemId === part.id)
  );
  const matches = query ? matchingParts : matchingParts.slice(0, 5);
  if (!matches.length) {
    const empty = document.createElement("p");
    empty.className = "parts-empty";
    empty.textContent = inventoryItems.length
      ? "No matching parts left to add."
      : "The workshop has not added any inventory items yet.";
    partsResults.append(empty);
    return;
  }

  matches.forEach(part => {
    const option = document.createElement("button");
    option.type = "button";
    option.className = "part-option";
    option.disabled = part.quantity < 1;
    const details = document.createElement("span");
    details.className = "part-option-details";
    const name = document.createElement("span");
    name.textContent = part.name;
    details.append(name);
    if (part.description) {
      const description = document.createElement("small");
      description.textContent = part.description;
      details.append(description);
    }
    const price = document.createElement("strong");
    price.textContent = part.quantity > 0
      ? `${formatPrice(part.price)} · ${part.quantity} available`
      : "Out of stock";
    option.append(details, price);
    option.dataset.addPart = part.id;
    partsResults.append(option);
  });
}

function addPart(partId) {
  const part = inventoryItems.find(item => item.id === partId);
  if (!part || part.quantity < 1 || selectedParts.some(item => item.inventoryItemId === partId)) return;
  clearBookingConfirmation();
  selectedParts.push({
    inventoryItemId: part.id,
    name: part.name,
    price: part.price,
    quantity: 1,
    availableQuantity: part.quantity
  });
  partsSearch.value = "";
  renderPartResults();
  renderSelectedParts();
  partsSearch.focus();
}

function clearBookingConfirmation() {
  if (!bookingConfirmed) return;
  bookingConfirmed = false;
  confirmBookingButton.disabled = false;
  confirmBookingButton.textContent = "Confirm booking";
  bookingMessage.hidden = true;
  viewAppointmentsLink.hidden = true;
  viewBookingInvoiceLink.hidden = true;
}

partsSearch.addEventListener("input", renderPartResults);
partsSearch.addEventListener("focus", renderPartResults);
partsSearch.addEventListener("keydown", event => {
  if (event.key === "Enter") {
    const firstOption = partsResults.querySelector("[data-add-part]");
    if (!firstOption) return;
    event.preventDefault();
    addPart(firstOption.dataset.addPart);
  }
});

partsResults.addEventListener("click", event => {
  const option = event.target.closest("[data-add-part]");
  if (option) addPart(option.dataset.addPart);
});

selectedPartsContainer.addEventListener("change", event => {
  const input = event.target.closest("[data-part-quantity]");
  if (!input) return;
  const part = selectedParts.find(item => item.inventoryItemId === input.dataset.partQuantity);
  if (!part) return;
  const quantity = Number(input.value);
  if (!Number.isInteger(quantity) || quantity < 1 || quantity > part.availableQuantity) {
    showBookingMessage(
      `Only ${part.availableQuantity} ${part.name} available. Choose a quantity within stock.`,
      true);
    input.value = String(part.quantity);
    return;
  }
  clearBookingConfirmation();
  part.quantity = quantity;
  renderSelectedParts();
});

selectedPartsContainer.addEventListener("click", event => {
  const remove = event.target.closest("[data-remove-part]");
  if (!remove) return;
  clearBookingConfirmation();
  selectedParts = selectedParts.filter(part => part.inventoryItemId !== remove.dataset.removePart);
  renderPartResults();
  renderSelectedParts();
});

function addDays(date, days) {
  const result = new Date(date);
  result.setDate(result.getDate() + days);
  return result;
}

function dateKey(date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

function earliestDate() {
  return addDays(today, selectedType === "normal" ? NORMAL_WAIT_DAYS : PRIORITY_NOTICE_DAYS);
}

function isBookable(date) {
  return date >= earliestDate() && date.getDay() !== 0;
}

function firstBookableDate(fromDate) {
  const candidate = new Date(fromDate);
  while (!isBookable(candidate)) candidate.setDate(candidate.getDate() + 1);
  return candidate;
}

function slotTimestamp(date, button) {
  const [hours, minutes] = button.textContent.trim().split(":").map(Number);
  const slotDate = new Date(date);
  slotDate.setHours(hours, minutes, 0, 0);
  return slotDate.getTime();
}

function hasAvailableSlot(date) {
  return slotButtons.some(slot =>
    !slot.classList.contains("x") && !unavailableSlots.has(slotTimestamp(date, slot))
  );
}

function findAvailableBookableDate(fromDate) {
  const candidate = new Date(fromDate);
  for (let day = 0; day <= 366; day += 1) {
    if (isBookable(candidate) && hasAvailableSlot(candidate)) return candidate;
    candidate.setDate(candidate.getDate() + 1);
  }
  return null;
}

function renderSlots() {
  slotButtons.forEach(slot => {
    const fixedUnavailable = slot.classList.contains("x");
      const waitingForAvailability = !selectedDate || slotAvailabilityStatus !== "ready";
      const occupied = !waitingForAvailability && unavailableSlots.has(slotTimestamp(selectedDate, slot));
      slot.hidden = occupied || (!fixedUnavailable && waitingForAvailability);
      slot.disabled = fixedUnavailable || waitingForAvailability || occupied;
    if (slot.disabled) {
      slot.classList.remove("sel");
      slot.setAttribute("aria-pressed", "false");
    }
  });

  const availableSlots = slotButtons.filter(slot => !slot.disabled && !slot.hidden);
  if (!availableSlots.some(slot => slot.classList.contains("sel"))) {
    availableSlots[0]?.classList.add("sel");
  }
  availableSlots.forEach(slot => {
    slot.setAttribute("aria-pressed", String(slot.classList.contains("sel")));
  });

  if (slotAvailabilityStatus === "loading") {
    slotAvailabilityNote.textContent = "Checking available times…";
  } else if (slotAvailabilityStatus === "error") {
    slotAvailabilityNote.textContent = `Available times could not be loaded: ${slotAvailabilityError}`;
  } else if (!selectedDate || !availableSlots.length) {
    slotAvailabilityNote.textContent = "No appointment times are available on this date. Choose another date.";
  } else {
    slotAvailabilityNote.textContent = "Times already booked by the workshop are hidden.";
  }
}

async function loadSlotAvailability() {
  slotAvailabilityStatus = "loading";
  renderSlots();
  try {
    const occupied = await window.AutoNexApi.request("repairs/availability");
    if (!Array.isArray(occupied) || occupied.some(value => !Number.isFinite(Date.parse(value)))) {
      throw new Error("The availability response was invalid.");
    }
    unavailableSlots = new Set(occupied.map(value => new Date(value).getTime()));
    slotAvailabilityStatus = "ready";
    slotAvailabilityError = "";
    if (!selectedDate || !isBookable(selectedDate) || !hasAvailableSlot(selectedDate)) {
      selectedDate = findAvailableBookableDate(earliestDate());
    }
    if (selectedDate) {
      displayedMonth = new Date(selectedDate.getFullYear(), selectedDate.getMonth(), 1);
    }
  } catch (error) {
    slotAvailabilityStatus = "error";
    slotAvailabilityError = error.message || "Refresh the page and try again.";
  }
  renderCalendar();
}

function renderCalendar() {
  monthLabel.textContent = monthNames.format(displayedMonth);
  calendar.replaceChildren();

  weekdayNames.forEach(day => {
    const heading = document.createElement("div");
    heading.className = "dh";
    heading.textContent = day;
    calendar.append(heading);
  });

  const firstDay = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth(), 1);
  const leadingDays = (firstDay.getDay() + 6) % 7;
  for (let i = 0; i < leadingDays; i += 1) {
    const emptyCell = document.createElement("button");
    emptyCell.className = "empty";
    emptyCell.disabled = true;
    emptyCell.tabIndex = -1;
    emptyCell.setAttribute("aria-hidden", "true");
    calendar.append(emptyCell);
  }

  const daysInMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() + 1, 0).getDate();
  for (let day = 1; day <= daysInMonth; day += 1) {
    const date = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth(), day);
    const button = document.createElement("button");
    const canBook = isBookable(date) &&
      (slotAvailabilityStatus !== "ready" || hasAvailableSlot(date));
    button.type = "button";
    button.textContent = String(day);
    button.dataset.date = dateKey(date);
    button.disabled = !canBook;
    if (!canBook) button.classList.add(date.getDay() === 0 ? "off" : "blocked");
    if (selectedDate && dateKey(date) === dateKey(selectedDate)) {
      button.classList.add("sel");
      button.setAttribute("aria-pressed", "true");
    } else {
      button.setAttribute("aria-pressed", "false");
    }
    calendar.append(button);
  }

  const trailingDays = (7 - (calendar.children.length % 7)) % 7;
  for (let i = 0; i < trailingDays; i += 1) {
    const emptyCell = document.createElement("button");
    emptyCell.className = "empty";
    emptyCell.disabled = true;
    emptyCell.tabIndex = -1;
    emptyCell.setAttribute("aria-hidden", "true");
    calendar.append(emptyCell);
  }

  const earliest = firstBookableDate(earliestDate());
  availabilityNote.textContent = selectedType === "normal"
    ? `Normal appointments start ${new Intl.DateTimeFormat("en", { month: "short", day: "numeric" }).format(earliest)} or later (at least 10 days ahead).`
    : `Priority appointments are available from ${new Intl.DateTimeFormat("en", { month: "short", day: "numeric" }).format(earliest)}.`;
  previousMonthButton.disabled = displayedMonth.getFullYear() === today.getFullYear() &&
    displayedMonth.getMonth() <= today.getMonth();
  renderSlots();
}

function selectServiceType(type) {
  clearBookingConfirmation();
  selectedType = type;
  const priority = type === "priority";
  serviceTypes.querySelectorAll(".type").forEach(button => {
    const selected = button.dataset.type === selectedType;
    button.classList.toggle("sel", selected);
    button.setAttribute("aria-pressed", String(selected));
  });

  feeRow.hidden = !priority;
  updateTotal();

  if (!selectedDate || !isBookable(selectedDate) ||
      (slotAvailabilityStatus === "ready" && !hasAvailableSlot(selectedDate))) {
    selectedDate = slotAvailabilityStatus === "ready"
      ? findAvailableBookableDate(earliestDate())
      : firstBookableDate(earliestDate());
  }
  if (selectedDate) displayedMonth = new Date(selectedDate.getFullYear(), selectedDate.getMonth(), 1);
  renderCalendar();
}

calendar.addEventListener("click", event => {
  const button = event.target.closest("button[data-date]");
  if (!button || button.disabled) return;
  clearBookingConfirmation();
  selectedDate = new Date(`${button.dataset.date}T00:00:00`);
  renderCalendar();
  loadSlotAvailability();
});

serviceTypes.addEventListener("click", event => {
  const button = event.target.closest(".type[data-type]");
  if (button) selectServiceType(button.dataset.type);
});

document.getElementById("slots").addEventListener("click", event => {
  const button = event.target.closest(".slot");
  if (!button || button.classList.contains("x")) return;
  clearBookingConfirmation();
  slotButtons.forEach(slot => {
    const selected = slot === button;
    slot.classList.toggle("sel", selected);
    slot.setAttribute("aria-pressed", String(selected));
  });
  button.classList.add("sel");
});

previousMonthButton.addEventListener("click", () => {
  if (previousMonthButton.disabled) return;
  displayedMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() - 1, 1);
  renderCalendar();
});

window.addEventListener("focus", () => {
  if (slotAvailabilityStatus === "ready") loadSlotAvailability();
});

nextMonthButton.addEventListener("click", () => {
  displayedMonth = new Date(displayedMonth.getFullYear(), displayedMonth.getMonth() + 1, 1);
  renderCalendar();
});

vehicleSelect.addEventListener("change", () => {
  clearBookingConfirmation();
  garage.selectedVehicleId = vehicleSelect.value;
});

confirmBookingButton.addEventListener("click", async () => {
  const vehicle = garage.vehicles.find(item => item.id === vehicleSelect.value);
  const selectedSlot = document.querySelector(".slot.sel");
  if (garageError || !vehicle) {
    showBookingMessage(garageError || "Add a vehicle in My vehicles before confirming a service booking.", true);
    return;
  }
  if (serviceStatus !== "ready" || !selectedService) {
    showBookingMessage(serviceError || "Wait for the available service list to load before booking.", true);
    return;
  }
  if (slotAvailabilityStatus !== "ready") {
    showBookingMessage("Available times are not loaded yet. Refresh the page and try again.", true);
    return;
  }
  if (!selectedDate || !isBookable(selectedDate) || !selectedSlot || selectedSlot.disabled ||
      selectedSlot.classList.contains("x")) {
    showBookingMessage("Choose an available date and time before confirming your booking.", true);
    return;
  }
  const user = window.AutoNexApi?.currentUser();
  if (!user || user.role !== "Customer") {
    showBookingMessage("Sign in with a customer account before booking.", true);
    return;
  }
  const [hours, minutes] = selectedSlot.textContent.trim().split(":").map(Number);
  const serviceDate = new Date(selectedDate);
  serviceDate.setHours(hours, minutes, 0, 0);
  const formattedDate = new Intl.DateTimeFormat("en", {
    month: "short", day: "numeric", year: "numeric"
  }).format(selectedDate);

  confirmBookingButton.disabled = true;
  showBookingMessage("Saving your booking to AutoNex...");
  try {
    const result = await window.AutoNexApi.request("repairs", {
      method: "POST",
      body: {
        vehicleMake: vehicle.make,
        vehicleModel: vehicle.model,
        vehicleYear: vehicle.year,
        vehicleRegistration: vehicle.registration,
        service: selectedService.name,
        serviceId: selectedService.id,
        serviceDate: serviceDate.toISOString(),
        isPriority: selectedType === "priority",
        parts: selectedParts.map(part => ({
          inventoryItemId: part.inventoryItemId,
          quantity: part.quantity
        }))
      }
    });
    bookingConfirmed = true;
    confirmBookingButton.textContent = "Booking submitted";
    viewAppointmentsLink.href = `repair-tracking.html?repair=${encodeURIComponent(result.id)}`;
    viewAppointmentsLink.textContent = "Track this repair";
    viewAppointmentsLink.hidden = false;
    const invoiceUrl = new URL(viewBookingInvoiceLink.getAttribute("href"), window.location.href);
    invoiceUrl.searchParams.set("repair", result.id);
    viewBookingInvoiceLink.href = invoiceUrl.href;
    viewBookingInvoiceLink.hidden = false;
    const partsMessage = result.parts.length
      ? ` Requested parts: ${result.parts.map(part => `${part.quantity} × ${part.name} (${formatPrice(part.price)} each)`).join(", ")}.`
      : "";
    showBookingMessage(`Booking submitted for ${vehicle.make} ${vehicle.model} on ${formattedDate} at ${selectedSlot.textContent.trim()}. It is awaiting workshop approval. An invoice is now available in Invoices. Estimate: ${formatPrice(result.estimate)}.${partsMessage}`);
    await loadInventory();
  } catch (error) {
    await loadInventory();
    await loadSlotAvailability();
    showBookingMessage(error.message || "The API could not save your booking. Check that the backend is running.", true);
    confirmBookingButton.disabled = false;
  }
});

renderVehicleOptions();
renderSelectedParts();
renderPartResults();
loadServiceCatalog();
loadInventory();
selectedDate = firstBookableDate(earliestDate());
renderCalendar();
loadSlotAvailability();
