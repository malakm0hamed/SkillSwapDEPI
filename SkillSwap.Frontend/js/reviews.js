(() => {
  'use strict';
  const host = document.getElementById('reviews-root');
  if (!host) return;
  const shared = window.SkillSwap;
  if (!shared?.api || !shared?.escapeHtml) { host.textContent = 'Shared API helper unavailable.'; return; }
  const { api, escapeHtml: esc } = shared;
  const id = new URLSearchParams(location.search).get('id');
  const back = id && /^[1-9]\d*$/.test(id) ? `learning-room.html?id=${encodeURIComponent(id)}` : 'learning-plans.html';
  const fields = [['usefulness','Usefulness'],['communication','Communication'],['preparation','Preparation'],['contentCoverage','Content Coverage']];
  async function start() {
    try {
      if (!await api('/auth/me')) throw Object.assign(new Error('Please sign in.'), {status:401});
      if (id !== null) {
        if (!/^[1-9]\d*$/.test(id)) throw new Error('Invalid plan ID.');
        await api(`/learning-plans/${encodeURIComponent(id)}`);
      }
      host.innerHTML = `<a href="${back}" class="btn btn-outline-primary mb-3"><i class="bi bi-arrow-left me-1"></i>Back</a>
      <div class="card shadow-sm mx-auto" style="max-width:760px;border-radius:var(--ss-card-radius)"><div class="card-body p-4">
      <h2 class="h4 fw-bold">Session Review</h2><div class="alert alert-info">Validation only. Reviews and trust scores are not saved or updated until session integration is complete.</div>
      <form id="review-form">${fields.map(([key,label])=>`<fieldset class="mb-3"><legend class="form-label fw-semibold fs-6">${label}</legend><div class="btn-group w-100" role="group" aria-label="${label}">${[1,2,3,4,5].map(n=>`<input type="radio" class="btn-check" name="${key}" id="${key}-${n}" value="${n}" required><label class="btn btn-outline-primary" for="${key}-${n}">${n} <i class="bi bi-star" aria-hidden="true"></i></label>`).join('')}</div></fieldset>`).join('')}
      <div class="ss-skill-info-box p-3 rounded-3 mb-3"><span class="fw-semibold">Average rating: </span><output id="review-average" aria-live="polite">Select all four ratings</output></div>
      <div class="mb-3"><label for="review-comment" class="form-label fw-semibold">Comment</label><textarea id="review-comment" name="comment" class="form-control" rows="4" maxlength="1000" required></textarea><div class="form-text">Required. Maximum 1000 characters.</div></div>
      <div id="review-result" role="status" aria-live="polite"></div><button type="submit" class="btn btn-primary"><i class="bi bi-check-circle me-1"></i>Validate Review</button></form></div></div>`;
      const form = host.querySelector('form'), result = host.querySelector('#review-result'), average = host.querySelector('#review-average');
      const values = () => Object.fromEntries(fields.map(([key])=>[key,Number(form.elements[key].value)]));
      const validScores = scores => Object.values(scores).every(n=>Number.isInteger(n)&&n>=1&&n<=5);
      const show = (message,kind) => { result.className=`alert alert-${kind}`; result.textContent=message; };
      form.addEventListener('input',()=>{
        const scores=values(); average.textContent=validScores(scores)?`${(Object.values(scores).reduce((a,b)=>a+b,0)/4).toFixed(2)} / 5`:'Select all four ratings';
        result.textContent=''; result.className='';
      });
      form.addEventListener('submit',async e=>{
        e.preventDefault(); const scores=values(), comment=form.elements.comment.value.trim();
        if (!validScores(scores)) return show('Select a rating from 1 to 5 for every criterion.','danger');
        if (!comment || comment.length>1000) return show('Enter a comment of 1 to 1000 characters.','danger');
        const button=form.querySelector('button[type=submit]'); button.disabled=true;
        try {
          const r=await api('/reviews/validate',{method:'POST',body:{...scores,comment}});
          if (r?.isValid && r.saved===false && Number.isFinite(Number(r.rating))) show(`Validation passed. Rating: ${Number(r.rating).toFixed(2)} / 5. Review not saved.`, 'success');
          else show('Unexpected validation response.','warning');
        } catch(err) { show(err.message || 'Validation failed.','danger'); }
        finally { button.disabled=false; }
      });
    } catch(err) { host.innerHTML=`<a href="${back}" class="btn btn-outline-primary mb-3">Back</a><div class="alert alert-warning">${esc(err.message)}${err.status===401?' <a href="login.html">Sign in</a>':''}</div>`; }
  }
  start();
})();
