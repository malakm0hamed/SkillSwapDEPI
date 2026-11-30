(() => {
  'use strict';
  const host = document.getElementById('learning-room-root');
  const shared = window.SkillSwap;
  if (!host) return;
  if (!shared?.api || !shared?.escapeHtml) { host.textContent = 'Shared API helper unavailable.'; return; }
  const { api, escapeHtml: esc } = shared;
  const id = new URLSearchParams(location.search).get('id');
  const back = '<a href="learning-plans.html" class="btn btn-outline-primary mb-3"><i class="bi bi-arrow-left me-1"></i>Back to Learning Plans</a>';
  const statusClass = {Draft:'text-bg-warning', Approved:'text-bg-primary', Completed:'text-bg-success', Cancelled:'text-bg-secondary'};
  if (!id || !/^[1-9]\d*$/.test(id)) { host.innerHTML = back + '<div class="alert alert-warning">Invalid learning plan ID.</div>'; return; }
  async function load(message = '') {
    try {
      const p = await api(`/learning-plans/${encodeURIComponent(id)}`);
      host.innerHTML = back + `<article class="card shadow-sm mb-4" style="border-radius:var(--ss-card-radius)"><div class="card-body p-4">
      <div class="d-flex flex-wrap align-items-center gap-3 mb-4"><span class="ss-avatar"><i class="bi bi-book"></i></span><h2 class="h4 fw-bold mb-0">${esc(p.skillName)}</h2><span class="badge ${statusClass[p.status] || 'text-bg-secondary'}">${esc(p.status)}</span><span class="ms-auto text-muted">Your role: ${p.isMentor ? 'Mentor' : 'Learner'}</span></div>
      <div class="row g-3 mb-4"><div class="col-md-6"><div class="ss-skill-info-box rounded-3 p-3"><small class="text-muted">Mentor</small><div class="fw-bold text-break">${esc(p.mentorName)}</div></div></div><div class="col-md-6"><div class="ss-skill-info-box rounded-3 p-3"><small class="text-muted">Learner</small><div class="fw-bold text-break">${esc(p.learnerName)}</div></div></div></div>
      <h3 class="h5">Learning Goal</h3><p class="text-break" style="white-space:pre-wrap">${esc(p.goal)}</p>
      ${message ? `<div class="alert alert-success" role="status">${esc(message)}</div>` : ''}
      ${p.canEdit ? `<form id="room-edit"><label class="form-label" for="room-goal">Update goal</label><textarea class="form-control" id="room-goal" rows="4" maxlength="500" required>${esc(p.goal)}</textarea><div id="room-error" class="text-danger mt-2" role="alert"></div><button class="btn btn-primary mt-3" type="submit">Save Goal</button></form>` : '<p class="text-muted small mb-0">This plan cannot be edited by your account in its current status.</p>'}
      </div></article>
      <div class="row g-3"><div class="col-md-6"><section class="card h-100 shadow-sm"><div class="card-body p-4"><h3 class="h5"><i class="bi bi-cloud-upload me-2"></i>Deliverables</h3><p class="text-muted">Submission and storage require session integration.</p><a href="deliverable.html?id=${encodeURIComponent(id)}"
   class="btn btn-outline-primary">
    <i class="bi bi-cloud-upload me-1"></i>
    Validate Deliverable
</a></div></section></div><div class="col-md-6"><section class="card h-100 shadow-sm"><div class="card-body p-4"><h3 class="h5"><i class="bi bi-star me-2"></i>Session Reviews</h3><p class="text-muted">Review submission requires session integration.</p><a href="review.html?id=${encodeURIComponent(id)}"
   class="btn btn-outline-primary">
    <i class="bi bi-star me-1"></i>
    Validate Review
</a></div></section></div></div>`;
      host.querySelector('#room-edit')?.addEventListener('submit', async event => {
        event.preventDefault();
        const button = event.currentTarget.querySelector('button');
        const error = host.querySelector('#room-error');
        const goal = host.querySelector('#room-goal').value.trim();
        if (!goal) { error.textContent = 'Enter a learning goal.'; return; }
        button.disabled = true; error.textContent = '';
        try { await api(`/learning-plans/${encodeURIComponent(id)}/goal`, {method:'PUT',body:{goal}}); await load('Goal updated successfully.'); }
        catch(e) { error.textContent = e.message; button.disabled = false; }
      });
    } catch(e) { host.innerHTML = back + `<div class="alert alert-warning">${esc(e.message)}${e.status===401?' <a href="login.html">Sign in</a>':''}</div>`; }
  }
  load();
})();
