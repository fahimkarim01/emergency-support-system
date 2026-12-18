const root = document.querySelector('.mapview');
const L = window.L;

if (root && L) {
  const listEl = root.querySelector('[data-map-list]');
  const countEl = root.querySelector('[data-map-count]');
  const layers = { incidents: true, responders: true };
  const incidentUrl = (id) => root.dataset.incidentUrl.replace('__id__', id);

  const map = L.map('ops-map', { zoomControl: true }).setView([23.78, 90.4], 12);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; OpenStreetMap contributors'
  }).addTo(map);
  const group = L.layerGroup().addTo(map);
  let fitted = false;
  let current = { incidents: [], responders: [] };
  const markers = new Map();

  const words = (s) => s.replace(/([a-z])([A-Z])/g, '$1 $2');
  const el = (tag, cls, text) => {
    const n = document.createElement(tag);
    if (cls) n.className = cls;
    if (text !== undefined) n.textContent = text;
    return n;
  };
  const ago = (iso) => {
    const m = Math.max(0, Math.round((Date.now() - new Date(iso).getTime()) / 60000));
    return m < 60 ? `${m} min ago` : `${Math.floor(m / 60)} h ${m % 60} min ago`;
  };
  const colour = { critical: 'var(--crit-solid)', high: 'var(--high-solid)', medium: '#c48a05', low: 'var(--low-solid)' };

  const incidentPopup = (i) => {
    const box = el('div');
    box.append(el('strong', '', `${i.reference} · ${i.category}`));
    box.append(el('div', '', `${i.priority} · ${words(i.status)}${i.overdue ? ' · overdue' : ''}`));
    if (i.address) box.append(el('div', '', i.address));
    box.append(el('div', '', i.summary));
    box.append(el('div', 'muted', `Reported ${ago(i.createdAtUtc)}${i.responder ? ` · ${i.responder}` : ''}`));
    const a = el('a', '', 'Open incident');
    a.href = incidentUrl(i.id);
    box.append(a);
    return box;
  };
  const responderPopup = (r) => {
    const box = el('div');
    box.append(el('strong', '', r.name));
    box.append(el('div', '', `${r.unit} · ${words(r.availability)}`));
    if (r.job) box.append(el('div', '', `On ${r.job}`));
    if (r.seenAtUtc) box.append(el('div', 'muted', `Position ${ago(r.seenAtUtc)}`));
    return box;
  };

  const pin = (cls, label) => L.divIcon({ className: '', html: `<div class="pin ${cls}">${label}</div>`, iconSize: [0, 0] });

  const render = () => {
    group.clearLayers();
    markers.clear();
    listEl.replaceChildren();
    const bounds = [];
    let n = 0;
    if (layers.incidents) {
      for (const i of current.incidents) {
        const p = i.priority.toLowerCase();
        const m = L.marker([i.lat, i.lon], { icon: pin(`pin--${p}`, p === 'critical' ? '!' : i.priority[0]), title: `${i.reference} ${i.category}` });
        m.bindPopup(() => incidentPopup(i));
        m.addTo(group);
        markers.set(`i${i.id}`, m);
        bounds.push([i.lat, i.lon]);
        n++;
        const li = el('li');
        const btn = el('button', 'mapview__item');
        btn.type = 'button';
        const dot = el('span', 'dot');
        dot.style.background = colour[p] ?? 'var(--brand)';
        const text = el('span');
        text.append(el('strong', '', `${i.category} · ${i.priority}`));
        text.append(el('span', '', `${i.address ?? i.reference} · ${words(i.status)}${i.overdue ? ' · overdue' : ''}`));
        btn.append(dot, text);
        btn.addEventListener('click', () => { map.setView([i.lat, i.lon], Math.max(map.getZoom(), 15)); m.openPopup(); });
        li.append(btn);
        listEl.append(li);
      }
    }
    if (layers.responders) {
      for (const r of current.responders) {
        const state = r.availability === 'Available' ? 'is-available' : r.availability === 'Busy' ? 'is-busy' : 'is-off';
        const m = L.marker([r.lat, r.lon], { icon: pin(`pin--unit ${state}`, r.unit[0]), title: r.name });
        m.bindPopup(() => responderPopup(r));
        m.addTo(group);
        bounds.push([r.lat, r.lon]);
        n++;
        const li = el('li');
        const btn = el('button', 'mapview__item');
        btn.type = 'button';
        const dot = el('span', 'dot');
        dot.style.background = state === 'is-available' ? 'var(--ok-solid)' : '#5b6b7a';
        dot.style.borderRadius = '3px';
        const text = el('span');
        text.append(el('strong', '', r.name));
        text.append(el('span', '', `${r.unit} · ${words(r.availability)}${r.job ? ` · ${r.job}` : ''}`));
        btn.append(dot, text);
        btn.addEventListener('click', () => { map.setView([r.lat, r.lon], Math.max(map.getZoom(), 15)); m.openPopup(); });
        li.append(btn);
        listEl.append(li);
      }
    }
    countEl.textContent = `${n} on the map`;
    if (!fitted && bounds.length) { map.fitBounds(bounds, { padding: [40, 40], maxZoom: 14 }); fitted = true; }
  };

  const load = async () => {
    try {
      const res = await fetch(root.dataset.mapUrl, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
      if (!res.ok) return;
      current = await res.json();
      render();
    } catch { }
  };

  root.querySelectorAll('[data-layer]').forEach((b) =>
    b.addEventListener('click', () => {
      const key = b.dataset.layer;
      layers[key] = !layers[key];
      b.setAttribute('aria-pressed', String(layers[key]));
      render();
    }));

  load();
  setInterval(() => { if (!document.hidden) load(); }, 15000);
}
const mini = document.querySelector('[data-minimap]');
if (mini && window.L) {
  const lat = Number(mini.dataset.lat);
  const lon = Number(mini.dataset.lon);
  const m = window.L.map(mini, { scrollWheelZoom: false }).setView([lat, lon], 15);
  window.L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; OpenStreetMap contributors'
  }).addTo(m);
  window.L.marker([lat, lon], {
    icon: window.L.divIcon({ className: '', html: `<div class="pin pin--${mini.dataset.prio}">!</div>`, iconSize: [0, 0] })
  }).addTo(m);
}
