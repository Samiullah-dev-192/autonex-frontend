const loginForm = document.getElementById("admin-login-form");
const loginError = document.getElementById("login-error");

(async () => {
  const existingUser = window.AutoNexApi.currentUser();
  if (existingUser?.role === "Admin") {
    sessionStorage.setItem("autonex-admin-auth", "true");
    window.location.replace("index.html");
  }
})();

loginForm.addEventListener("submit", async event => {
  event.preventDefault();
  const formData = new FormData(loginForm);
  const email = String(formData.get("email")).trim();
  const password = String(formData.get("password"));
  const submit = loginForm.querySelector('button[type="submit"]');
  submit.disabled = true;
  loginError.textContent = "";
  try {
    const user = await window.AutoNexApi.login(email, password);
    if (user.role !== "Admin") {
      window.AutoNexApi.clearSession();
      throw new Error("This account does not have administrator access.");
    }
    sessionStorage.setItem("autonex-admin-auth", "true");
    window.location.replace("index.html");
  } catch (error) {
    loginError.textContent = error.message || "Unable to sign in. Check that the API is running.";
    submit.disabled = false;
  }
});
