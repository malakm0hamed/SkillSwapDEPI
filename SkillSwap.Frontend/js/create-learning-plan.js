(() => {
  'use strict';
  const host = document.getElementById('create-plan-root');
  if (!host) return;
  const shared = window.SkillSwap;
  if (!shared?.api || !shared?.escapeHtml) { host.textContent = 'Shared API helper unavailable.'; return; }
  const {api, escapeHtml: esc} = shared;
  async function init() {
    try {
      const user = await api('/auth/me');
      if (!user) { host.innerHTML = '<div class="alert alert-warning">Please <a href="login.html">sign in</a>.</div>'; return; }
      host.innerHTML = `<a href="learning-plans.html" class="btn btn-outline-primary mb-3"><i class="bi bi-arrow-left me-1"></i>Back to Learning Plans</a>
      <div class="alert alert-info">Preview only: no learning plan or session will be saved. Session IDs are not verified yet.</div>
      <div class="card shadow-sm p-4" style="border-radius:var(--ss-card-radius)"><form id="plan-preview-form">
      <label for="session-id" class="form-label fw-semibold">Session ID (example)</label><input id="session-id" type="number" min="1" max="2147483647" step="1" required class="form-control mb-3">
      <label for="plan-goal" class="form-label fw-semibold">Learning Goal</label><textarea id="plan-goal" required maxlength="500" rows="3" class="form-control mb-4"></textarea>
      <h2 class="h5 fw-bold">Planned sessions</h2><div id="session-rows"></div>
      <button type="button" id="add-session" class="btn btn-outline-primary mb-3"><i class="bi bi-plus-circle me-1"></i>Add Session</button>
      <div><button type="submit" class="btn btn-primary">Preview Learning Plan</button></div></form></div>
      <div id="plan-preview" class="mt-4" aria-live="polite"></div>`;
      const form = host.querySelector('form'), rows = host.querySelector('#session-rows'), preview = host.querySelector('#plan-preview'), add = host.querySelector('#add-session');
      let serial = 0;
      function refresh() {
        const all = [...rows.children];
        all.forEach((row,i) => { row.querySelector('.sequence').textContent = `Session ${i+1}`; row.querySelector('.remove').disabled = all.length === 1; });
        add.disabled = all.length >= 255;
        preview.replaceChildren();
      }
      function append() {
        if (rows.children.length >= 255) return;
        const n = ++serial, row = document.createElement('div');
        row.className = 'ss-skill-info-box rounded-3 p-3 mb-3';
        row.innerHTML = `<div class="d-flex justify-content-between align-items-center mb-2"><strong class="sequence"></strong><button type="button" class="btn btn-sm btn-outline-danger remove">Remove</button></div><label for="title-${n}" class="form-label">Session Title</label><input id="title-${n}" class="form-control mb-2 title-field" maxlength="150" required><label for="outcome-${n}" class="form-label">Expected Outcome</label><textarea id="outcome-${n}" class="form-control outcome-field" maxlength="500" required rows="2"></textarea>`;
        row.querySelector('.remove').addEventListener('click',()=>{if(rows.children.length>1){row.remove();refresh();}});
        rows.append(row); refresh();
      }
      add.addEventListener('click',append); append();
      form.addEventListener('input', e=>{e.target.setCustomValidity('');preview.replaceChildren();});
      form.addEventListener('submit', e=>{
        e.preventDefault();
        for(const field of form.querySelectorAll('textarea, .title-field')) {field.setCustomValidity(field.value.trim()?'':'Please enter non-empty text.');}
        if(!form.reportValidity()) return;
        const plan={sessionId:Number(host.querySelector('#session-id').value),goal:host.querySelector('#plan-goal').value.trim(),sessions:[...rows.children].map((row,i)=>({sequenceNo:i+1,title:row.querySelector('.title-field').value.trim(),expectedOutcome:row.querySelector('.outcome-field').value.trim()}))};
        preview.innerHTML=`<section class="card shadow-sm p-4" style="border-radius:var(--ss-card-radius)"><h2 class="h5 fw-bold">Learning Plan Preview <span class="badge text-bg-secondary">Not saved</span></h2><p>Session ID: ${plan.sessionId}</p><h3 class="h6">Goal</h3><p class="text-break">${esc(plan.goal)}</p><ol class="mb-0">${plan.sessions.map(s=>`<li class="mb-3 text-break"><strong>${esc(s.title)}</strong><p class="mb-0">${esc(s.expectedOutcome)}</p></li>`).join('')}</ol></section>`;
        preview.scrollIntoView({behavior:'smooth',block:'nearest'});
      });
    } catch(e) { host.innerHTML=`<div class="alert alert-warning">${esc(e.message)} <a href="login.html">Sign in</a></div>`; }
  }
  init();
})();
