import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { ArrowLeft, Phone, Share2, Star, UserRound } from "lucide-react";
import clsx from "clsx";
import { Button, Card, Empty, ErrorBox, Modal, Skeleton, Textarea, useToast, useTitle } from "../../components/ui";
import { CategoryIcon, StatusBadge, categoryMeta } from "../../components/domain";
import { Stepper, Timeline } from "../../components/IncidentBits";
import { MapView, type Line, type Marker } from "../../components/MapView";
import { api, ApiError } from "../../lib/api";
import { ago, dateTime, digits, distanceKm, etaMinutes, fmt, phoneDisplay, telHref } from "../../lib/format";
import type { IncidentDetail } from "../../lib/types";

export default function Track() {
  const { id } = useParams();
  const { t } = useTranslation();
  const qc = useQueryClient();
  const toast = useToast();
  const [cancelOpen, setCancelOpen] = useState(false);
  const [reason, setReason] = useState("");
  const [rating, setRating] = useState(0);
  const [comment, setComment] = useState("");
  const q = useQuery({ queryKey: ["incident", id], queryFn: () => api.get<IncidentDetail>(`/api/v1/incidents/${id}`), refetchInterval: 20_000 });
  const d = q.data;
  useTitle(d ? d.reference : t("track.title"));

  const fail = (e: unknown) => { const c = e instanceof ApiError ? e.code : "server"; toast("error", t(`errors.${c}`, { defaultValue: t("common.error") })); void qc.invalidateQueries({ queryKey: ["incident", id] }); };
  const cancel = useMutation({ mutationFn: () => api.post(`/api/v1/incidents/${id}/cancel`, { reason }), onSuccess: () => { setCancelOpen(false); void qc.invalidateQueries(); }, onError: fail });
  const rate = useMutation({ mutationFn: () => api.post(`/api/v1/incidents/${id}/feedback`, { rating, comment }), onSuccess: () => { toast("ok", t("track.thanks")); void qc.invalidateQueries(); }, onError: fail });

  if (q.isLoading) return <div className="space-y-4"><Skeleton className="h-10 w-48" /><Skeleton className="h-64" /><Skeleton className="h-40" /></div>;
  if (q.isError || !d) return <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card>;

  const markers: Marker[] = [];
  if (d.lat != null && d.lon != null) markers.push({ id: "me", lat: d.lat, lon: d.lon, kind: "pin", color: categoryMeta[d.category].color, label: "!", title: t(`cat.${d.category}`) });
  if (d.responder?.lat != null && d.responder.lon != null) markers.push({ id: "helper", lat: d.responder.lat, lon: d.responder.lon, kind: "dot", color: "#0b6b57", title: d.responder.name });
  const lines: Line[] = [];
  let away: { km: number; mins: number } | null = null;
  if (d.lat != null && d.lon != null && d.responder?.lat != null && d.responder.lon != null && ["Dispatched", "EnRoute"].includes(d.status)) {
    lines.push({ id: "route", from: [d.responder.lat, d.responder.lon], to: [d.lat, d.lon], color: "#0b6b57" });
    const km = distanceKm(d.responder.lat, d.responder.lon, d.lat, d.lon);
    away = { km, mins: etaMinutes(km) };
  }
  const open = !["Resolved", "Closed", "Rejected", "Cancelled"].includes(d.status);

  const share = async () => {
    const text = t("track.shareText", { code: d.reference, status: t(`status.${d.status}`) });
    try { if (navigator.share) await navigator.share({ text }); else { await navigator.clipboard.writeText(text); toast("ok", t("common.copied")); } } catch { }
  };

  return (
    <div className="space-y-5">
      <div className="flex items-center gap-3">
        <Link to="/app/requests" className="grid size-10 place-items-center rounded-full bg-bg-soft hover:bg-line" aria-label={t("common.back")}><ArrowLeft className="size-5" /></Link>
        <div className="min-w-0 flex-1"><h1 className="truncate text-xl font-bold">{t(`cat.${d.category}`)}</h1><p className="num text-sm text-fg-mute">{t("track.code", { code: d.reference })} · {t("track.arrivedAt", { when: ago(d.createdAt) })}</p></div>
        <Button variant="ghost" size="sm" onClick={() => void share()} aria-label={t("track.share")}><Share2 className="size-4" /></Button>
      </div>

      <Card className="space-y-4 p-5">
        <div className="flex items-center justify-between gap-3"><p className="text-xl font-bold">{t(`status.${d.status}`)}</p><StatusBadge status={d.status} /></div>
        {open && <Stepper status={d.status} />}
        {away && <p className="num flex items-center gap-2 rounded-xl bg-primary-soft px-3 py-2 text-sm font-semibold text-primary"><span className="size-2 animate-pulse rounded-full bg-primary" aria-hidden />{t("track.away", { km: fmt(away.km, 1) })} · {t("track.eta", { n: fmt(away.mins) })}</p>}
        {open && d.status === "Submitted" && <p className="text-sm text-fg-mute">{t("track.helperWaitSub")}</p>}
      </Card>

      {markers.length > 0 && <MapView label={t("track.where")} center={[markers[0].lat, markers[0].lon]} zoom={15} markers={markers} lines={lines} fit className="h-64 rounded-2xl border border-line" />}

      <Card className="p-5">
        <h2 className="mb-3 text-sm font-bold uppercase tracking-wide text-fg-mute">{t("track.helper")}</h2>
        {d.responder ? (
          <div className="flex items-center gap-4">
            <span className="grid size-14 place-items-center rounded-full bg-primary-soft text-primary"><UserRound className="size-7" aria-hidden /></span>
            <div className="min-w-0 flex-1"><p className="text-lg font-bold">{d.responder.name}</p><p className="text-sm text-fg-mute">{t(`unit.${d.responder.unit}`)}{d.responder.seenAt ? ` · ${ago(d.responder.seenAt)}` : ""}</p></div>
            {d.responder.phone && <a href={telHref(d.responder.phone)} className="inline-flex h-12 items-center gap-2 rounded-xl bg-primary px-4 font-semibold text-primary-fg"><Phone className="size-4" aria-hidden /><span className="hidden sm:inline">{t("track.callHelper")}</span><span className="num sm:hidden">{phoneDisplay(d.responder.phone)}</span></a>}
          </div>
        ) : open ? <Empty title={t("track.helperWait")} sub={t("track.helperWaitSub")} /> : <p className="text-fg-mute">{d.status === "Cancelled" ? t("track.cancelled") : t("track.done")}</p>}
      </Card>

      {d.canFeedback && (
        <Card className="space-y-4 p-5">
          <div><h2 className="text-lg font-bold">{t("track.rateTitle")}</h2><p className="text-sm text-fg-mute">{t("track.rateSub")}</p></div>
          <div className="flex gap-1.5" role="radiogroup" aria-label={t("track.rateTitle")}>
            {[1, 2, 3, 4, 5].map((n) => (
              <button key={n} role="radio" aria-checked={rating === n} aria-label={digits(n)} onClick={() => setRating(n)} className="grid size-12 place-items-center rounded-xl hover:bg-bg-soft"><Star className={clsx("size-8 transition-colors", n <= rating ? "fill-warn text-warn" : "text-line-strong")} /></button>
            ))}
          </div>
          <Textarea className="min-h-20" placeholder={t("track.rateComment")} value={comment} onChange={(e) => setComment(e.target.value)} maxLength={500} aria-label={t("track.rateComment")} />
          <Button disabled={!rating} loading={rate.isPending} onClick={() => rate.mutate()}>{t("track.rateSend")}</Button>
        </Card>
      )}
      {d.feedback && <Card className="flex items-center gap-3 p-4"><div className="flex">{[1, 2, 3, 4, 5].map((n) => <Star key={n} className={clsx("size-5", n <= d.feedback!.rating ? "fill-warn text-warn" : "text-line-strong")} />)}</div><p className="text-sm text-fg-mute">{t("track.thanks")}</p></Card>}

      <Card className="space-y-3 p-5">
        <h2 className="text-sm font-bold uppercase tracking-wide text-fg-mute">{t("track.details")}</h2>
        <p className="whitespace-pre-wrap text-fg-soft">{d.description}</p>
        {(d.address || d.district) && <p className="text-sm text-fg-mute"><span className="font-semibold text-fg-soft">{t("track.where")}: </span>{d.address}</p>}
        <p className="text-xs text-fg-mute">{dateTime(d.createdAt)}</p>
      </Card>

      <Card className="p-5"><h2 className="mb-4 text-lg font-bold">{t("track.timeline")}</h2><Timeline events={d.timeline} /></Card>

      {d.canCancel && <Button variant="outline" className="w-full text-danger" onClick={() => setCancelOpen(true)}>{t("track.cancel")}</Button>}
      {open && !d.canCancel && <p className="text-center text-sm text-fg-mute">{t("track.callOperator")}</p>}

      <Modal open={cancelOpen} onOpenChange={setCancelOpen} title={t("track.cancelTitle")} description={t("track.cancelSub")}>
        <div className="space-y-4">
          <Textarea className="min-h-20" placeholder={t("track.cancelReason")} aria-label={t("track.cancelReason")} value={reason} onChange={(e) => setReason(e.target.value)} />
          <div className="flex justify-end gap-2"><Button variant="ghost" onClick={() => setCancelOpen(false)}>{t("track.keep")}</Button><Button variant="danger" loading={cancel.isPending} onClick={() => cancel.mutate()}>{t("track.cancelConfirm")}</Button></div>
        </div>
      </Modal>
    </div>
  );
}
