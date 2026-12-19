import { useEffect, useRef, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { motion, AnimatePresence } from "motion/react";
import { MapPin, Navigation, Phone, Radio, Power } from "lucide-react";
import { Button, Card, Empty, ErrorBox, Modal, Skeleton, Textarea, useToast, useTitle } from "../../components/ui";
import { CategoryIcon, PriorityBadge, categoryMeta } from "../../components/domain";
import { CoachMarks } from "../../components/Coach";
import { MapView } from "../../components/MapView";
import { api, ApiError } from "../../lib/api";
import { useSession } from "../../lib/session";
import { ago, digits, phoneDisplay, telHref } from "../../lib/format";
import type { JobBrief, ResponderHome } from "../../lib/types";

function Job({ job, children, current }: { job: JobBrief; children: React.ReactNode; current?: boolean }) {
  const { t } = useTranslation();
  const hasLoc = job.lat != null && job.lon != null;
  return (
    <motion.div layout initial={{ opacity: 0, y: 14 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, scale: 0.96 }}>
      <Card className={`overflow-hidden ${job.priority === "Critical" ? "border-danger" : ""}`}>
        {job.priority === "Critical" && <div className="bg-danger px-5 py-1.5 text-center text-xs font-bold uppercase tracking-wider text-white">{t("prio.Critical")}</div>}
        <div className="space-y-4 p-5">
          <div className="flex items-start gap-3">
            <CategoryIcon category={job.category} size="lg" />
            <div className="min-w-0 flex-1">
              <p className="text-xl font-bold">{t(`cat.${job.category}`)}</p>
              <p className="num text-sm text-fg-mute">{job.reference} · {ago(current ? job.createdAt : job.offeredAt)}</p>
            </div>
            <PriorityBadge priority={job.priority} />
          </div>
          {job.address && <p className="flex items-start gap-2 text-fg-soft"><MapPin className="mt-1 size-4 shrink-0 text-fg-mute" aria-hidden />{job.address}</p>}
          <p className="rounded-xl bg-bg-soft px-4 py-3 text-[15px] text-fg-soft">{job.description}</p>
          {hasLoc && current && <MapView label={t("track.where")} center={[job.lat!, job.lon!]} zoom={15} markers={[{ id: "j", lat: job.lat!, lon: job.lon!, kind: "pin", color: categoryMeta[job.category].color, label: "!" }]} className="h-44 rounded-xl border border-line" />}
          <div className="flex flex-wrap gap-2">
            <a href={telHref(job.phone)} className="inline-flex h-11 flex-1 items-center justify-center gap-2 rounded-xl border border-line-strong bg-card px-3 text-sm font-semibold hover:bg-bg-soft"><Phone className="size-4" aria-hidden /><span className="num">{job.reporter} · {phoneDisplay(job.phone)}</span></a>
            {hasLoc && <a href={`https://www.openstreetmap.org/directions?to=${job.lat}%2C${job.lon}`} target="_blank" rel="noreferrer" className="inline-flex h-11 items-center justify-center gap-2 rounded-xl border border-line-strong bg-card px-4 text-sm font-semibold hover:bg-bg-soft"><Navigation className="size-4" aria-hidden />{t("responder.navigate")}</a>}
          </div>
          {children}
        </div>
      </Card>
    </motion.div>
  );
}

export default function ResponderHomePage() {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const toast = useToast();
  const { session } = useSession();
  const user = session!.user!;
  const [declining, setDeclining] = useState<JobBrief | null>(null);
  const [reason, setReason] = useState("");
  const [sharing, setSharing] = useState(false);
  const watch = useRef<number | null>(null);
  const lastSent = useRef(0);
  useTitle(t("nav.jobs"));

  const q = useQuery({ queryKey: ["responder-home"], queryFn: () => api.get<ResponderHome>("/api/v1/responder/home"), refetchInterval: 20_000 });
  const done = () => void qc.invalidateQueries({ queryKey: ["responder-home"] });
  const fail = (e: unknown) => { const c = e instanceof ApiError ? e.code : "server"; toast("error", t(`errors.${c}`, { defaultValue: t("common.error") })); done(); };
  const respond = useMutation({ mutationFn: (v: { id: number; accept: boolean; reason?: string }) => api.post(`/api/v1/responder/assignments/${v.id}/respond`, { accept: v.accept, reason: v.reason }), onSuccess: () => { setDeclining(null); setReason(""); done(); }, onError: fail });
  const advance = useMutation({ mutationFn: (id: number) => api.post(`/api/v1/responder/assignments/${id}/advance`, {}), onSuccess: done, onError: fail });
  const duty = useMutation({ mutationFn: (value: string) => api.post("/api/v1/responder/availability", { value }), onSuccess: done, onError: fail });

  useEffect(() => {
    if (!sharing) { if (watch.current != null) navigator.geolocation.clearWatch(watch.current); watch.current = null; return; }
    if (!navigator.geolocation) { setSharing(false); return; }
    watch.current = navigator.geolocation.watchPosition(
      (p) => { const now = Date.now(); if (now - lastSent.current < 15000) return; lastSent.current = now; void api.post("/api/v1/responder/location", { lat: p.coords.latitude, lon: p.coords.longitude }).catch(() => {}); },
      () => { toast("error", t("responder.locationFail")); setSharing(false); }, { enableHighAccuracy: true, maximumAge: 10000 }
    );
    return () => { if (watch.current != null) navigator.geolocation.clearWatch(watch.current); };
  }, [sharing]);

  if (q.isLoading) return <div className="space-y-4"><Skeleton className="h-24" /><Skeleton className="h-72" /></div>;
  if (q.isError) return q.error instanceof ApiError && q.error.code === "no_profile" ? <Card><Empty title={t("responder.noProfile")} /></Card> : <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card>;
  const h = q.data!;
  const on = h.availability !== "OffDuty";
  const busyNow = h.availability === "Busy";
  const nextLabel = h.current ? t(`responder.advance.${h.current.status}`, { defaultValue: "" }) : "";

  return (
    <div className="space-y-5">
      {user.demo && <CoachMarks role="responder" />}
      <Card className="flex items-center gap-4 p-4">
        <span className={`grid size-12 shrink-0 place-items-center rounded-full ${on ? "bg-ok-soft text-ok" : "bg-bg-soft text-fg-mute"}`}><Power className="size-6" aria-hidden /></span>
        <div className="min-w-0 flex-1"><p className="truncate font-bold">{t("responder.greeting", { name: h.name.split(" ")[0] })}</p><p className="text-sm text-fg-mute">{t(`unit.${h.unit}`)} · {t(`avail.${h.availability}`)} · {t("responder.completed", { n: digits(h.completed) })}</p></div>
        <Button variant={on ? "outline" : "primary"} size="sm" disabled={busyNow} loading={duty.isPending} onClick={() => duty.mutate(on ? "OffDuty" : "Available")}>{on ? t("responder.goOff") : t("responder.goOn")}</Button>
      </Card>

      <button onClick={() => setSharing(!sharing)} className={`flex w-full items-center gap-3 rounded-2xl border px-4 py-3 text-left transition-colors ${sharing ? "border-primary bg-primary-soft text-primary" : "border-line bg-card text-fg-soft"}`} aria-pressed={sharing}>
        <Radio className={`size-5 ${sharing ? "animate-pulse" : ""}`} aria-hidden /><span className="flex-1 text-sm font-semibold">{sharing ? t("responder.locationOn") : t("responder.location")}</span>
        <span className={`h-6 w-11 rounded-full p-0.5 transition-colors ${sharing ? "bg-primary" : "bg-line-strong"}`}><span className={`block size-5 rounded-full bg-white transition-transform ${sharing ? "translate-x-5" : ""}`} /></span>
      </button>

      <AnimatePresence mode="popLayout">
        {h.offers.length > 0 && <motion.h2 layout key="oh" id="coach-offer" className="pt-1 text-lg font-bold">{t("responder.offers")}</motion.h2>}
        {h.offers.map((o) => (
          <Job key={o.assignmentId} job={o}>
            <div className="grid grid-cols-[1fr_auto] gap-2">
              <Button size="xl" loading={respond.isPending && respond.variables?.id === o.assignmentId && respond.variables.accept} onClick={() => respond.mutate({ id: o.assignmentId, accept: true })}>{t("responder.accept")}</Button>
              <Button size="xl" variant="outline" onClick={() => setDeclining(o)}>{t("responder.decline")}</Button>
            </div>
          </Job>
        ))}
        {h.current && (
          <motion.div layout key="cur" className="space-y-3 pt-1">
            <h2 className="text-lg font-bold">{t("responder.current")}</h2>
            <Job job={h.current} current>
              {nextLabel && <Button size="xl" className="w-full" loading={advance.isPending} onClick={() => advance.mutate(h.current!.assignmentId)}>{nextLabel}</Button>}
            </Job>
          </motion.div>
        )}
      </AnimatePresence>

      {h.offers.length === 0 && !h.current && <Card><Empty icon={<Radio className="size-7" />} title={t("responder.none")} sub={on ? t("responder.noneSub") : t("responder.goOn")} /></Card>}

      <Modal open={!!declining} onOpenChange={(o) => !o && setDeclining(null)} title={t("responder.declineTitle")}>
        <div className="space-y-4">
          <Textarea className="min-h-20" aria-label={t("responder.declineReason")} placeholder={t("responder.declineReason")} value={reason} onChange={(e) => setReason(e.target.value)} />
          <div className="flex justify-end gap-2"><Button variant="ghost" onClick={() => setDeclining(null)}>{t("common.cancel")}</Button><Button variant="danger" loading={respond.isPending} onClick={() => declining && respond.mutate({ id: declining.assignmentId, accept: false, reason })}>{t("responder.decline")}</Button></div>
        </div>
      </Modal>
    </div>
  );
}
