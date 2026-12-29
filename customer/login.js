const loginForm = document.getElementById("customer-login-form");
const signupForm = document.getElementById("customer-signup-form");
const loginError = document.getElementById("login-error");
const signupError = document.getElementById("signup-error");
const showSignupWrap = document.getElementById("show-signup-wrap");
const showLoginWrap = document.getElementById("show-login-wrap");

function continueToRequestedPage() {
  const requestedPage = new URLSearchParams(window.location.search).get("next");
  const allowedPages = ["book-service.html", "invoices.html", "repair-tracking.html", "vehicle-details.html"];
  window.location.replace(allowedPages.includes(requestedPage) ? requestedPage : "book-service.html");
}

function authErrorMessage(error) {
  return error instanceof TypeError
    ? "Cannot reach the AutoNex API. Double-click Start AutoNex.cmd, wait for it to open the browser, then try again."
    : error.message || "Unable to complete the request.";
}

if (window.AutoNexApi.currentUser()?.userId === "local-demo-customer") {
  window.AutoNexApi.clearSession();
}

if (window.AutoNexApi.currentUser()?.role === "Customer") {
  continueToRequestedPage();
}

loginForm.addEventListener("submit", async event => {
  event.preventDefault();
  const formData = new FormData(loginForm);
  const email = String(formData.get("email")).trim();
  const password = String(formData.get("password"));
  const submitButton = loginForm.querySelector('button[type="submit"]');
  submitButton.disabled = true;
  loginError.textContent = "";
  try {
    const user = await window.AutoNexApi.login(email, password);
    if (user.role !== "Customer") {
      window.AutoNexApi.clearSession();
      throw new Error("This account does not have customer access.");
    }
    continueToRequestedPage();
  } catch (error) {
    loginError.textContent = authErrorMessage(error);
    submitButton.disabled = false;
  }
});

document.getElementById("show-signup").addEventListener("click", () => {
  loginForm.hidden = true;
  showSignupWrap.hidden = true;
  signupForm.hidden = false;
  showLoginWrap.hidden = false;
});

document.getElementById("show-login").addEventListener("click", () => {
  signupForm.hidden = true;
  showLoginWrap.hidden = true;
  loginForm.hidden = false;
  showSignupWrap.hidden = false;
});

signupForm.addEventListener("submit", async event => {
  event.preventDefault();
  const formData = new FormData(signupForm);
  const name = String(formData.get("name")).trim();
  const email = String(formData.get("email")).trim();
  const password = String(formData.get("password"));
  const submitButton = signupForm.querySelector('button[type="submit"]');
  submitButton.disabled = true;
  signupError.textContent = "";
  try {
    const user = await window.AutoNexApi.register(name, email, password);
    if (user.role !== "Customer") {
      window.AutoNexApi.clearSession();
      throw new Error("This account does not have customer access.");
    }
    continueToRequestedPage();
  } catch (error) {
    const message = authErrorMessage(error);
    if (message === "An account with that email already exists.") {
      signupForm.hidden = true;
      showLoginWrap.hidden = true;
      loginForm.hidden = false;
      showSignupWrap.hidden = false;
      loginForm.elements.email.value = email;
      loginError.textContent = "This email already has an account. Sign in with that email and its password.";
    } else {
      signupError.textContent = message;
    }
    submitButton.disabled = false;
  }
});
