(() => {
  'use strict';
  const host = document.getElementById('deliverables-root');
  if (!host) return;
  const shared = window.SkillSwap;
  if (!shared?.api || !shared?.escapeHtml) { host.textContent = 'Shared API helper unavailable.'; return; }
  const { api, escapeHtml: esc } = shared;
  const id = new URLSearchParams(location.search).get('id');
  const back = id && /^[1-9]\d*$/.test(id) ? `learning-room.html?id=${encodeURIComponent(id)}` : 'learning-plans.html';
  const limit = 10 * 1024 * 1024;
  const allowed = /\.(pdf|docx|png|jpe?g|txt|zip)$/i;
  async function start() {
    try {
      if (!await api('/auth/me')) throw Object.assign(new Error('Please sign in.'), {status:401});
      if (id) { if (!/^[1-9]\d*$/.test(id)) throw new Error('Invalid plan ID.'); await api(`/learning-plans/${encodeURIComponent(id)}`); }
      host.innerHTML = `<a class="btn btn-outline-primary mb-3" href="${back}"><i class="bi bi-arrow-left me-1"></i>Back</a>
      <div class="card shadow-sm mx-auto" style="max-width:760px;border-radius:var(--ss-card-radius)"><div class="card-body p-4">
      <h2 class="h4 fw-bold">Assignment Deliverable</h2><div class="alert alert-info">Validation only. Nothing is saved until session integration is complete.</div>
      <form id="deliverable-form"><div class="mb-3"><label for="delivery-url" class="form-label fw-semibold">Project link (optional)</label><input id="delivery-url" name="Url" type="url" maxlength="500" class="form-control" placeholder="https://github.com/..."></div>
      <div class="mb-3"><label for="delivery-file" class="form-label fw-semibold">Assignment file (optional)</label><input id="delivery-file" name="File" type="file" accept=".pdf,.docx,.png,.jpg,.jpeg,.txt,.zip" class="form-control"><div class="form-text">PDF, DOCX, PNG, JPG, JPEG, TXT, ZIP. Maximum 10 MB.</div><div id="file-info" class="small text-muted mt-1" aria-live="polite"></div></div>
      <div class="mb-3"><label for="delivery-note" class="form-label fw-semibold">Notes (optional)</label><textarea id="delivery-note" name="Note" maxlength="500" rows="4" class="form-control"></textarea></div>
      <div id="delivery-result" role="status" aria-live="polite"></div><button class="btn btn-primary" type="submit"><i class="bi bi-check-circle me-1"></i>Validate Deliverable</button></form></div></div>`;
      const form = host.querySelector('form');
      const fileInput = host.querySelector('#delivery-file');
      const result = host.querySelector('#delivery-result');
      const show = (message, kind) => { result.className = `alert alert-${kind}`; result.textContent = message; };
      fileInput.addEventListener('change', () => { const f = fileInput.files[0]; host.querySelector('#file-info').textContent = f ? `${f.name} — ${(f.size / 1024 / 1024).toFixed(2)} MB` : ''; });
      form.addEventListener('submit', async e => {
        e.preventDefault();
        const url = form.elements.Url.value.trim(), note = form.elements.Note.value.trim(), file = fileInput.files[0];
        if (!url && !file) return show('Submit a file or a valid link.', 'danger');
        if (url) { try { const u = new URL(url); if (!['http:','https:'].includes(u.protocol) || u.username || u.password) throw new Error(); } catch { return show('Enter a valid HTTP or HTTPS link without credentials.', 'danger'); } }
        if (file && (!file.size || file.size > limit || !allowed.test(file.name))) return show('Choose a non-empty supported file no larger than 10 MB.', 'danger');
        if (url.length > 500 || note.length > 500) return show('Link and notes must not exceed 500 characters each.', 'danger');
        const data = new FormData(); if (url) data.append('Url',url); if (note) data.append('Note',note); if (file) data.append('File',file);
        const button = form.querySelector('button'); button.disabled = true; result.className = ''; result.textContent = '';
        try { const r = await api('/deliverables/validate', {method:'POST',body:data}); show(r?.isValid ? 'Validation passed. Deliverable was not saved; session integration is pending.' : 'Unexpected validation response.', r?.isValid ? 'success' : 'warning'); }
        catch (err) { show(err.message || 'Validation failed.', 'danger'); }
        finally { button.disabled = false; }
      });
    } catch (err) { host.innerHTML = `<a href="${back}" class="btn btn-outline-primary mb-3">Back</a><div class="alert alert-warning">${esc(err.message)}${err.status === 401 ? ' <a href="login.html">Sign in</a>' : ''}</div>`; }
  }
  start();
})();
