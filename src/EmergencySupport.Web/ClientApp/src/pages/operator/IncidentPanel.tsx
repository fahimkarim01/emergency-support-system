import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Clock, MapPin, Phone, UserRound, X, Check, Navigation, Zap, Ruler } from "lucide-react";
import clsx from "clsx";
import { Badge, Button, Card, ErrorBox, Field, Modal, Select, Skeleton, Textarea, useToast } from "../../components/ui";
import { CategoryIcon, PriorityBadge, StatusBadge, categories } from "../../components/domain";
import { Timeline } from "../../components/IncidentBits";
import { api, ApiError } from "../../lib/api";
import { ago, clock, dateTime, digits, phoneDisplay, telHref } from "../../lib/format";
import { useNow } from "../../lib/useNow";
import type { Category, IncidentDetail, Priority } from "../../lib/types";

const priorities: Priority[] = ["Low", "Medium", "High", "Critical"];

export function SlaTimer({ createdAt, targetSeconds, status }: { createdAt: string; targetSeconds: number; status: string }) {
  const { t } = useTranslation();
  const now = useNow();
  if (status !== "Submitted") return null;
  const elapsed = (now - new Date(createdAt).getTime()) / 1000;
  const left = targetSeconds - elapsed;
  const over = left < 0;
  return (
    <span className={clsx("num inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1 text-sm font-bold", over ? "bg-danger text-white" : left < 60 ? "bg-warn-soft text-warn" : "bg-bg-soft text-fg-soft")} title={t("ops.sla", { time: clock(targetSeconds) })}>
      {over ? <span className="pulse relative size-2 rounded-full bg-white text-white" aria-hidden /> : <Clock className="size-3.5" aria-hidden />}{over ? t("ops.slaOver", { time: clock(-left) }) : clock(left)}
    </span>
  );
}

export function IncidentPanel({ id, onClose }: { id: number; onClose?: () => void }) {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const toast = useToast();
  const base = `/api/v1/operator/incidents/${id}`;
  const q = useQuery({ queryKey: ["op-incident", id], queryFn: () => api.get<IncidentDetail>(base) });
  const [cat, setCat] = useState<Category | null>(null);
  const [prio, setPrio] = useState<Priority | null>(null);
  const [note, setNote] = useState("");
  const [text, setText] = useState("");
  const [reject, setReject] = useState(false);
  const [reason, setReason] = useState("");

  const refresh = () => { void qc.invalidateQueries({ queryKey: ["op-incident", id] }); void qc.invalidateQueries({ queryKey: ["queue"] }); void qc.invalidateQueries({ queryKey: ["op-summary"] }); void qc.invalidateQueries({ queryKey: ["op-map"] }); };
  const fail = (e: unknown) => { const c = e instanceof ApiError ? e.code : "server"; toast("error", t(`errors.${c}`, { defaultValue: t("common.error") })); refresh(); };
  const act = (path: string, body: unknown = {}, ok?: () => void) => ({ mutationFn: () => api.post(`${base}/${path}`, body), onSuccess: () => { refresh(); ok?.(); }, onError: fail });
  const d = q.data;
  const triage = useMutation(act("triage", { category: cat ?? d?.category, priority: prio ?? d?.suggestedPriority ?? d?.priority, note }, () => setNote("")));
  const offer = useMutation({ mutationFn: (rid: number) => api.post(`${base}/offer`, { responderId: rid }), onSuccess: refresh, onError: fail });
  const unassign = useMutation(act("unassign", { reason: "" }));
  const close = useMutation(act("close"));
  const rej = useMutation(act("reject", { reason }, () => { setReject(false); setReason(""); }));
  const addNote = useMutation(act("note", { note: text }, () => setText("")));

  if (q.isLoading) return <div className="space-y-3 p-5"><Skeleton className="h-12" /><Skeleton className="h-40" /><Skeleton className="h-48" /></div>;
  if (q.isError || !d) return <ErrorBox error={q.error} onRetry={() => void q.refetch()} />;
  const open = !["Resolved", "Closed", "Rejected", "Cancelled"].includes(d.status);

  return (
    <div className="flex h-full flex-col">
      <div className="flex items-start gap-3 border-b border-line p-4">
        <CategoryIcon category={d.category} size="lg" />
        <div className="min-w-0 flex-1">
          <h2 className="truncate text-lg font-bold">{t(`cat.${d.category}`)}</h2>
          <p className="num text-sm text-fg-mute">{d.reference} · {ago(d.createdAt)}</p>
          <div className="mt-2 flex flex-wrap items-center gap-2"><StatusBadge status={d.status} long /><PriorityBadge priority={d.priority} />{d.inDanger && <Badge tone="danger">{t("report.danger")}</Badge>}<SlaTimer createdAt={d.createdAt} targetSeconds={d.ackTargetSeconds} status={d.status} /></div>
        </div>
        {onClose && <button onClick={onClose} className="grid size-9 place-items-center rounded-lg text-fg-mute hover:bg-bg-soft" aria-label={t("common.close")}><X className="size-5" /></button>}
      </div>

      <div className="flex-1 space-y-5 overflow-y-auto p-4 scroll-thin">
        <Card className="space-y-3 p-4">
          <p className="text-[15px] text-fg">{d.description}</p>
          <dl className="grid gap-2.5 text-sm">
            <div className="flex gap-2"><dt className="flex w-24 shrink-0 items-center gap-1.5 text-fg-mute"><UserRound className="size-4" aria-hidden />{t("ops.reporter")}</dt><dd className="font-semibold">{d.reporterName}</dd></div>
            {d.contactPhone && <div className="flex gap-2"><dt className="flex w-24 shrink-0 items-center gap-1.5 text-fg-mute"><Phone className="size-4" aria-hidden />{t("ops.phone")}</dt><dd><a href={telHref(d.contactPhone)} className="num font-semibold text-primary">{phoneDisplay(d.contactPhone)}</a></dd></div>}
            <div className="flex gap-2"><dt className="flex w-24 shrink-0 items-center gap-1.5 text-fg-mute"><MapPin className="size-4" aria-hidden />{t("ops.location")}</dt><dd className="font-semibold">{d.address ?? "—"}{d.lat != null && <a className="ml-2 inline-flex items-center gap-1 text-primary" target="_blank" rel="noreferrer" href={`https://www.openstreetmap.org/?mlat=${d.lat}&mlon=${d.lon}#map=16/${d.lat}/${d.lon}`}><Navigation className="size-3.5" aria-hidden />{t("responder.navigate")}</a>}</dd></div>
          </dl>
        </Card>

        {d.canTriage && (
          <Card className="space-y-4 p-4">
            <h3 className="font-bold">{t("ops.review")}</h3>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label={t("ops.type")}>{(i) => <Select id={i} value={cat ?? d.category} onChange={(e) => setCat(e.target.value as Category)}>{categories.map((c) => <option key={c} value={c}>{t(`cat.${c}`)}</option>)}</Select>}</Field>
              <Field label={t("ops.urgency")} hint={t("ops.suggested", { p: t(`prio.${d.suggestedPriority}`) })}>{(i) => <Select id={i} value={prio ?? (d.status === "Submitted" ? d.suggestedPriority : d.priority)} onChange={(e) => setPrio(e.target.value as Priority)}>{priorities.map((p) => <option key={p} value={p}>{t(`prio.${p}`)}</option>)}</Select>}</Field>
            </div>
            <Field label={t("ops.note")} optional>{(i) => <Textarea id={i} className="min-h-16" value={note} onChange={(e) => setNote(e.target.value)} />}</Field>
            <Button loading={triage.isPending} onClick={() => triage.mutate()}><Check className="size-4" aria-hidden />{t("ops.confirmReview")}</Button>
          </Card>
        )}

        {d.canOffer && (
          <Card className="space-y-3 p-4">
            <h3 className="flex items-center gap-2 font-bold"><Zap className="size-4 text-primary" aria-hidden />{t("ops.suggestHelpers")}</h3>
            {(d.options ?? []).length === 0 ? <p className="text-sm text-fg-mute">{t("ops.noHelpers")}</p> : (
              <ul className="space-y-2">
                {d.options!.map((o, i) => (
                  <li key={o.profileId} className={clsx("flex items-center gap-3 rounded-xl border p-3", i === 0 ? "border-primary bg-primary-soft/50" : "border-line")}>
                    <span className="grid size-10 shrink-0 place-items-center rounded-full bg-card font-bold text-primary">{o.name.slice(0, 1)}</span>
                    <div className="min-w-0 flex-1">
                      <p className="truncate font-semibold">{o.name} <span className="font-normal text-fg-mute">· {t(`unit.${o.unit}`)}</span></p>
                      <p className="flex flex-wrap items-center gap-x-3 gap-y-0.5 text-xs text-fg-mute">
                        {o.matchesCategory && <span className="inline-flex items-center gap-1 font-semibold text-ok"><Check className="size-3" aria-hidden />{t("ops.matchType")}</span>}
                        <span className="inline-flex items-center gap-1"><Ruler className="size-3" aria-hidden />{o.distanceKm != null ? t("ops.distance", { km: digits(o.distanceKm) }) : t("ops.noGps")}</span>
                        {i === 0 && o.distanceKm != null && <span className="font-semibold text-primary">{t("ops.closest")}</span>}
                      </p>
                    </div>
                    <Button size="sm" variant={i === 0 ? "primary" : "outline"} loading={offer.isPending && offer.variables === o.profileId} onClick={() => offer.mutate(o.profileId)}>{t("ops.offer")}</Button>
                  </li>
                ))}
              </ul>
            )}
          </Card>
        )}

        {d.responder && (
          <Card className="flex items-center gap-3 p-4">
            <span className="grid size-11 place-items-center rounded-full bg-primary-soft text-primary"><UserRound className="size-5" aria-hidden /></span>
            <div className="min-w-0 flex-1"><p className="font-bold">{d.responder.name}</p><p className="text-sm text-fg-mute">{t(`unit.${d.responder.unit}`)} · {t(`assign.${d.responder.status}`, { defaultValue: d.responder.status })}</p></div>
            {d.responder.phone && <a href={telHref(d.responder.phone)} className="grid size-10 place-items-center rounded-xl bg-primary-soft text-primary" aria-label={t("common.call")}><Phone className="size-4" /></a>}
          </Card>
        )}
        {d.status === "Triaged" && d.assignment?.status === "Offered" && (
          <Card className="flex items-center justify-between gap-3 p-4"><p className="text-sm font-semibold text-warn">{t("ops.waiting")}</p><Button size="sm" variant="outline" onClick={() => unassign.mutate()} loading={unassign.isPending}>{t("ops.unassign")}</Button></Card>
        )}

        <div className="flex flex-wrap gap-2">
          {d.status === "Resolved" && <Button onClick={() => close.mutate()} loading={close.isPending}>{t("ops.closeIncident")}</Button>}
          {d.responder && d.status !== "OnScene" && open && d.assignment?.status !== "Offered" && <Button variant="outline" onClick={() => unassign.mutate()} loading={unassign.isPending}>{t("ops.unassign")}</Button>}
          {(d.status === "Submitted" || d.status === "Triaged") && <Button variant="ghost" className="text-danger" onClick={() => setReject(true)}>{t("ops.reject")}</Button>}
        </div>

        {open && (
          <div className="flex gap-2">
            <textarea value={text} onChange={(e) => setText(e.target.value)} placeholder={t("ops.notePh")} aria-label={t("ops.addNote")} rows={1} className="min-h-11 flex-1 resize-none rounded-xl border border-line-strong bg-card px-3 py-2.5 text-sm focus:border-primary focus:outline-none focus:ring-4 focus:ring-[var(--ring)]" />
            <Button variant="outline" disabled={!text.trim()} loading={addNote.isPending} onClick={() => addNote.mutate()}>{t("common.add")}</Button>
          </div>
        )}

        <div><h3 className="mb-3 font-bold">{t("ops.timeline")}</h3><Timeline events={d.timeline} /><p className="mt-3 text-xs text-fg-mute">{dateTime(d.createdAt)}</p></div>
      </div>

      <Modal open={reject} onOpenChange={setReject} title={t("ops.rejectTitle")} description={t("ops.rejectHelp")}>
        <div className="space-y-4">
          <Textarea className="min-h-20" aria-label={t("ops.rejectReason")} placeholder={t("ops.rejectReason")} value={reason} onChange={(e) => setReason(e.target.value)} />
          <div className="flex justify-end gap-2"><Button variant="ghost" onClick={() => setReject(false)}>{t("common.cancel")}</Button><Button variant="danger" disabled={!reason.trim()} loading={rej.isPending} onClick={() => rej.mutate()}>{t("ops.reject")}</Button></div>
        </div>
      </Modal>
    </div>
  );
}
