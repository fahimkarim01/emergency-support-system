import { useEffect, useMemo, useRef, useState } from "react";
import { useSearchParams, useNavigate } from "react-router-dom";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import * as Dialog from "@radix-ui/react-dialog";
import { AnimatePresence, motion } from "motion/react";
import clsx from "clsx";
import { AlertTriangle, Command, Inbox, Search, Users2, Hourglass, Truck, CornerDownLeft } from "lucide-react";
import { Badge, Button, Counter, Empty, ErrorBox, Select, Segmented, Skeleton, useTitle, useToast } from "../../components/ui";
import { CategoryIcon, PriorityBadge, StatusBadge, categories, categoryMeta, prioColor } from "../../components/domain";
import { MapView, type Marker } from "../../components/MapView";
import { CoachMarks } from "../../components/Coach";
import { IncidentPanel, SlaTimer } from "./IncidentPanel";
import { api } from "../../lib/api";
import { useSession } from "../../lib/session";
import { useMedia } from "../../lib/useMedia";
import { ago, digits } from "../../lib/format";
import type { MapSnapshot, Paged, QueueRow, QueueSummary } from "../../lib/types";

const views = ["attention", "progress", "open", "finished"] as const;
const DHAKA: [number, number] = [23.7806, 90.4075];

function Kpi({ icon: Icon, label, value, tone }: { icon: typeof Inbox; label: string; value: number; tone?: "danger" | "warn" }) {
  return (
    <div className={clsx("flex shrink-0 items-center gap-3 rounded-xl border px-3 py-2 sm:px-3.5 sm:py-2.5", tone === "danger" && value > 0 ? "border-danger/40 bg-danger-soft" : "border-line bg-card")}>
      <Icon className={clsx("size-5", tone === "danger" && value > 0 ? "text-danger" : "text-fg-mute")} aria-hidden />
      <div className="leading-tight"><p className="text-xl font-black"><Counter value={value} /></p><p className="text-xs text-fg-mute">{label}</p></div>
    </div>
  );
}

function Palette({ open, onOpenChange, rows, onPick }: { open: boolean; onOpenChange: (o: boolean) => void; rows: QueueRow[]; onPick: (id: number) => void }) {
  const { t } = useTranslation();
  const nav = useNavigate();
  const [q, setQ] = useState("");
  const [i, setI] = useState(0);
  const base = window.location.pathname.startsWith("/admin") ? "/admin" : "/operator";
  const items = useMemo(() => {
    const go = [{ k: "g1", label: t("nav.map"), run: () => nav(`${base}/map`) }, { k: "g2", label: t("nav.responders"), run: () => nav(`${base}/responders`) }, { k: "g3", label: t("nav.profile"), run: () => nav(`${base}/profile`) }];
    const needle = q.trim().toLowerCase();
    const inc = rows.filter((r) => !needle || `${r.reference} ${r.reporterName} ${r.address ?? ""} ${t(`cat.${r.category}`)}`.toLowerCase().includes(needle)).slice(0, 8)
      .map((r) => ({ k: `i${r.id}`, label: `${r.reference} · ${t(`cat.${r.category}`)} · ${r.reporterName}`, run: () => onPick(r.id) }));
    return [...inc, ...go.filter((g) => !needle || g.label.toLowerCase().includes(needle))];
  }, [q, rows]);
  useEffect(() => { setI(0); }, [q]);
  useEffect(() => { if (open) setQ(""); }, [open]);
  const run = (n: number) => { items[n]?.run(); onOpenChange(false); };
  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="fixed inset-0 z-50 bg-black/50" />
        <Dialog.Content aria-describedby={undefined} className="fixed left-1/2 top-[14%] z-50 w-[calc(100%-2rem)] max-w-xl -translate-x-1/2 overflow-hidden rounded-2xl border border-line bg-card shadow-pop focus:outline-none">
          <Dialog.Title className="sr-only">{t("ops.palette")}</Dialog.Title>
          <div className="flex items-center gap-3 border-b border-line px-4"><Search className="size-5 text-fg-mute" aria-hidden />
            <input autoFocus value={q} onChange={(e) => setQ(e.target.value)} placeholder={t("ops.palette")} aria-label={t("ops.palette")} className="h-14 flex-1 bg-transparent text-base outline-none placeholder:text-fg-mute"
              onKeyDown={(e) => { if (e.key === "ArrowDown") { e.preventDefault(); setI((n) => Math.min(items.length - 1, n + 1)); } else if (e.key === "ArrowUp") { e.preventDefault(); setI((n) => Math.max(0, n - 1)); } else if (e.key === "Enter") run(i); }} /></div>
          <ul className="max-h-80 overflow-y-auto p-2" role="listbox">
            {items.map((it, n) => <li key={it.k} role="option" aria-selected={n === i}><button onMouseEnter={() => setI(n)} onClick={() => run(n)} className={clsx("flex w-full items-center justify-between rounded-lg px-3 py-2.5 text-left text-sm", n === i ? "bg-primary-soft text-primary" : "text-fg-soft")}>{it.label}{n === i && <CornerDownLeft className="size-4" aria-hidden />}</button></li>)}
          </ul>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

export default function Console() {
  const { t } = useTranslation();
  const { session } = useSession();
  const user = session!.user!;
  const [params, setParams] = useSearchParams();
  const openId = params.get("open") ? Number(params.get("open")) : null;
  const [view, setView] = useState<(typeof views)[number]>("attention");
  const [search, setSearch] = useState("");
  const [priority, setPriority] = useState("");
  const [category, setCategory] = useState("");
  const [page, setPage] = useState(1);
  const [palette, setPalette] = useState(false);
  const seen = useRef<Set<number> | null>(null);
  const [fresh, setFresh] = useState<Set<number>>(new Set());
  const toast = useToast();
  const wide = useMedia("(min-width: 1024px)");
  useTitle(t("ops.title"));

  const qs = `view=${view}&q=${encodeURIComponent(search)}&priority=${priority}&category=${category}&page=${page}`;
  const queue = useQuery({ queryKey: ["queue", qs], queryFn: () => api.get<Paged<QueueRow>>(`/api/v1/operator/queue?${qs}`), placeholderData: keepPreviousData, refetchInterval: 30_000 });
  const summary = useQuery({ queryKey: ["op-summary"], queryFn: () => api.get<QueueSummary>("/api/v1/operator/summary"), refetchInterval: 30_000 });
  const map = useQuery({ queryKey: ["op-map"], queryFn: () => api.get<MapSnapshot>("/api/v1/operator/map"), refetchInterval: 20_000 });

  const select = (id: number | null) => { const p = new URLSearchParams(params); if (id) p.set("open", String(id)); else p.delete("open"); setParams(p, { replace: true }); };

  useEffect(() => {
    const rows = queue.data?.items;
    if (!rows || view !== "attention") return;
    const ids = new Set(rows.map((r) => r.id));
    if (seen.current) { const added = rows.filter((r) => !seen.current!.has(r.id)).map((r) => r.id); if (added.length) { setFresh(new Set(added)); toast("info", t("ops.newRequest", { ref: rows.find((r) => r.id === added[0])?.reference ?? "" })); window.setTimeout(() => setFresh(new Set()), 4000); } }
    seen.current = ids;
  }, [queue.data, view]);

  useEffect(() => {
    const h = (e: KeyboardEvent) => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") { e.preventDefault(); setPalette((p) => !p); } };
    window.addEventListener("keydown", h);
    return () => window.removeEventListener("keydown", h);
  }, []);

  const markers = useMemo<Marker[]>(() => {
    const m: Marker[] = [];
    for (const i of map.data?.incidents ?? []) m.push({ id: `i${i.id}`, lat: i.lat, lon: i.lon, kind: "pin", color: prioColor[i.priority] ?? "#d4291d", label: "!", title: `${i.reference} · ${t(`cat.${i.category}`)}`, onClick: () => select(i.id) });
    for (const r of map.data?.responders ?? []) m.push({ id: `r${r.id}`, lat: r.lat, lon: r.lon, kind: "dot", color: r.availability === "Available" ? "#1a7f4b" : r.availability === "Busy" ? "#d98300" : "#77837d", title: `${r.name} · ${t(`unit.${r.unit}`)}` });
    return m;
  }, [map.data, t]);

  const rows = queue.data?.items ?? [];
  const total = queue.data ? Math.max(1, Math.ceil(queue.data.total / queue.data.pageSize)) : 1;
  const s = summary.data;

  return (
    <div className="flex h-[calc(100dvh-7.5rem)] flex-col lg:h-[calc(100dvh-4rem)]">
      <div className="flex items-center gap-2.5 overflow-x-auto border-b border-line bg-bg-soft px-3 py-2.5 scroll-thin sm:px-4 sm:py-3 lg:flex-wrap lg:overflow-visible">
        <Kpi icon={Inbox} label={t("ops.kpi.awaiting")} value={s?.awaitingTriage ?? 0} />
        <Kpi icon={Hourglass} label={t("ops.kpi.dispatch")} value={s?.awaitingDispatch ?? 0} />
        <Kpi icon={Truck} label={t("ops.kpi.progress")} value={s?.inProgress ?? 0} />
        <Kpi icon={AlertTriangle} label={t("ops.kpi.overdue")} value={s?.overdue ?? 0} tone="danger" />
        <Kpi icon={Users2} label={t("ops.kpi.free")} value={s?.availableResponders ?? 0} />
        <button onClick={() => setPalette(true)} className="ml-auto hidden h-10 items-center gap-2 rounded-xl border border-line-strong bg-card px-3 text-sm text-fg-mute hover:bg-bg-soft md:flex"><Command className="size-4" aria-hidden />{t("ops.palette")}<kbd className="rounded bg-bg-soft px-1.5 text-xs">Ctrl K</kbd></button>
      </div>
      {user.demo && <div className="px-4 pt-3"><CoachMarks role="operator" /></div>}

      <div className="grid min-h-0 flex-1 grid-cols-1 lg:grid-cols-[minmax(21rem,26rem)_1fr] xl:grid-cols-[26rem_1fr_28rem]">
        <section className="flex min-h-0 min-w-0 flex-col border-r border-line bg-card" aria-label={t("ops.queue")}>
          <div className="space-y-2.5 border-b border-line p-3">
            <Segmented label={t("ops.queue")} value={view} onChange={(v) => { setView(v); setPage(1); }} options={views.map((v) => ({ value: v, label: t(`ops.views.${v}`), count: v === "attention" ? (s?.awaitingTriage ?? 0) : undefined }))} />
            <div className="relative"><Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-fg-mute" aria-hidden /><input type="search" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} placeholder={t("ops.searchPlaceholder")} aria-label={t("common.search")} className="h-10 w-full rounded-xl border border-line-strong bg-card pl-9 pr-3 text-sm focus:border-primary focus:outline-none focus:ring-4 focus:ring-[var(--ring)]" /></div>
            <div className="grid grid-cols-2 gap-2">
              <Select className="h-10 text-sm" aria-label={t("ops.urgency")} value={priority} onChange={(e) => { setPriority(e.target.value); setPage(1); }}><option value="">{t("ops.allPriorities")}</option>{["Critical", "High", "Medium", "Low"].map((p) => <option key={p} value={p}>{t(`prio.${p}`)}</option>)}</Select>
              <Select className="h-10 text-sm" aria-label={t("ops.type")} value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}><option value="">{t("ops.allTypes")}</option>{categories.map((c) => <option key={c} value={c}>{t(`catShort.${c}`)}</option>)}</Select>
            </div>
          </div>
          <div className="min-h-0 flex-1 overflow-y-auto scroll-thin" aria-live="polite">
            {queue.isLoading ? <div className="space-y-2 p-3">{Array.from({ length: 6 }, (_, i) => <Skeleton key={i} className="h-20" />)}</div> : queue.isError ? <ErrorBox error={queue.error} onRetry={() => void queue.refetch()} /> : rows.length === 0 ? <Empty icon={<Inbox className="size-7" />} title={t("common.noResults")} /> : (
              <ul>
                <AnimatePresence initial={false}>
                  {rows.map((r) => (
                    <motion.li key={r.id} layout initial={{ opacity: 0, x: -20 }} animate={{ opacity: 1, x: 0 }} exit={{ opacity: 0 }}>
                      <button onClick={() => select(r.id)} aria-current={openId === r.id} className={clsx("relative flex w-full items-start gap-3 border-b border-line px-3.5 py-3.5 text-left transition-colors hover:bg-bg-soft", openId === r.id && "bg-primary-soft/60", fresh.has(r.id) && "bg-warn-soft")}>
                        <span className="absolute inset-y-0 left-0 w-1" style={{ background: prioColor[r.priority] }} aria-hidden />
                        <CategoryIcon category={r.category} />
                        <span className="min-w-0 flex-1">
                          <span className="flex items-center justify-between gap-2"><span className="truncate font-semibold">{t(`cat.${r.category}`)}</span><PriorityBadge priority={r.priority} /></span>
                          <span className="num block truncate text-xs text-fg-mute">{r.reference} · {r.reporterName}</span>
                          <span className="block truncate text-sm text-fg-soft">{r.address ?? "—"}</span>
                          <span className="mt-1.5 flex flex-wrap items-center gap-2"><StatusBadge status={r.status} />{r.responderName && <span className="text-xs text-fg-mute">{r.responderName}</span>}{r.status === "Submitted" ? <SlaTimer createdAt={r.createdAtUtc} targetSeconds={r.priority === "Critical" ? 120 : r.priority === "High" ? 300 : r.priority === "Medium" ? 900 : 1800} status={r.status} /> : <span className="text-xs text-fg-mute">{ago(r.createdAtUtc)}</span>}</span>
                        </span>
                      </button>
                    </motion.li>
                  ))}
                </AnimatePresence>
              </ul>
            )}
          </div>
          {total > 1 && <div className="flex items-center justify-between border-t border-line p-2.5"><Button size="sm" variant="ghost" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("common.prev")}</Button><span className="text-xs text-fg-mute">{t("common.page", { n: digits(page), total: digits(total) })}</span><Button size="sm" variant="ghost" disabled={page >= total} onClick={() => setPage(page + 1)}>{t("common.next")}</Button></div>}
        </section>

        <section className="relative hidden min-h-0 lg:block" aria-label={t("ops.mapTitle")}>
          {wide && <MapView label={t("ops.mapTitle")} center={DHAKA} zoom={11} markers={markers} focus={openId ? `i${openId}` : null} className="absolute inset-0 !min-h-0" />}
          <div className="absolute bottom-4 left-4 z-[500] flex flex-wrap gap-2 rounded-xl border border-line bg-card/95 px-3 py-2 text-xs font-medium shadow-card backdrop-blur">
            {([["Critical", "#d4291d"], ["High", "#d98300"], ["Medium", "#2d6ab5"]] as const).map(([k, c]) => <span key={k} className="flex items-center gap-1.5"><span className="size-2.5 rounded-full" style={{ background: c }} />{t(`prio.${k}`)}</span>)}
            <span className="flex items-center gap-1.5"><span className="size-2.5 rounded-full bg-ok" />{t("avail.Available")}</span>
            <span className="flex items-center gap-1.5"><span className="size-2.5 rounded-full bg-warn" />{t("avail.Busy")}</span>
          </div>
          {!openId && <div className="pointer-events-none absolute left-1/2 top-4 z-[500] -translate-x-1/2"><Badge tone="primary" className="shadow-card"><span className="size-1.5 animate-pulse rounded-full bg-current" />{t("ops.live")}</Badge></div>}
        </section>

        <aside className={clsx("min-h-0 border-l border-line bg-card", openId ? "fixed inset-x-0 top-0 bottom-[calc(4rem+env(safe-area-inset-bottom))] z-40 lg:bottom-0 xl:static" : "hidden xl:block")} aria-label={t("ops.review")}>
          {openId ? <IncidentPanel key={openId} id={openId} onClose={() => select(null)} /> : <Empty icon={<Inbox className="size-7" />} title={t("ops.pickOne")} sub={t("ops.pickOneSub")} />}
        </aside>
      </div>
      <Palette open={palette} onOpenChange={setPalette} rows={rows} onPick={select} />
    </div>
  );
}
