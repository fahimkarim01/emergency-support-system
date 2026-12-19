import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { MapView, type Marker } from "../../components/MapView";
import { IncidentPanel } from "./IncidentPanel";
import { prioColor } from "../../components/domain";
import { api } from "../../lib/api";
import { useTitle } from "../../components/ui";
import type { MapSnapshot } from "../../lib/types";

export default function MapPage() {
  const { t } = useTranslation();
  const [open, setOpen] = useState<number | null>(null);
  useTitle(t("nav.map"));
  const map = useQuery({ queryKey: ["op-map"], queryFn: () => api.get<MapSnapshot>("/api/v1/operator/map"), refetchInterval: 15_000 });
  const markers = useMemo<Marker[]>(() => [
    ...(map.data?.incidents ?? []).map((i): Marker => ({ id: `i${i.id}`, lat: i.lat, lon: i.lon, kind: "pin", color: prioColor[i.priority] ?? "#d4291d", label: "!", title: `${i.reference} · ${t(`cat.${i.category}`)}`, onClick: () => setOpen(i.id) })),
    ...(map.data?.responders ?? []).map((r): Marker => ({ id: `r${r.id}`, lat: r.lat, lon: r.lon, kind: "dot", color: r.availability === "Available" ? "#1a7f4b" : r.availability === "Busy" ? "#d98300" : "#77837d", title: `${r.name} · ${t(`unit.${r.unit}`)}${r.job ? ` · ${r.job}` : ""}` }))
  ], [map.data, t]);
  return (
    <div className="relative h-[calc(100dvh-7.5rem)] lg:h-[calc(100dvh-4rem)]">
      <MapView label={t("ops.mapTitle")} center={[23.7806, 90.4075]} zoom={11} markers={markers} className="absolute inset-0 !min-h-0" />
      {open && <div className="absolute inset-y-0 right-0 z-[600] w-full border-l border-line bg-card shadow-pop sm:w-[26rem]"><IncidentPanel key={open} id={open} onClose={() => setOpen(null)} /></div>}
    </div>
  );
}
