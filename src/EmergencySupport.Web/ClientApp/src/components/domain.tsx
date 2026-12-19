import { Ambulance, Droplets, Flame, HeartHandshake, HelpCircle, LifeBuoy, Siren, Car, CloudLightning, UserSearch, type LucideIcon } from "lucide-react";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { Badge, type Tone } from "./ui";
import type { Category, Priority, Status } from "../lib/types";

export const categories: Category[] = ["Medical", "Fire", "Accident", "Police", "WomenChildSafety", "Disaster", "WaterRescue", "MissingPerson", "Other"];

export const categoryMeta: Record<Category, { icon: LucideIcon; color: string }> = {
  Medical: { icon: Ambulance, color: "#d4291d" },
  Fire: { icon: Flame, color: "#e5571b" },
  Police: { icon: Siren, color: "#2563a8" },
  Accident: { icon: Car, color: "#b86a00" },
  Disaster: { icon: CloudLightning, color: "#6b4fb5" },
  Other: { icon: HelpCircle, color: "#5d6b64" },
  WomenChildSafety: { icon: HeartHandshake, color: "#b8327a" },
  MissingPerson: { icon: UserSearch, color: "#0f7d86" },
  WaterRescue: { icon: LifeBuoy, color: "#1a76b8" }
};

export function CategoryIcon({ category, size = "md" }: { category: Category | string; size?: "sm" | "md" | "lg" }) {
  const m = categoryMeta[category as Category] ?? { icon: Droplets, color: "#5d6b64" };
  const Icon = m.icon;
  return (
    <span className={clsx("grid shrink-0 place-items-center rounded-xl", size === "sm" ? "size-8" : size === "lg" ? "size-14 rounded-2xl" : "size-10")} style={{ background: `color-mix(in srgb, ${m.color} 14%, transparent)`, color: m.color }}>
      <Icon className={size === "lg" ? "size-7" : size === "sm" ? "size-4" : "size-5"} aria-hidden />
    </span>
  );
}

const statusTone: Record<Status, Tone> = {
  Submitted: "warn", Triaged: "info", Dispatched: "info", EnRoute: "primary", OnScene: "primary", Resolved: "ok", Closed: "neutral", Rejected: "neutral", Cancelled: "neutral"
};
export function StatusBadge({ status, long }: { status: Status | string; long?: boolean }) {
  const { t } = useTranslation();
  return <Badge tone={statusTone[status as Status] ?? "neutral"} dot>{t(`${long ? "status" : "statusShort"}.${status}`)}</Badge>;
}

const prioTone: Record<Priority, Tone> = { Low: "neutral", Medium: "info", High: "warn", Critical: "danger" };
export function PriorityBadge({ priority }: { priority: Priority | string }) {
  const { t } = useTranslation();
  return <Badge tone={prioTone[priority as Priority] ?? "neutral"}>{t(`prio.${priority}`)}</Badge>;
}

export const prioColor: Record<string, string> = { Low: "#77837d", Medium: "#2d6ab5", High: "#d98300", Critical: "#d4291d" };
