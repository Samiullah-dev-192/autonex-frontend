(() => {
  const API_BASE = localStorage.getItem("autonex.api-url") || "http://127.0.0.1:5137";
  const TOKEN_KEY = "autonex.api-token";
  const USER_KEY = "autonex.api-user";

  function currentUser() {
    try {
      return JSON.parse(localStorage.getItem(USER_KEY) || "null");
    } catch {
      return null;
    }
  }

  function setSession(user) {
    localStorage.setItem(TOKEN_KEY, user.token);
    localStorage.setItem(USER_KEY, JSON.stringify({
      userId: user.userId,
      name: user.name,
      email: user.email,
      role: user.role
    }));
  }

  function clearSession() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  }

  async function request(path, { method = "GET", body, auth = true } = {}) {
    const token = localStorage.getItem(TOKEN_KEY);
    const response = await fetch(`${API_BASE}/api/${path}`, {
      method,
      headers: {
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
        ...(auth && token ? { Authorization: `Bearer ${token}` } : {})
      },
      body: body === undefined ? undefined : JSON.stringify(body)
    });
    const text = await response.text();
    let data = null;
    if (text) {
      try {
        data = JSON.parse(text);
      } catch {
        data = text;
      }
    }
    if (!response.ok) {
      if (response.status === 401 && auth) clearSession();
      const isHtml = response.headers.get("content-type")?.includes("text/html");
      const message = isHtml
        ? `The AutoNex API returned an error (${response.status}). Check the API window for details.`
        : typeof data === "string"
          ? data
          : data?.message || data?.title || `API request failed (${response.status}).`;
      throw new Error(message);
    }
    return data;
  }

  async function login(email, password) {
    const response = await request("auth/login", {
      method: "POST",
      body: { email, password },
      auth: false
    });
    setSession(response);
    return response;
  }

  async function register(name, email, password) {
    const response = await request("auth/register", {
      method: "POST",
      body: { name, email, password },
      auth: false
    });
    setSession(response);
    return response;
  }

  function mountAccount(container, onChange = () => {}) {
    if (!container) return;

    function render() {
      const user = currentUser();
      if (user) {
        container.innerHTML = `
          <div class="api-account-row">
            <p>Signed in as <strong></strong><span></span></p>
            <button type="button" class="btn ghost" data-api-logout>Sign out</button>
          </div>`;
        container.querySelector("strong").textContent = user.name;
        container.querySelector("span").textContent = ` · ${user.role}`;
        container.querySelector("[data-api-logout]").addEventListener("click", () => {
          clearSession();
          render();
          onChange(null);
        });
        return;
      }

      container.innerHTML = `
        <div class="api-account-heading">
          <div><strong>Connect your AutoNex account</strong><p>Sign in or create an account to save bookings to the repair system.</p></div>
          <div class="api-account-tabs">
            <button type="button" class="api-tab active" data-api-mode="login">Sign in</button>
            <button type="button" class="api-tab" data-api-mode="register">Create account</button>
          </div>
        </div>
        <form class="api-account-form">
          <label data-api-name hidden>Full name<input name="name" autocomplete="name" minlength="2" maxlength="100"></label>
          <label>Email<input name="email" type="email" autocomplete="email" required></label>
          <label>Password<input name="password" type="password" autocomplete="current-password" minlength="10" maxlength="200" required></label>
          <p class="api-account-error" role="alert" hidden></p>
          <button type="submit" class="btn">Sign in</button>
        </form>`;

      let mode = "login";
      const form = container.querySelector("form");
      const nameLabel = container.querySelector("[data-api-name]");
      const password = form.elements.password;
      const submit = form.querySelector('button[type="submit"]');
      const error = container.querySelector(".api-account-error");
      container.querySelectorAll("[data-api-mode]").forEach(button => {
        button.addEventListener("click", () => {
          mode = button.dataset.apiMode;
          container.querySelectorAll("[data-api-mode]").forEach(tab =>
            tab.classList.toggle("active", tab === button));
          nameLabel.hidden = mode !== "register";
          nameLabel.querySelector("input").required = mode === "register";
          password.autocomplete = mode === "register" ? "new-password" : "current-password";
          submit.textContent = mode === "register" ? "Create account" : "Sign in";
          error.hidden = true;
        });
      });
      form.addEventListener("submit", async event => {
        event.preventDefault();
        const values = Object.fromEntries(new FormData(form).entries());
        submit.disabled = true;
        error.hidden = true;
        try {
          const user = mode === "register"
            ? await register(String(values.name).trim(), String(values.email).trim(), String(values.password))
            : await login(String(values.email).trim(), String(values.password));
          render();
          onChange(user);
        } catch (requestError) {
          error.textContent = requestError.message;
          error.hidden = false;
        } finally {
          submit.disabled = false;
        }
      });
    }

    render();
  }

  window.AutoNexApi = {
    baseUrl: API_BASE,
    currentUser,
    request,
    login,
    register,
    clearSession,
    mountAccount
  };
})();
