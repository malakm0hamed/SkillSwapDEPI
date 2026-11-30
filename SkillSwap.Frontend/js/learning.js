(() => {
  'use strict';
  const host = document.getElementById('learning-plans-root');
  if (!host) return;
  const shared = window.SkillSwap;
  if (!shared?.api || !shared?.escapeHtml) {
    host.textContent = 'Shared API helper is unavailable. Check js/app.js.';
    return;
  }
  const { api, escapeHtml: esc } = shared;
  const statusClass = { Draft: 'text-bg-warning', Approved: 'text-bg-primary', Completed: 'text-bg-success', Cancelled: 'text-bg-secondary' };
  const summary = (value, label) => `<div class="col-4"><div class="card shadow-sm text-center p-3" style="border-radius:var(--ss-card-radius)"><div class="h3 fw-bold mb-1" style="color:var(--ss-primary)">${value}</div><small class="text-muted">${label}</small></div></div>`;
  function card(p) {
    const id = encodeURIComponent(String(p.planId));
    return `<div class="col-md-6 col-xl-4"><article class="card ss-match-card h-100" style="border-radius:var(--ss-card-radius)"><div class="card-body p-4 d-flex flex-column gap-3">
      <div class="d-flex align-items-center gap-2"><span class="ss-avatar"><i class="bi bi-book" aria-hidden="true"></i></span><h2 class="h5 fw-bold mb-0 flex-grow-1 text-break">${esc(p.skillName)}</h2><span class="badge ${statusClass[p.status] || 'text-bg-secondary'}">${esc(p.status)}</span></div>
      <div class="small"><strong>Your role:</strong> ${p.isMentor ? 'Mentor' : 'Learner'}<br><strong>Mentor:</strong> ${esc(p.mentorName)}<br><strong>Learner:</strong> ${esc(p.learnerName)}</div>
      <div class="ss-skill-info-box rounded-3 p-3 text-break"><div class="small text-muted fw-semibold mb-1">Learning goal</div>${esc(p.goal)}</div>
      <div class="mt-auto"><button class="btn btn-primary w-100" type="button" data-view="${id}">View Plan</button>${p.canEdit ? `<button class="btn btn-outline-primary w-100 mt-2" type="button" data-edit="${id}">Edit Goal</button>` : ''}</div>
    </div></article></div>`;
  }
  async function load() {
    try {
      const plans = await api('/learning-plans');
      if (!Array.isArray(plans)) throw new Error('Unexpected learning plans response.');
      host.innerHTML = `<div class="row g-2 mb-4">${summary(plans.length,'Total Plans')}${summary(plans.filter(p=>p.isMentor && p.status==='Draft').length,'Mentor Drafts')}${summary(plans.filter(p=>p.status==='Completed').length,'Completed')}</div><div class="row g-4">${plans.map(card).join('')}</div>${plans.length ? '' : '<div class="alert alert-info">You have no learning plans yet.</div>'}`;
      host.querySelectorAll('[data-view]').forEach(b => b.addEventListener('click', () => { window.location.href = `learning-room.html?id=${b.dataset.view}`; }));
      host.querySelectorAll('[data-edit]').forEach(b => b.addEventListener('click', () => showPlan(b.dataset.edit, true)));
    } catch (e) {
      host.innerHTML = `<div class="alert alert-warning">${esc(e.message)}${e.status===401 ? ' <a href="login.html">Sign in</a>' : ''}</div>`;
    }
  }
  async function showPlan(id, edit) {
    try {
      const p = await api(`/learning-plans/${id}`);
      const modal = document.createElement('div');
      modal.className='modal fade'; modal.tabIndex=-1; modal.setAttribute('aria-label','Learning plan details');
      modal.innerHTML=`<div class="modal-dialog modal-dialog-centered"><div class="modal-content"><div class="modal-header"><h2 class="modal-title h5">${esc(p.skillName)} - ${esc(p.status)}</h2><button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button></div><div class="modal-body"><p>Mentor: ${esc(p.mentorName)}<br>Learner: ${esc(p.learnerName)}</p>${edit && p.canEdit ? `<form id="edit-goal-form"><label for="edit-goal" class="form-label">Learning goal</label><textarea id="edit-goal" class="form-control" required maxlength="500" rows="4">${esc(p.goal)}</textarea><div class="text-danger mt-2" role="alert" id="edit-error"></div><button type="submit" class="btn btn-primary mt-3">Save Goal</button></form>` : `<p class="text-break">${esc(p.goal)}</p>`}</div></div></div>`;
      document.body.append(modal);
      const instance = bootstrap.Modal.getOrCreateInstance(modal);
      modal.addEventListener('hidden.bs.modal',()=>{instance.dispose();modal.remove();},{once:true});
      modal.querySelector('form')?.addEventListener('submit',async e=>{
        e.preventDefault(); const button=e.currentTarget.querySelector('button'); button.disabled=true;
        try {
          await api(`/learning-plans/${id}/goal`,{method:'PUT',body:{goal:modal.querySelector('textarea').value.trim()}});
          instance.hide(); await load();
        } catch(error) {modal.querySelector('#edit-error').textContent=error.message;button.disabled=false;}
      });
      instance.show();
    } catch(e) { if(shared.toast) shared.toast(e.message,'danger'); else alert(e.message); }
  }
  load();
})();
