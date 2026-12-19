import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { AnimatePresence, motion } from "motion/react";
import { Activity, CheckCircle2, Clock3, Users } from "lucide-react";
import { CategoryIcon } from "./domain";
import { Counter } from "./ui";
import { api } from "../lib/api";
import { ago, localName } from "../lib/format";
import { useNow } from "../lib/useNow";
import type { Category, Division, PublicStats, RecentItem } from "../lib/types";

export function LiveStats() {
  const { t } = useTranslation();
  const stats = useQuery({ queryKey: ["public-stats"], queryFn: () => api.get<PublicStats>("/api/v1/meta/stats"), refetchInterval: 60_000, staleTime: 30_000 });
  const s = stats.data;
  const items = [
    { icon: Activity, label: t("stats.reports"), node: <Counter value={s?.reports ?? 0} /> },
    { icon: CheckCircle2, label: t("stats.helped"), node: <Counter value={s?.helped ?? 0} /> },
    { icon: Clock3, label: t("stats.response"), node: s?.averageResponseMinutes != null ? <><Counter value={s.averageResponseMinutes} decimals={1} /><span className="ml-1 text-base font-semibold text-fg-mute">{t("common.min")}</span></> : <span>—</span> },
    { icon: Users, label: t("stats.responders"), node: <Counter value={s?.responders ?? 0} /> }
  ];
  return (
    <ul className="grid grid-cols-2 gap-px overflow-hidden rounded-2xl border border-line bg-line shadow-card">
      {items.map((i) => (
        <li key={i.label} className="grid grid-cols-1 content-center gap-x-3 bg-card px-4 py-4 sm:grid-cols-[auto_1fr] sm:px-5">
          <span className="hidden size-11 shrink-0 place-items-center rounded-xl bg-primary-soft text-primary sm:row-span-2 sm:grid sm:self-center"><i.icon className="size-5" aria-hidden /></span>
          <p className="order-2 min-w-0 text-[13px] leading-snug text-fg-mute sm:col-start-2 sm:row-start-2">{i.label}</p>
          <p className="order-1 min-w-0 text-2xl font-black leading-tight sm:col-start-2 sm:row-start-1 sm:text-3xl">{i.node}</p>
        </li>
      ))}
    </ul>
  );
}

export function RecentFeed() {
  const { t } = useTranslation();
  useNow(30_000);
  const feed = useQuery({ queryKey: ["public-recent"], queryFn: () => api.get<RecentItem[]>("/api/v1/meta/recent"), refetchInterval: 30_000 });
  const locs = useQuery({ queryKey: ["locations"], queryFn: () => api.get<Division[]>("/api/v1/meta/locations"), staleTime: Infinity });
  const place = (r: RecentItem) => {
    const d = locs.data?.flatMap((x) => x.districts).find((x) => x.id === r.district);
    return d ? localName(d) : "";
  };
  const rows = (feed.data ?? []).slice(0, 5);
  return (
    <div className="rounded-2xl border border-line bg-card p-4 shadow-card sm:p-5">
      <div className="mb-3 flex items-center justify-between">
        <h3 className="flex items-center gap-2 font-bold"><span className="relative grid size-2.5 place-items-center"><span className="pulse absolute inset-0 rounded-full text-ok" /><span className="size-2.5 rounded-full bg-ok" /></span>{t("stats.recent")}</h3>
      </div>
      <ul className="divide-y divide-line">
        <AnimatePresence initial={false}>
          {rows.map((r) => (
            <motion.li key={r.category + r.atUtc} layout initial={{ opacity: 0, y: -12 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0 }} className="flex items-center gap-3 py-2.5">
              <CategoryIcon category={r.category as Category} />
              <span className="min-w-0 flex-1"><span className="block truncate text-[15px] font-semibold">{t(`catShort.${r.category}`)}{place(r) ? ` · ${place(r)}` : ""}</span><span className="block text-xs text-fg-mute">{t(`statusShort.${r.status}`)}</span></span>
              <span className="shrink-0 text-xs text-fg-mute">{ago(r.atUtc)}</span>
            </motion.li>
          ))}
        </AnimatePresence>
      </ul>
    </div>
  );
}
