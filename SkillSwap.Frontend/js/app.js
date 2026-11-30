(() => {
  "use strict";

  const defaultApiBase = "http://localhost:5138/api";
  const localHost = ["localhost", "127.0.0.1"].includes(window.location.hostname);
  const apiBase = (window.SKILLSWAP_API_BASE_URL ||
    (localHost ? `http://${window.location.hostname}:5138/api` : defaultApiBase)).replace(/\/$/, "");
  const page = document.body.dataset.page;
  const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, char => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  })[char]);
  const apiError = (response, body) => {
    const error = new Error(body?.detail || body?.title || `Request failed (${response.status}).`);
    error.status = response.status;
    return error;
  };
  async function fetchApi(url, options) {
    try {
      return await fetch(url, options);
    } catch (error) {
      if (error instanceof TypeError) {
        throw new Error(`Could not connect to SkillSwap API at ${apiBase}. Make sure the API is running; run run-all.ps1 from the workspace root.`);
      }
      throw error;
    }
  }

  async function getCsrfToken() {
    const response = await fetchApi(`${apiBase}/auth/csrf`, {
      credentials: "include",
      headers: { Accept: "application/json" }
    });
    const body = await response.json().catch(() => null);
    if (!response.ok) throw apiError(response, body);
    return body.requestToken;
  }

  async function api(path, options = {}) {
    const method = (options.method || "GET").toUpperCase();
    const headers = { Accept: "application/json", ...(options.headers || {}) };
    const requestOptions = { ...options, method, headers, credentials: "include" };
    if (options.body instanceof FormData) {
        requestOptions.body = options.body;
        delete headers["Content-Type"];
    }
    else if (options.body !== undefined && typeof options.body !== "string") {
        headers["Content-Type"] = "application/json";
        requestOptions.body = JSON.stringify(options.body);
    }
    if (!["GET", "HEAD", "OPTIONS"].includes(method)) {
      headers["X-XSRF-TOKEN"] = await getCsrfToken();
    }

    const response = await fetchApi(`${apiBase}${path}`, requestOptions);
    if (response.status === 204) return null;
    const body = await response.json().catch(() => null);
    if (!response.ok) throw apiError(response, body);
    return body;
  }

  function toast(message, kind = "success") {
    const host = document.getElementById("toast-container");
    if (!host) return;
    const item = document.createElement("div");
    item.className = `toast align-items-center text-bg-${kind} border-0`;
    item.setAttribute("role", "alert");
    item.setAttribute("aria-live", "assertive");
    item.setAttribute("aria-atomic", "true");
    item.innerHTML = `<div class="d-flex"><div class="toast-body">${escapeHtml(message)}</div>
      <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button></div>`;
    host.append(item);
    const instance = bootstrap.Toast.getOrCreateInstance(item, { delay: kind === "danger" ? 5000 : 4000 });
    item.addEventListener("hidden.bs.toast", () => item.remove(), { once: true });
    instance.show();
  }

  function handleError(error) {
    if (error.status === 401) {
      toast("Please sign in to continue.", "warning");
      return;
    }
    toast(error.message || "The request could not be completed.", "danger");
  }
  // Shared API helpers for Learning & Reviews
  window.SkillSwap = Object.freeze({
      api,
      escapeHtml,
      toast,
      handleError
  });

  async function loadNavigation() {
    const nav = document.getElementById("app-nav");
    const footer = document.getElementById("app-footer");
    if (footer) footer.innerHTML = `<div class="container text-center small text-muted">&copy; ${new Date().getFullYear()} SkillSwap — DEPI Project · Member 2: Skills &amp; Matching</div>`;
    if (!nav) return;

    let user = null;
    try {
      user = await api("/auth/me");
    } catch (error) {
      if (error.status !== 401) {
        nav.innerHTML = navigationMarkup(null);
        handleError(error);
        return;
      }
    }
    nav.innerHTML = navigationMarkup(user);
    nav.querySelector("#logout-button")?.addEventListener("click", async () => {
      try {
        await api("/auth/logout", { method: "POST" });
        window.location.href = "login.html";
      } catch (error) {
        handleError(error);
      }
    });
  }

  function navigationMarkup(user) {
    const current = {
      home: "index.html",
      login: "login.html",
      "dev-login": "dev-login.html",
      "my-skills": "my-skills.html",
      browse: "browse.html",
      matches: "matches.html",
      "learning-plans": "learning-plans.html"
    }[page];
    const link = (href, label, icon) => `<li class="nav-item"><a class="nav-link ${current === href ? "active" : ""}" href="${href}"><i class="bi ${icon} me-1"></i>${label}</a></li>`;
    return `<div class="container-xl">
      <a class="navbar-brand fw-bold fs-5" href="index.html"><i class="bi bi-lightning-charge-fill me-1 text-warning"></i>SkillSwap</a>
      <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#mainNav" aria-controls="mainNav" aria-expanded="false" aria-label="Toggle navigation"><span class="navbar-toggler-icon"></span></button>
      <div class="collapse navbar-collapse" id="mainNav">
        <ul class="navbar-nav me-auto mb-2 mb-lg-0 gap-lg-1">
          ${link("index.html", "Dashboard", "bi-house")}
          ${link("matches.html", "Matches", "bi-stars")}
          ${link("my-skills.html", "My Skills", "bi-mortarboard")}
          ${link("browse.html", "Browse", "bi-search")}
          ${link("learning-plans.html", "Learning Plans", "bi-journal-bookmark")}
        </ul>
        <div class="d-flex align-items-center gap-2">
          <span class="badge ss-gold-pill"><i class="bi bi-circle-fill me-1" style="font-size:.5rem;vertical-align:middle;"></i>5 Credits</span>
          ${user
            ? `<div class="dropdown"><button class="btn btn-sm btn-outline-light dropdown-toggle" type="button" data-bs-toggle="dropdown" aria-expanded="false"><i class="bi bi-person-circle me-1"></i>${escapeHtml(user.fullName)}</button><ul class="dropdown-menu dropdown-menu-end"><li><button id="logout-button" class="dropdown-item text-danger"><i class="bi bi-box-arrow-right me-2"></i>Logout</button></li></ul></div>`
            : `<a class="btn btn-sm btn-outline-light" href="login.html">Login</a>`}
        </div>
      </div>
    </div>`;
  }

  function skillChipClass(level) {
    return ({ Beginner: "ss-chip-beginner", Intermediate: "ss-chip-intermediate", Advanced: "ss-chip-advanced" })[level] || "";
  }

  function initials(name) {
    const pieces = String(name || "?").trim().split(/\s+/);
    return pieces.length > 1
      ? `${pieces[0][0]}${pieces[pieces.length - 1][0]}`
      : (pieces[0] || "?").slice(0, 2);
  }

  async function initializeLogin() {
    document.getElementById("login-form")?.addEventListener("submit", async event => {
      event.preventDefault();
      const form = event.currentTarget;
      const button = form.querySelector("button[type=submit]");
      button.disabled = true;
      try {
        await api("/auth/login", {
          method: "POST",
          body: {
            email: form.elements.email.value.trim(),
            password: form.elements.password.value
          }
        });
        window.location.href = "my-skills.html";
      } catch (error) {
        handleError(error);
      } finally {
        button.disabled = false;
      }
    });
  }

  async function initializeDevLogin() {
    const host = document.getElementById("demo-users");
    try {
      const users = await api("/dev/users");
      host.innerHTML = users.map(user => `<button type="button" class="btn btn-outline-primary w-100 text-start d-flex align-items-center gap-3" data-demo-email="${escapeHtml(user.email)}">
        <span class="ss-avatar flex-shrink-0" style="width:36px;height:36px;font-size:.8rem;">${escapeHtml(initials(user.displayName))}</span>
        <span><span class="fw-semibold d-block">${escapeHtml(user.displayName)}</span><span class="text-muted small">${escapeHtml(user.email)}</span><span class="text-muted small d-block">${escapeHtml(user.specialty)}</span></span>
      </button>`).join("");
      host.querySelectorAll("[data-demo-email]").forEach(button => button.addEventListener("click", async () => {
        button.disabled = true;
        try {
          await api("/dev/login", { method: "POST", body: { email: button.dataset.demoEmail } });
          window.location.href = "my-skills.html";
        } catch (error) {
          handleError(error);
          button.disabled = false;
        }
      }));
    } catch (error) {
      host.innerHTML = `<p class="text-center text-danger">${escapeHtml(error.message)}</p>`;
      handleError(error);
    }
  }

  function skillRow(skill) {
    const direction = escapeHtml(skill.direction);
    const level = escapeHtml(skill.level);
    return `<div class="d-flex align-items-center justify-content-between p-2 rounded-3 ss-skill-row">
      <div class="d-flex align-items-center gap-2 flex-wrap">
        <span class="badge text-bg-light border small">${escapeHtml(skill.category)}</span>
        <span class="fw-semibold">${escapeHtml(skill.skillName)}</span>
        <span class="badge ${skillChipClass(level)}" aria-label="Level: ${level}">${level}</span>
        ${skill.isVerified ? `<span class="text-success" title="Verified skill" aria-label="Verified"><i class="bi bi-patch-check-fill" aria-hidden="true"></i><span class="visually-hidden">Verified</span></span>` : ""}
      </div>
      <button type="button" class="btn btn-sm btn-outline-danger border-0 ms-2" data-remove-skill="${skill.skillId}" data-direction="${direction}" data-skill-name="${escapeHtml(skill.skillName)}" aria-label="Remove ${escapeHtml(skill.skillName)}"><i class="bi bi-trash" aria-hidden="true"></i></button>
    </div>`;
  }

  function addSkillModal(catalog) {
    const grouped = new Map();
    catalog.forEach(skill => {
      if (!grouped.has(skill.category)) grouped.set(skill.category, []);
      grouped.get(skill.category).push(skill);
    });
    const options = Array.from(grouped.entries()).sort(([a], [b]) => a.localeCompare(b))
      .map(([category, skills]) => `<optgroup label="${escapeHtml(category)}">${skills.map(skill => `<option value="${skill.skillId}">${escapeHtml(skill.name)}</option>`).join("")}</optgroup>`)
      .join("");
    return `<div class="modal fade" id="addSkillModal" tabindex="-1" aria-labelledby="addSkillModalLabel" aria-modal="true" role="dialog">
      <div class="modal-dialog modal-dialog-centered"><div class="modal-content" style="border-radius:16px;">
        <form id="add-skill-form">
          <div class="modal-header border-0 pb-0"><h2 class="modal-title h5 fw-bold" id="addSkillModalLabel"><i class="bi bi-plus-circle-fill text-primary me-2"></i>Add a Skill</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button></div>
          <div class="modal-body">
            <div class="mb-4"><label class="form-label fw-semibold">Direction</label><div class="btn-group w-100" role="group" aria-label="Skill direction">
              <input type="radio" class="btn-check" name="direction" id="dirOffer" value="Offer" checked><label class="btn btn-outline-primary" for="dirOffer"><i class="bi bi-lightbulb me-1"></i>I can Teach</label>
              <input type="radio" class="btn-check" name="direction" id="dirNeed" value="Need"><label class="btn btn-outline-success" for="dirNeed"><i class="bi bi-book me-1"></i>I want to Learn</label>
            </div></div>
            <div class="mb-3"><label for="skillSelect" class="form-label fw-semibold">Skill</label><select class="form-select" id="skillSelect" name="skillId" required><option value="">— Select a skill —</option>${options}</select></div>
            <div class="mb-3"><label class="form-label fw-semibold">Level</label><div class="btn-group w-100" role="group" aria-label="Skill level">
              <input type="radio" class="btn-check" name="level" id="lvlBeg" value="Beginner" checked><label class="btn btn-outline-secondary" for="lvlBeg">Beginner</label>
              <input type="radio" class="btn-check" name="level" id="lvlInt" value="Intermediate"><label class="btn btn-outline-primary" for="lvlInt">Intermediate</label>
              <input type="radio" class="btn-check" name="level" id="lvlAdv" value="Advanced"><label class="btn btn-outline-dark" for="lvlAdv">Advanced</label>
            </div></div>
          </div>
          <div class="modal-footer border-0 pt-0"><button type="button" class="btn btn-light" data-bs-dismiss="modal">Cancel</button><button type="submit" class="btn btn-primary px-4"><i class="bi bi-plus-circle me-1"></i>Add Skill</button></div>
        </form>
      </div></div>
    </div>`;
  }

  async function initializeMySkills() {
    const host = document.getElementById("my-skills-root");
    try {
      const [profile, catalog] = await Promise.all([api("/skills/mine"), api("/skills/catalog")]);
      renderMySkills(host, profile, catalog);
      host.querySelector("#add-skill-form").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        const skillId = form.elements.skillId.value;
        if (!skillId) {
          form.elements.skillId.focus();
          return;
        }
        const direction = form.elements.direction.value;
        try {
          await api(`/skills/mine/${encodeURIComponent(skillId)}/${direction}`, {
            method: "PUT",
            body: { level: form.elements.level.value }
          });
          bootstrap.Modal.getOrCreateInstance(document.getElementById("addSkillModal")).hide();
          toast("Skill added successfully.");
          await initializeMySkills();
        } catch (error) {
          handleError(error);
        }
      });
      host.querySelectorAll("[data-remove-skill]").forEach(button => button.addEventListener("click", async () => {
        const skillName = button.dataset.skillName;
        if (!window.confirm(`Remove ${skillName}?`)) return;
        try {
          await api(`/skills/mine/${button.dataset.removeSkill}/${button.dataset.direction}`, { method: "DELETE" });
          toast("Skill removed.");
          await initializeMySkills();
        } catch (error) {
          handleError(error);
        }
      }));
    } catch (error) {
      host.innerHTML = `<div class="alert alert-warning">${escapeHtml(error.message)} <a href="login.html">Sign in</a></div>`;
      if (error.status !== 401) handleError(error);
    }
  }

  function renderMySkills(host, profile, catalog) {
    const offers = profile.skills.filter(skill => skill.direction === "Offer");
    const needs = profile.skills.filter(skill => skill.direction === "Need");
    const column = (direction, skills, title, icon, badgeClass, borderColor, empty, prompt) =>
      `<div class="col-md-6"><div class="card shadow-sm h-100" style="border-radius:16px;border-top:4px solid ${borderColor};">
        <div class="card-header bg-transparent border-0 pt-3 pb-0 d-flex align-items-center gap-2">
          <span class="badge ${badgeClass} fs-6 px-3 py-2"><i class="bi ${icon} me-1"></i>${title}</span>
          <span class="badge rounded-pill text-bg-secondary ms-auto">${skills.length} skill${skills.length !== 1 ? "s" : ""}</span>
        </div><div class="card-body pt-2">${skills.length
          ? `<div class="d-flex flex-column gap-2">${skills.map(skillRow).join("")}</div>`
          : `<div class="text-center py-4 text-muted"><i class="bi ${icon.replace("-fill", "")} fs-2 d-block mb-2"></i>${empty}<br><small>${prompt}</small></div>`}
        </div></div></div>`;
    host.innerHTML = `<div class="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
      <div><h1 class="h3 fw-bold mb-1"><i class="bi bi-mortarboard-fill me-2 text-primary"></i>My Skills</h1><p class="text-muted mb-0">Manage what you can teach and what you want to learn.</p></div>
      <button class="btn btn-primary" data-bs-toggle="modal" data-bs-target="#addSkillModal"><i class="bi bi-plus-circle me-1"></i>Add Skill</button>
    </div>
    ${profile.isProfileComplete
      ? `<div class="alert alert-success d-flex align-items-center gap-2 mb-4" role="alert"><i class="bi bi-check-circle-fill fs-5"></i><span>Profile complete — <a href="matches.html" class="alert-link">View your matches</a>!</span></div>`
      : `<div class="alert alert-info d-flex align-items-center gap-3 mb-4" role="alert"><i class="bi bi-info-circle-fill fs-5 flex-shrink-0"></i><div class="flex-grow-1"><strong>Complete your profile</strong> — add at least one skill you can <em>teach</em> and one you want to <em>learn</em> to unlock personalized matches.<div class="progress mt-2" style="height:6px" role="progressbar" aria-valuenow="${profile.completionPercent}" aria-valuemin="0" aria-valuemax="100"><div class="progress-bar bg-primary" style="width:${profile.completionPercent}%"></div></div><small class="text-muted">${profile.completionPercent}% complete</small></div></div>`}
    <div class="row g-4">
      ${column("Offer", offers, "I can Teach", "bi-lightbulb-fill", "bg-primary", "var(--ss-primary)", "No teaching skills yet.", "Add what you can share with others.")}
      ${column("Need", needs, "I want to Learn", "bi-book-fill", "ss-mint-badge", "var(--ss-mint)", "No learning goals yet.", "Tell us what you want to learn.")}
    </div>${addSkillModal(catalog)}`;
  }

  function browseQuery(pageNumber = 1) {
    const form = document.getElementById("browse-filter-form");
    const params = new URLSearchParams();
    const fields = new FormData(form);
    for (const [key, value] of fields.entries()) {
      if (key === "verifiedOnly" || key === "mutualOnly") {
        params.set(key, "true");
      } else if (String(value).trim()) {
        params.set(key, value);
      }
    }
    params.set("page", String(pageNumber));
    return params.toString();
  }

  function userCard(user) {
    const trustStars = Math.round(Number(user.trustScore));
    const offers = user.offeredSkills || [];
    return `<div class="col-sm-6 col-lg-4"><div class="card ss-user-card h-100 shadow-sm ${user.isMutual ? "ss-mutual-card" : ""}" style="border-radius:16px;">
      <div class="card-body d-flex flex-column gap-2 p-4">
        <div class="d-flex align-items-start gap-3">
          <div class="ss-avatar flex-shrink-0" aria-hidden="true">${escapeHtml(initials(user.fullName))}</div>
          <div class="flex-grow-1 min-width-0"><div class="d-flex flex-wrap align-items-center gap-1 mb-1"><h2 class="h5 mb-0 fw-bold text-truncate me-1">${escapeHtml(user.fullName)}</h2>
            ${user.isMutual ? `<span class="badge ss-mutual-badge" title="Mutual Match — you can teach each other"><i class="bi bi-arrow-left-right me-1"></i>Mutual</span>` : ""}
            ${user.isNew ? `<span class="badge ss-new-badge" title="New user">New</span>` : ""}
          </div>${user.specialty ? `<p class="text-muted small mb-0 text-truncate">${escapeHtml(user.specialty)}</p>` : ""}</div>
          ${user.matchScore > 0 ? `<div class="ss-score-circle flex-shrink-0" title="Match score: ${user.matchScore}%" style="--score-pct:${user.matchScore}%"><span class="ss-score-text fw-bold">${user.matchScore}</span></div>` : ""}
        </div>
        <div class="d-flex align-items-center gap-1" aria-label="Trust score: ${escapeHtml(user.trustScore)} out of 5">
          ${user.isNew ? `<span class="badge ss-new-badge"><i class="bi bi-star me-1"></i>New</span>` : `${Array.from({ length: 5 }, (_, index) => `<i class="bi ${index < trustStars ? "bi-star-fill text-warning" : "bi-star text-muted"} small" aria-hidden="true"></i>`).join("")}<span class="text-muted small ms-1">(${Number(user.trustScore).toFixed(1)})</span>`}
        </div>
        <div class="d-flex flex-wrap gap-1">${offers.slice(0, 4).map(skill => `<span class="badge ${skillChipClass(skill.level)}" title="${escapeHtml(skill.skillName)} — ${escapeHtml(skill.level)}">${skill.isVerified ? `<i class="bi bi-patch-check-fill me-1" aria-label="Verified"></i>` : ""}${escapeHtml(skill.skillName)}</span>`).join("")}${offers.length > 4 ? `<span class="badge text-bg-secondary">+${offers.length - 4} more</span>` : ""}</div>
        <div class="flex-grow-1"></div>
        <button type="button" class="btn btn-primary w-100" data-request-mentor="${user.userId}" data-request-skill="${offers[0]?.skillId || 0}"><i class="bi bi-calendar-check me-1"></i>Request Session <span class="badge bg-warning text-dark ms-1">1 Credit</span></button>
      </div></div></div>`;
  }

  async function initializeBrowse(pageNumber = 1) {
    const host = document.getElementById("browse-root");
    try {
      const catalog = await api("/skills/catalog");
      host.innerHTML = browseMarkup(catalog);
      document.getElementById("browse-filter-form").addEventListener("submit", async event => {
        event.preventDefault();
        await loadBrowseResults(1);
      });
      const urlParams = new URLSearchParams(window.location.search);
      for (const key of ["query", "category", "skillId", "level"]) {
        const input = host.querySelector(`[name="${key}"]`);
        if (input && urlParams.has(key)) input.value = urlParams.get(key);
      }
      for (const key of ["verifiedOnly", "mutualOnly"]) {
        const input = host.querySelector(`[name="${key}"]`);
        if (input) input.checked = urlParams.get(key) === "true";
      }
      await loadBrowseResults(Number(urlParams.get("page")) || pageNumber);
    } catch (error) {
      host.innerHTML = `<div class="container-xl alert alert-warning my-4">${escapeHtml(error.message)} <a href="login.html">Sign in</a></div>`;
      if (error.status !== 401) handleError(error);
    }
  }

  function browseMarkup(catalog) {
    const categories = [...new Set(catalog.map(skill => skill.category))].sort();
    const grouped = new Map();
    catalog.forEach(skill => {
      if (!grouped.has(skill.category)) grouped.set(skill.category, []);
      grouped.get(skill.category).push(skill);
    });
    const skillOptions = [...grouped.entries()].map(([category, skills]) => `<optgroup label="${escapeHtml(category)}">${skills.map(skill => `<option value="${skill.skillId}">${escapeHtml(skill.name)}</option>`).join("")}</optgroup>`).join("");
    return `<section class="ss-browse-hero py-4 mb-4"><div class="container-xl"><h1 class="h3 fw-bold text-white mb-1"><i class="bi bi-search me-2"></i>Browse Skills</h1><p class="text-white-50 mb-0">Find people who can teach what you need.</p></div></section>
      <div class="container-xl">
        <form id="browse-filter-form" class="mb-4"><div class="card shadow-sm p-3" style="border-radius:16px;"><div class="row g-2 align-items-end">
          <div class="col-md-3"><label for="q" class="form-label small fw-semibold">Search</label><div class="input-group"><span class="input-group-text"><i class="bi bi-search"></i></span><input type="text" id="q" name="query" class="form-control" placeholder="Skill name…"></div></div>
          <div class="col-md-2"><label for="cat" class="form-label small fw-semibold">Category</label><select id="cat" name="category" class="form-select"><option value="">All categories</option>${categories.map(category => `<option value="${escapeHtml(category)}">${escapeHtml(category)}</option>`).join("")}</select></div>
          <div class="col-md-2"><label for="sk" class="form-label small fw-semibold">Skill</label><select id="sk" name="skillId" class="form-select"><option value="">All skills</option>${skillOptions}</select></div>
          <div class="col-md-2"><label for="lv" class="form-label small fw-semibold">Level</label><select id="lv" name="level" class="form-select"><option value="">Any level</option><option>Beginner</option><option>Intermediate</option><option>Advanced</option></select></div>
          <div class="col-md-1"><label class="form-label small fw-semibold d-block">&nbsp;</label><div class="form-check"><input class="form-check-input" type="checkbox" id="verified" name="verifiedOnly"><label class="form-check-label small" for="verified"><i class="bi bi-patch-check-fill text-success"></i> Verified</label></div></div>
          <div class="col-md-1"><label class="form-label small fw-semibold d-block">&nbsp;</label><div class="form-check"><input class="form-check-input" type="checkbox" id="mutual" name="mutualOnly"><label class="form-check-label small" for="mutual"><i class="bi bi-arrow-left-right text-primary"></i> Mutual</label></div></div>
          <div class="col-md-1"><label class="form-label small fw-semibold d-block">&nbsp;</label><button type="submit" class="btn btn-primary w-100" aria-label="Apply filters"><i class="bi bi-funnel"></i></button></div>
        </div></div></form>
        <div id="browse-results"><p class="text-center text-muted py-4">Loading people…</p></div>
      </div>`;
  }

  async function loadBrowseResults(pageNumber) {
    const host = document.getElementById("browse-results");
    try {
      const params = browseQuery(pageNumber);
      const response = await api(`/skills/browse?${params}`);
      const form = document.getElementById("browse-filter-form");
      const hasFilters = [...new FormData(form).values()].some(value => String(value).trim());
      const pagination = response.totalPages > 1
        ? `<nav aria-label="Browse pagination" class="mt-5"><ul class="pagination justify-content-center">
          <li class="page-item ${response.page <= 1 ? "disabled" : ""}"><button class="page-link" data-browse-page="${response.page - 1}" ${response.page <= 1 ? "disabled" : ""}>&lsaquo; Prev</button></li>
          ${Array.from({ length: response.totalPages }, (_, index) => index + 1).map(number => `<li class="page-item ${number === response.page ? "active" : ""}"><button class="page-link" data-browse-page="${number}">${number}</button></li>`).join("")}
          <li class="page-item ${response.page >= response.totalPages ? "disabled" : ""}"><button class="page-link" data-browse-page="${response.page + 1}" ${response.page >= response.totalPages ? "disabled" : ""}>Next &rsaquo;</button></li>
        </ul></nav>` : "";
      host.innerHTML = `<div class="d-flex align-items-center justify-content-between mb-3"><p class="text-muted mb-0 small">Showing <strong>${response.users.length}</strong> of <strong>${response.totalCount}</strong> people</p>${hasFilters ? `<button id="clear-filters" class="btn btn-sm btn-outline-secondary"><i class="bi bi-x-circle me-1"></i>Clear filters</button>` : ""}</div>
        ${response.users.length ? `<div class="row g-4">${response.users.map(userCard).join("")}</div>${pagination}` : `<div class="text-center py-5 my-4"><i class="bi bi-person-x fs-1 text-muted d-block mb-3"></i><h2 class="h4 text-muted">No users found</h2><p class="text-muted">Try adjusting your filters or clear all.</p></div>`}`;
      host.querySelectorAll("[data-browse-page]").forEach(button => button.addEventListener("click", () => loadBrowseResults(Number(button.dataset.browsePage))));
      host.querySelector("#clear-filters")?.addEventListener("click", async () => {
        document.getElementById("browse-filter-form").reset();
        await loadBrowseResults(1);
      });
      wireSessionButtons(host);
    } catch (error) {
      host.innerHTML = `<div class="alert alert-warning">${escapeHtml(error.message)}</div>`;
      handleError(error);
    }
  }

  function scoreBar(label, value, icon) {
    const percent = Math.round(Number(value) * 100);
    return `<div class="mb-2"><div class="d-flex justify-content-between mb-1"><span><i class="bi ${icon} me-1"></i>${label}</span><span class="fw-semibold">${percent}%</span></div>
      <div class="progress" style="height:5px" role="progressbar" aria-valuenow="${percent}" aria-valuemin="0" aria-valuemax="100" aria-label="${label} ${percent}%"><div class="progress-bar bg-primary" style="width:${percent}%"></div></div></div>`;
  }

  function matchCard(card) {
    const match = card.match;
    const breakdown = card.breakdown;
    const collapseId = `why-${match.mentorId}-${match.skillId}`;
    return `<div class="col-sm-6 col-lg-4"><div class="card ss-match-card h-100 shadow-sm ${match.isMutual ? "ss-mutual-card" : ""}" style="border-radius:16px;">
      <div class="card-body d-flex flex-column gap-3 p-4">
        <div class="d-flex align-items-start gap-3"><div class="ss-avatar flex-shrink-0" aria-hidden="true">${escapeHtml(initials(match.mentorName))}</div>
          <div class="flex-grow-1 min-width-0"><h2 class="h5 mb-0 fw-bold">${escapeHtml(match.mentorName)}</h2>${match.specialty ? `<p class="text-muted small mb-1">${escapeHtml(match.specialty)}</p>` : ""}
            <div class="d-flex flex-wrap gap-1 mt-1">${match.isVerified ? `<span class="badge text-bg-success"><i class="bi bi-patch-check-fill me-1"></i>Verified</span>` : ""}${match.isNew ? `<span class="badge ss-new-badge"><i class="bi bi-star me-1"></i>New</span>` : ""}${match.isMutual ? `<span class="badge ss-mutual-badge"><i class="bi bi-arrow-left-right me-1"></i>Mutual</span>` : ""}</div>
          </div><div class="ss-score-ring flex-shrink-0" style="--score-pct:${match.score}%" title="Match score ${match.score}%" aria-label="Match score ${match.score} out of 100"><span class="ss-score-ring-text fw-bold">${match.score}</span></div>
        </div>
        <div class="ss-skill-info-box rounded-3 p-2"><small class="text-muted d-block"><i class="bi bi-lightbulb-fill text-warning me-1"></i><strong>Offers:</strong> ${escapeHtml(match.skillName)} <span class="badge ${skillChipClass(match.mentorLevel)} ms-1">${escapeHtml(match.mentorLevel)}</span></small>
          ${match.trustScore > 0 && !match.isNew ? `<small class="text-muted d-block mt-1"><i class="bi bi-star-fill text-warning me-1"></i>Trust score: <strong>${Number(match.trustScore).toFixed(1)}</strong>/5</small>` : ""}
        </div>
        <div><button class="btn btn-sm btn-outline-secondary w-100 d-flex justify-content-between align-items-center" type="button" data-bs-toggle="collapse" data-bs-target="#${collapseId}" aria-expanded="false" aria-controls="${collapseId}"><span><i class="bi bi-info-circle me-1"></i>Why this score?</span><i class="bi bi-chevron-down"></i></button>
          <div class="collapse mt-2" id="${collapseId}"><div class="p-2 rounded-3 bg-light border small">
            ${scoreBar("Skill Fit", breakdown.skillFit, "bi-bullseye")}
            ${scoreBar("Level Fit", breakdown.levelFit, "bi-bar-chart-line")}
            ${scoreBar("Trust", breakdown.trustFactor, "bi-shield-check")}
            ${scoreBar("Availability", breakdown.availability, "bi-calendar3")}
            <div class="border-top mt-2 pt-2 d-flex justify-content-between fw-bold"><span><i class="bi bi-stars me-1 text-warning"></i>Total Score</span><span class="text-primary">${breakdown.total} / 100</span></div>
          </div></div>
        </div>
        <div class="flex-grow-1"></div>
        <button type="button" class="btn btn-primary w-100" data-request-mentor="${match.mentorId}" data-request-skill="${match.skillId}"><i class="bi bi-calendar-check me-1"></i>Request Session <span class="badge bg-warning text-dark ms-1">1 Credit</span></button>
      </div></div></div>`;
  }

  async function initializeMatches() {
    const host = document.getElementById("matches-root");
    try {
      const response = await api("/matches");
      host.innerHTML = `<section class="ss-matches-hero py-5 mb-4"><div class="container-xl text-center"><h1 class="display-6 fw-bold text-white mb-2"><i class="bi bi-stars me-2 text-warning"></i>Your Best Matches</h1><p class="text-white-50 lead mb-0">People who can teach you exactly what you need.</p></div></section>
        <div class="container-xl pb-5">
          ${!response.isProfileComplete && !response.matches.length ? `<div class="alert alert-warning d-flex align-items-center gap-3 mb-4" role="alert"><i class="bi bi-exclamation-triangle-fill fs-4"></i><div><strong>Your profile is incomplete.</strong><br>Add at least one skill you can <em>teach</em> and one you want to <em>learn</em> to unlock personalized matches.<br><a href="my-skills.html" class="btn btn-warning btn-sm mt-2"><i class="bi bi-mortarboard me-1"></i>Complete My Profile</a></div></div>` : ""}
          ${!response.matches.length ? `<div class="text-center py-5 my-4"><i class="bi bi-person-search fs-1 text-muted d-block mb-3"></i><h2 class="h4 text-muted">No matches yet</h2><p class="text-muted">Add the skills you want to learn to get personalized recommendations.</p><a href="my-skills.html" class="btn btn-primary"><i class="bi bi-mortarboard me-1"></i>Add Skills I Want to Learn</a></div>` : `<div class="row g-4">${response.matches.map(matchCard).join("")}</div>`}
        </div>`;
      wireSessionButtons(host);
    } catch (error) {
      host.innerHTML = `<div class="container-xl alert alert-warning">${escapeHtml(error.message)} <a href="login.html">Sign in</a></div>`;
      if (error.status !== 401) handleError(error);
    }
  }

  function wireSessionButtons(host) {
    host.querySelectorAll("[data-request-mentor]").forEach(button => button.addEventListener("click", async () => {
      try {
        await api("/sessions/requests", {
          method: "POST",
          body: {
            mentorId: Number(button.dataset.requestMentor),
            skillId: Number(button.dataset.requestSkill)
          }
        });
        toast("Session request submitted.");
      } catch (error) {
        handleError(error);
      }
    }));
  }

  async function initializeSessionRequest() {
    const params = new URLSearchParams(window.location.search);
    const mentorId = Number(params.get("mentorId") || 0);
    const skillId = Number(params.get("skillId") || 0);
    document.getElementById("session-details").textContent = `Mentor ID: ${mentorId} | Skill ID: ${skillId}`;
    document.getElementById("request-session").addEventListener("click", async event => {
      try {
        await api("/sessions/requests", {
          method: "POST",
          body: { mentorId, skillId }
        });
      } catch (error) {
        handleError(error);
      }
    });
  }

  loadNavigation();
  const initializers = {
    login: initializeLogin,
    "dev-login": initializeDevLogin,
    "my-skills": initializeMySkills,
    browse: initializeBrowse,
    matches: initializeMatches,
    "session-request": initializeSessionRequest
  };
  initializers[page]?.();
})();
