const $ = (sel, root = document) => root.querySelector(sel);
const $$ = (sel, root = document) => [...root.querySelectorAll(sel)];
const csrf = () => $('meta[name="csrf-token"]')?.content ?? '';

document.documentElement.classList.add('js');

const live = $('#live-region');
const announce = (text) => { if (live) { live.textContent = ''; setTimeout(() => (live.textContent = text), 50); } };

function formatTimes(root = document) {
  const now = Date.now();
  for (const el of $$('time[data-time]', root)) {
    const d = new Date(el.getAttribute('datetime'));
    if (Number.isNaN(d.getTime())) continue;
    const mode = el.dataset.time;
    const secs = (now - d.getTime()) / 1000;
    const clock = d.toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' });
    const sameYear = d.getFullYear() === new Date().getFullYear();
    const dayLabel = d.toLocaleDateString(undefined, { day: 'numeric', month: 'short', ...(sameYear ? {} : { year: 'numeric' }) });
    if (mode === 'rel' && secs < 172800 && secs > -90) {
      if (secs < 60) el.textContent = 'just now';
      else if (secs < 3600) el.textContent = `${Math.floor(secs / 60)} min ago`;
      else if (secs < 86400) el.textContent = `${Math.floor(secs / 3600)} h ago`;
      else el.textContent = `yesterday, ${clock}`;
    } else if (mode === 'clock') {
      el.textContent = clock;
    } else {
      el.textContent = `${dayLabel}, ${clock}`;
    }
    el.title = d.toLocaleString();
  }
}
formatTimes();
setInterval(() => formatTimes(), 30000);

const body = document.body;
$$('[data-nav-toggle]').forEach((b) =>
  b.addEventListener('click', () => {
    const open = body.classList.toggle('nav-open');
    b.setAttribute('aria-expanded', String(open));
  }));
$$('[data-nav-close]').forEach((b) => b.addEventListener('click', () => body.classList.remove('nav-open')));
document.addEventListener('keydown', (e) => {
  if (e.key !== 'Escape') return;
  body.classList.remove('nav-open');
  $$('details.menu[open]').forEach((d) => { d.open = false; d.querySelector('summary')?.focus(); });
});
document.addEventListener('click', (e) => {
  $$('details.menu[open]').forEach((d) => { if (!d.contains(e.target)) d.open = false; });
});

const dialog = $('#confirm-dialog');
document.addEventListener('click', (e) => {
  const trigger = e.target.closest('[data-confirm]');
  if (!trigger) return;
  e.preventDefault();
  const message = trigger.dataset.confirm;
  if (!dialog?.showModal) { if (window.confirm(message)) trigger.form?.requestSubmit(trigger); return; }
  $('#confirm-title', dialog).textContent = trigger.dataset.confirmTitle ?? 'Are you sure?';
  $('#confirm-text', dialog).textContent = message;
  const ok = $('#confirm-ok', dialog);
  ok.textContent = trigger.dataset.confirmOk ?? 'Confirm';
  ok.className = 'btn ' + (trigger.dataset.confirmTone === 'danger' ? 'btn--danger-solid' : 'btn--primary');
  dialog.returnValue = '';
  dialog.onclose = () => { if (dialog.returnValue === 'ok') trigger.form?.requestSubmit(trigger); };
  dialog.showModal();
});

document.addEventListener('submit', (e) => {
  const form = e.target;
  if (e.defaultPrevented || form.dataset.keepEnabled !== undefined) return;
  setTimeout(() => $$('button[type="submit"], button:not([type])', form).forEach((b) => { b.disabled = true; b.setAttribute('aria-busy', 'true'); }), 0);
});
window.addEventListener('pageshow', (e) => { if (e.persisted) $$('button[aria-busy]').forEach((b) => { b.disabled = false; b.removeAttribute('aria-busy'); }); });

function poll(fn, everyMs) {
  let busy = false;
  const tick = async () => {
    if (document.hidden || busy) return;
    busy = true;
    try { await fn(); } catch {  } finally { busy = false; }
  };
  setInterval(tick, everyMs);
  document.addEventListener('visibilitychange', () => { if (!document.hidden) tick(); });
}

const bell = $('[data-notifications]');
if (bell) {
  const badge = $('[data-notif-count]', bell);
  const list = $('[data-notif-list]', bell);
  const empty = $('[data-notif-empty]', bell);
  let lastUnread = Number(badge?.textContent || 0);

  const render = (items) => {
    list.replaceChildren();
    empty.hidden = items.length > 0;
    for (const n of items) {
      const li = document.createElement('li');
      const form = document.createElement('form');
      form.method = 'post';
      form.action = `/Notifications/Open/${n.id}`;
      const token = Object.assign(document.createElement('input'), { type: 'hidden', name: '__RequestVerificationToken', value: csrf() });
      const btn = document.createElement('button');
      btn.type = 'submit';
      btn.className = 'notif-item' + (n.isRead ? '' : ' is-unread');
      const text = document.createElement('span');
      text.textContent = n.message;
      const when = document.createElement('small');
      const time = document.createElement('time');
      time.setAttribute('datetime', n.createdAtUtc.endsWith('Z') ? n.createdAtUtc : n.createdAtUtc + 'Z');
      time.dataset.time = 'rel';
      when.append(time);
      btn.append(text, when);
      form.append(token, btn);
      li.append(form);
      list.append(li);
    }
    formatTimes(list);
  };

  const refresh = async () => {
    const res = await fetch('/api/v1/notifications/summary', { headers: { Accept: 'application/json' }, credentials: 'same-origin' });
    if (!res.ok) return;
    const data = await res.json();
    badge.textContent = data.unread > 99 ? '99+' : String(data.unread);
    badge.hidden = data.unread === 0;
    if (data.unread > lastUnread) announce(`You have ${data.unread} unread notification${data.unread === 1 ? '' : 's'}.`);
    lastUnread = data.unread;
    render(data.latest);
  };
  $('details', bell)?.addEventListener('toggle', (e) => { if (e.target.open) refresh().catch(() => {}); });
  refresh().catch(() => {});
  poll(refresh, 20000);
}

const queue = $('[data-queue]');
if (queue) {
  const target = $('[data-queue-body]', queue);
  const total = $('[data-queue-total]', queue);
  let lastTotal = Number(queue.dataset.total || 0);
  poll(async () => {
    const res = await fetch(queue.dataset.queue, { headers: { 'X-Requested-With': 'fetch' }, credentials: 'same-origin' });
    if (!res.ok) return;
    const html = await res.text();
    const newTotal = Number(res.headers.get('X-Queue-Total') ?? lastTotal);
    target.innerHTML = html;
    formatTimes(target);
    if (total) total.textContent = String(newTotal);
    if (newTotal !== lastTotal) announce(`The queue now has ${newTotal} incident${newTotal === 1 ? '' : 's'}.`);
    lastTotal = newTotal;
    const s = await fetch('/api/v1/operator/summary', { credentials: 'same-origin' });
    if (s.ok) {
      const m = await s.json();
      for (const [k, v] of Object.entries(m)) { const el = $(`[data-metric="${k}"]`); if (el) el.textContent = String(v); }
    }
  }, 15000);
}

const report = $('[data-report]');
if (report) {
  const steps = $$('.step', report);
  const bars = $$('.progress__bars span', report);
  const text = $('.progress__text', report);
  const lat = $('#Latitude', report);
  const lon = $('#Longitude', report);
  const address = $('#AddressText', report);
  const box = $('[data-location-box]', report);
  const boxText = $('[data-location-text]', report);
  const locError = $('[data-location-error]', report);
  let index = 0;

  const show = (i) => {
    index = i;
    steps.forEach((s, n) => (s.hidden = n !== i));
    bars.forEach((b, n) => b.classList.toggle('is-on', n <= i));
    if (text) text.textContent = `Step ${i + 1} of ${steps.length}`;
    if (i === steps.length - 1) buildReview();
    const heading = $('legend, h2', steps[i]);
    heading?.setAttribute('tabindex', '-1');
    heading?.focus({ preventScroll: false });
  };

  const valid = (i) => {
    for (const el of $$('input, select, textarea', steps[i])) {
      if (el.type === 'hidden' || el.disabled) continue;
      if (!el.checkValidity()) { el.reportValidity(); return false; }
    }
    if (i === 0 && !$('input[name="Category"]:checked', report)) {
      $('[data-category-error]', report).textContent = 'Choose what is happening.';
      $('input[name="Category"]', report).focus();
      return false;
    }
    if (steps[i].querySelector('[data-location-step]') && !(lat.value && lon.value) && !address.value.trim()) {
      locError.textContent = 'Share your location or type an address so help can find you.';
      address.focus();
      return false;
    }
    return true;
  };

  const buildReview = () => {
    const cat = $('input[name="Category"]:checked', report)?.closest('.choice')?.querySelector('label')?.textContent.trim() ?? '—';
    const danger = $('#InDanger', report).checked;
    const where = address.value.trim() || (lat.value ? `GPS ${Number(lat.value).toFixed(4)}, ${Number(lon.value).toFixed(4)}` : '—');
    $('[data-review]', report).innerHTML = '';
    const dl = $('[data-review]', report);
    for (const [k, v] of [['Type', cat], ['Immediate danger', danger ? 'Yes, flagged for urgent review' : 'No'], ['Location', where]]) {
      const dt = document.createElement('dt'); dt.textContent = k;
      const dd = document.createElement('dd'); dd.textContent = v;
      dl.append(dt, dd);
    }
  };

  $$('[data-next]', report).forEach((b) => b.addEventListener('click', () => { if (valid(index)) show(Math.min(index + 1, steps.length - 1)); }));
  $$('[data-back]', report).forEach((b) => b.addEventListener('click', () => show(Math.max(index - 1, 0))));
  $$('input[name="Category"]', report).forEach((r) => r.addEventListener('change', () => ($('[data-category-error]', report).textContent = '')));
  [address, $('#InDanger', report)].forEach((el) => el?.addEventListener('input', () => (locError.textContent = '')));

  $('[data-locate]', report)?.addEventListener('click', (e) => {
    const btn = e.currentTarget;
    if (!navigator.geolocation) { locError.textContent = 'This browser cannot share a location. Type an address instead.'; return; }
    btn.disabled = true;
    boxText.textContent = 'Finding your location…';
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        lat.value = pos.coords.latitude.toFixed(6);
        lon.value = pos.coords.longitude.toFixed(6);
        box.dataset.state = 'ok';
        boxText.textContent = `Location captured (accurate to about ${Math.round(pos.coords.accuracy)} m). You can still add an address or landmark below.`;
        locError.textContent = '';
        btn.disabled = false;
        btn.textContent = 'Update location';
      },
      (err) => {
        btn.disabled = false;
        delete box.dataset.state;
        boxText.textContent = err.code === 1
          ? 'Location permission was declined. Type an address or landmark below instead.'
          : 'We could not get your location. Type an address or landmark below.';
      },
      { enableHighAccuracy: true, timeout: 12000, maximumAge: 30000 });
  });

  const firstError = $('.field-error:not(:empty), .error-summary li', report) ? $$('.field-error:not(:empty)', report)[0] : null;
  if (firstError) show(Math.max(0, steps.findIndex((s) => s.contains(firstError)))); else show(0);
}

const share = $('[data-share-location]');
if (share) {
  const status = $('[data-share-status]');
  share.addEventListener('click', () => {
    if (!navigator.geolocation) { status.textContent = 'This browser cannot share a location.'; return; }
    share.disabled = true;
    status.textContent = 'Finding your location…';
    navigator.geolocation.getCurrentPosition(async (pos) => {
      const res = await fetch('/Responder/Location', {
        method: 'POST', credentials: 'same-origin',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded', RequestVerificationToken: csrf() },
        body: new URLSearchParams({ lat: pos.coords.latitude, lon: pos.coords.longitude })
      });
      status.textContent = res.ok ? 'Location shared with dispatch just now.' : 'Could not share your location. Try again.';
      share.disabled = false;
    }, () => { status.textContent = 'Location permission was declined.'; share.disabled = false; }, { enableHighAccuracy: true, timeout: 12000 });
  });
}

const demoPicks = $$('[data-demo-key]');
if (demoPicks.length) {
  const email = $('[data-login-email]');
  const password = $('[data-login-password]');
  const fill = (btn) => {
    email.value = btn.dataset.demoEmail;
    password.value = btn.dataset.demoPassword;
    announce(`${btn.dataset.demoKey} demo account filled in. Press Sign in.`);
    $('form[data-login-form] button[type="submit"]')?.focus();
  };
  demoPicks.forEach((b) => b.addEventListener('click', () => fill(b)));
  const wanted = new URLSearchParams(location.search).get('demo');
  const match = demoPicks.find((b) => b.dataset.demoKey === wanted);
  if (match) fill(match);
}
