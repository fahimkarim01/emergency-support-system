import { useEffect, useRef } from "react";
import L from "leaflet";
import clsx from "clsx";

export interface Marker {
  id: string;
  lat: number;
  lon: number;
  kind: "pin" | "dot";
  color: string;
  label?: string;
  title?: string;
  pulse?: boolean;
  onClick?: () => void;
}

export interface Line { id: string; from: [number, number]; to: [number, number]; color: string }

interface Props {
  center: [number, number];
  zoom?: number;
  markers?: Marker[];
  lines?: Line[];
  fit?: boolean;
  focus?: string | null;
  className?: string;
  onPick?: (lat: number, lon: number) => void;
  draggablePin?: { lat: number; lon: number } | null;
  label: string;
}

const iconFor = (m: Marker) =>
  m.kind === "pin"
    ? L.divIcon({ className: "ess-pin", iconSize: [34, 34], iconAnchor: [17, 34], html: `<div style="background:${m.color}"><span>${m.label ?? ""}</span></div>` })
    : L.divIcon({ className: "ess-pin", iconSize: [18, 18], iconAnchor: [9, 9], html: `<div class="ess-dot" style="background:${m.color}"></div>` });

export function MapView({ center, zoom = 13, markers = [], lines = [], fit, focus, className, onPick, draggablePin, label }: Props) {
  const el = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const layer = useRef<L.LayerGroup | null>(null);
  const pin = useRef<L.Marker | null>(null);
  const known = useRef(new Map<string, L.Marker>());
  const flights = useRef(new Map<string, number>());
  const linesRef = useRef(new Map<string, L.Polyline>());
  const fitted = useRef(false);
  const pick = useRef(onPick);
  pick.current = onPick;

  useEffect(() => {
    if (!el.current || map.current) return;
    const m = L.map(el.current, { center, zoom, zoomControl: true, attributionControl: true, scrollWheelZoom: true, worldCopyJump: false });
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", { maxZoom: 19, attribution: "© OpenStreetMap" }).addTo(m);
    layer.current = L.layerGroup().addTo(m);
    m.on("click", (e: L.LeafletMouseEvent) => pick.current?.(e.latlng.lat, e.latlng.lng));
    map.current = m;
    const ro = new ResizeObserver(() => m.invalidateSize());
    ro.observe(el.current);
    return () => { ro.disconnect(); flights.current.forEach((f) => cancelAnimationFrame(f)); flights.current.clear(); m.remove(); map.current = null; known.current.clear(); linesRef.current.clear(); fitted.current = false; };
  }, []);

  const glide = (mk: L.Marker, id: string, lat: number, lon: number) => {
    const a = mk.getLatLng();
    if (Math.abs(a.lat - lat) < 1e-7 && Math.abs(a.lng - lon) < 1e-7) return;
    const prev = flights.current.get(id);
    if (prev) cancelAnimationFrame(prev);
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) { mk.setLatLng([lat, lon]); return; }
    const t0 = performance.now();
    const step = (now: number) => {
      const k = Math.min(1, (now - t0) / 900);
      const e = 1 - (1 - k) ** 3;
      mk.setLatLng([a.lat + (lat - a.lat) * e, a.lng + (lon - a.lng) * e]);
      if (k < 1) flights.current.set(id, requestAnimationFrame(step)); else flights.current.delete(id);
    };
    flights.current.set(id, requestAnimationFrame(step));
  };

  useEffect(() => {
    const g = layer.current;
    if (!g || !map.current) return;
    const seen = new Set<string>();
    for (const m of markers) {
      seen.add(m.id);
      let mk = known.current.get(m.id);
      if (!mk) {
        mk = L.marker([m.lat, m.lon], { icon: iconFor(m), title: m.title, keyboard: true, riseOnHover: true }).addTo(g);
        known.current.set(m.id, mk);
      } else {
        glide(mk, m.id, m.lat, m.lon);
        mk.setIcon(iconFor(m));
      }
      mk.off("click");
      if (m.onClick) mk.on("click", () => m.onClick?.());
      if (m.title) mk.bindTooltip(m.title, { direction: "top", offset: [0, m.kind === "pin" ? -30 : -8] });
    }
    for (const [id, mk] of known.current) if (!seen.has(id)) { g.removeLayer(mk); known.current.delete(id); const f = flights.current.get(id); if (f) cancelAnimationFrame(f); }
    if (fit && markers.length && !fitted.current) {
      fitted.current = true;
      map.current.fitBounds(L.latLngBounds(markers.map((m) => [m.lat, m.lon] as [number, number])), { padding: [48, 48], maxZoom: 15 });
    }
  }, [markers, fit]);

  useEffect(() => {
    const g = layer.current;
    if (!g) return;
    const keep = new Set<string>();
    for (const l of lines) {
      keep.add(l.id);
      const existing = linesRef.current.get(l.id);
      if (existing) existing.setLatLngs([l.from, l.to]);
      else linesRef.current.set(l.id, L.polyline([l.from, l.to], { color: l.color, weight: 3, opacity: 0.8, dashArray: "2 8", lineCap: "round" }).addTo(g));
    }
    for (const [id, pl] of linesRef.current) if (!keep.has(id)) { g.removeLayer(pl); linesRef.current.delete(id); }
  }, [lines.map((l) => l.id + l.from.join() + l.to.join()).join("|")]);

  useEffect(() => {
    if (!focus || !map.current) return;
    const mk = known.current.get(focus);
    if (mk) map.current.flyTo(mk.getLatLng(), Math.max(map.current.getZoom(), 15), { duration: 0.6 });
  }, [focus]);

  useEffect(() => {
    const m = map.current;
    if (!m) return;
    if (!draggablePin) { pin.current?.remove(); pin.current = null; return; }
    const ll: L.LatLngExpression = [draggablePin.lat, draggablePin.lon];
    if (!pin.current) {
      pin.current = L.marker(ll, { draggable: true, icon: iconFor({ id: "me", lat: 0, lon: 0, kind: "pin", color: "#d4291d", label: "!" }), keyboard: true }).addTo(m);
      pin.current.on("dragend", () => { const p = pin.current!.getLatLng(); pick.current?.(p.lat, p.lng); });
      m.setView(ll, Math.max(m.getZoom(), 16));
    } else if (!pin.current.getLatLng().equals(ll)) { pin.current.setLatLng(ll); m.panTo(ll); }
  }, [draggablePin?.lat, draggablePin?.lon]);

  return <div ref={el} role="region" aria-label={label} className={clsx("z-0 min-h-48 w-full overflow-hidden", className)} />;
}
