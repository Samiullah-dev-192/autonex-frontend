const toastElement = document.getElementById("customer-toast");
let customerToastTimer;

function showCustomerToast(message) {
  if (!toastElement) return;
  toastElement.textContent = message;
  toastElement.classList.add("visible");
  window.clearTimeout(customerToastTimer);
  customerToastTimer = window.setTimeout(() => toastElement.classList.remove("visible"), 2500);
}

document.querySelectorAll("[data-approval]").forEach(button => {
  button.addEventListener("click", () => {
    const approvalBox = button.closest(".approval-box");
    const approved = button.dataset.approval === "approve";
    approvalBox.innerHTML = `<div class="status-box" role="status"><div class="muted">Additional work ${approved ? "approved" : "declined"}</div><strong>${approved ? "Repair will continue" : "Original estimate only"}</strong></div>`;
    showCustomerToast(approved ? "Additional work approved." : "Additional work declined.");
  });
});
