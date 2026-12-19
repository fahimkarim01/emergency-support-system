import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { AnimatePresence, motion } from "motion/react";
import clsx from "clsx";
import { ArrowLeft, CheckCircle2, LocateFixed, Loader2, TriangleAlert } from "lucide-react";
import { Button, Card, Field, Input, Select, Textarea, useToast, useTitle } from "../../components/ui";
import { CategoryIcon, categories } from "../../components/domain";
import { MapView } from "../../components/MapView";
import { api, ApiError } from "../../lib/api";
import { useSession } from "../../lib/session";
import { digits, isBdMobile, localName } from "../../lib/format";
import type { Category, Division } from "../../lib/types";

export default function Report() {
  const { t } = useTranslation();
  const nav = useNavigate();
  const qc = useQueryClient();
  const toast = useToast();
  const { session } = useSession();
  useTitle(t("report.title"));
  const locs = useQuery({ queryKey: ["locations"], queryFn: () => api.get<Division[]>("/api/v1/meta/locations"), staleTime: Infinity });

  const [step, setStep] = useState(0);
  const [category, setCategory] = useState<Category | null>(null);
  const [danger, setDanger] = useState(false);
  const [gps, setGps] = useState<{ lat: number; lon: number } | null>(null);
  const [gpsState, setGpsState] = useState<"idle" | "busy" | "ok" | "fail">("idle");
  const [division, setDivision] = useState("");
  const [district, setDistrict] = useState("");
  const [area, setArea] = useState("");
  const [landmark, setLandmark] = useState("");
  const [description, setDescription] = useState("");
  const [phone, setPhone] = useState(session?.user?.phone ?? "");
  const [busy, setBusy] = useState(false);
  const [sent, setSent] = useState<{ id: number; reference: string } | null>(null);
  const [tried, setTried] = useState(false);

  const div = locs.data?.find((d) => d.id === division);
  const dist = div?.districts.find((d) => d.id === district);
  const locOk = !!gps || area.trim().length > 1;
  const descOk = description.trim().length >= 10;
  const phoneOk = isBdMobile(phone);
  const dir = (n: number) => ({ initial: { opacity: 0, x: n * 28 }, animate: { opacity: 1, x: 0 }, exit: { opacity: 0, x: n * -28 }, transition: { duration: 0.2 } });

  const locate = () => {
    if (!navigator.geolocation) { setGpsState("fail"); return; }
    setGpsState("busy");
    navigator.geolocation.getCurrentPosition(
      (p) => { setGps({ lat: +p.coords.latitude.toFixed(6), lon: +p.coords.longitude.toFixed(6) }); setGpsState("ok"); },
      () => setGpsState("fail"),
      { enableHighAccuracy: true, timeout: 12000, maximumAge: 30000 }
    );
  };

  const submit = async () => {
    setTried(true);
    if (!descOk || !phoneOk || !category) return;
    setBusy(true);
    const address = [area.trim(), landmark.trim() ? `(${landmark.trim()})` : "", dist ? dist.en : ""].filter(Boolean).join(" ");
    try {
      const r = await api.post<{ id: number; reference: string }>("/api/v1/incidents", {
        category, inDanger: danger, description: description.trim(), addressText: address || null, division: div?.en ?? null, district: dist?.en ?? null,
        latitude: gps?.lat ?? dist?.lat ?? null, longitude: gps?.lon ?? dist?.lon ?? null, contactPhone: phone.replace(/[\s-]/g, "")
      });
      void qc.invalidateQueries({ queryKey: ["my-incidents"] });
      setSent(r);
    } catch (e) {
      const c = e instanceof ApiError ? e.code : "server";
      toast("error", t(`errors.${c}`, { defaultValue: (e as Error).message || t("common.error") }));
    } finally { setBusy(false); }
  };

  if (sent) {
    return (
      <motion.div initial={{ opacity: 0, scale: 0.96 }} animate={{ opacity: 1, scale: 1 }} className="mx-auto max-w-md space-y-5 py-10 text-center">
        <motion.span initial={{ scale: 0 }} animate={{ scale: 1 }} transition={{ type: "spring", delay: 0.1 }} className="mx-auto grid size-20 place-items-center rounded-full bg-ok-soft text-ok"><CheckCircle2 className="size-10" /></motion.span>
        <h1 className="text-3xl font-black">{t("report.sentTitle")}</h1>
        <p className="text-fg-soft">{t("report.sentSub", { code: sent.reference })}</p>
        <Button size="lg" className="w-full" onClick={() => nav(`/app/requests/${sent.id}`, { replace: true })}>{t("report.track")}</Button>
        <a href="tel:999" className="block text-sm font-semibold text-danger">{t("citizen.callFirst")}</a>
      </motion.div>
    );
  }

  const canNext = step === 0 ? !!category : step === 1 ? locOk : true;
  return (
    <div className="mx-auto max-w-2xl space-y-6 pb-24">
      <div className="flex items-center gap-3">
        {step > 0 ? <button onClick={() => setStep(step - 1)} className="grid size-10 place-items-center rounded-full bg-bg-soft hover:bg-line" aria-label={t("common.back")}><ArrowLeft className="size-5" /></button> : <span className="size-10" />}
        <div className="flex-1"><h1 className="text-xl font-bold">{[t("report.s1"), t("report.s2"), t("report.s3")][step]}</h1><p className="text-sm text-fg-mute">{t("report.step", { n: digits(step + 1), total: digits(3) })}</p></div>
      </div>
      <div className="flex gap-1.5" aria-hidden>{[0, 1, 2].map((n) => <span key={n} className={clsx("h-1.5 flex-1 rounded-full transition-colors", n <= step ? "bg-primary" : "bg-line")} />)}</div>

      <AnimatePresence mode="wait" initial={false}>
        {step === 0 && (
          <motion.div key="s0" {...dir(1)} className="space-y-4">
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3" role="radiogroup" aria-label={t("report.s1")}>
              {categories.map((c) => (
                <button key={c} role="radio" aria-checked={category === c} onClick={() => setCategory(c)}
                  className={clsx("flex flex-col items-start gap-3 rounded-2xl border-2 bg-card p-4 text-left transition-all active:scale-[0.97]", category === c ? "border-primary shadow-card ring-4 ring-[var(--ring)]" : "border-line hover:border-line-strong")}>
                  <CategoryIcon category={c} size="lg" />
                  <span className="font-semibold leading-snug">{t(`cat.${c}`)}</span>
                </button>
              ))}
            </div>
            <label className={clsx("flex cursor-pointer items-start gap-3 rounded-2xl border-2 p-4 transition-colors", danger ? "border-danger bg-danger-soft" : "border-line bg-card")}>
              <input type="checkbox" className="mt-1 size-5 accent-[var(--danger)]" checked={danger} onChange={(e) => setDanger(e.target.checked)} />
              <span><span className="flex items-center gap-2 font-bold"><TriangleAlert className="size-4 text-danger" aria-hidden />{t("report.danger")}</span><span className="text-sm text-fg-mute">{t("report.dangerSub")}</span></span>
            </label>
          </motion.div>
        )}

        {step === 1 && (
          <motion.div key="s1" {...dir(1)} className="space-y-5">
            <Button variant={gpsState === "ok" ? "soft" : "primary"} size="lg" className="w-full" onClick={locate} disabled={gpsState === "busy"}>
              {gpsState === "busy" ? <Loader2 className="size-5 animate-spin" /> : gpsState === "ok" ? <CheckCircle2 className="size-5" /> : <LocateFixed className="size-5" />}
              {gpsState === "busy" ? t("report.gpsBusy") : gpsState === "ok" ? t("report.gpsDone") : t("report.useGps")}
            </Button>
            {gpsState === "fail" && <p role="alert" className="rounded-xl bg-warn-soft px-4 py-3 text-sm font-medium text-warn">{t("report.gpsFail")}</p>}
            {gps && (
              <div className="space-y-2">
                <MapView label={t("report.mapTitle")} center={[gps.lat, gps.lon]} zoom={16} draggablePin={gps} onPick={(lat, lon) => setGps({ lat: +lat.toFixed(6), lon: +lon.toFixed(6) })} className="h-56 rounded-2xl border border-line" />
                <p className="text-sm text-fg-mute">{t("report.mapHint")}</p>
              </div>
            )}
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={t("report.division")} optional>{(id) => <Select id={id} value={division} onChange={(e) => { setDivision(e.target.value); setDistrict(""); }}><option value="">{t("report.pickDivision")}</option>{locs.data?.map((d) => <option key={d.id} value={d.id}>{localName(d)}</option>)}</Select>}</Field>
              <Field label={t("report.district")} optional>{(id) => <Select id={id} value={district} onChange={(e) => setDistrict(e.target.value)} disabled={!div}><option value="">{t("report.pickDistrict")}</option>{div?.districts.map((d) => <option key={d.id} value={d.id}>{localName(d)}</option>)}</Select>}</Field>
            </div>
            <Field label={t("report.area")} error={tried && !locOk ? t("report.needLocation") : null}>{(id, d) => <Input id={id} value={area} onChange={(e) => setArea(e.target.value)} placeholder={t("report.areaPh")} aria-describedby={d} aria-invalid={tried && !locOk} />}</Field>
            <Field label={t("report.landmark")} optional>{(id) => <Input id={id} value={landmark} onChange={(e) => setLandmark(e.target.value)} placeholder={t("report.landmarkPh")} />}</Field>
          </motion.div>
        )}

        {step === 2 && (
          <motion.div key="s2" {...dir(1)} className="space-y-5">
            <Card className="flex items-center gap-3 p-4">
              {category && <CategoryIcon category={category} />}
              <div className="min-w-0 flex-1"><p className="font-bold">{category && t(`cat.${category}`)}</p><p className="truncate text-sm text-fg-mute">{gps ? t("report.gpsDone") : area}{dist ? ` · ${localName(dist)}` : ""}</p></div>
              {danger && <span className="rounded-full bg-danger px-2.5 py-0.5 text-xs font-bold text-white">{t("prio.Critical")}</span>}
            </Card>
            <Field label={t("report.describe")} error={tried && !descOk ? t("report.minChars") : null}>{(id, d) => <Textarea id={id} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t("report.describePh")} maxLength={2000} aria-describedby={d} aria-invalid={tried && !descOk} />}</Field>
            <Field label={t("report.phone")} hint={t("report.phoneSub")} error={tried && !phoneOk ? t("auth.invalidPhone") : null}>{(id, d) => <Input id={id} type="tel" inputMode="tel" autoComplete="tel" value={phone} onChange={(e) => setPhone(e.target.value)} aria-describedby={d} aria-invalid={tried && !phoneOk} />}</Field>
          </motion.div>
        )}
      </AnimatePresence>

      <div className="sticky bottom-20 lg:bottom-4">
        {step < 2 ? (
          <Button size="xl" className="w-full" disabled={!canNext} onClick={() => setStep(step + 1)}>{t("common.next")}</Button>
        ) : (
          <Button size="xl" variant="danger" className="w-full" loading={busy} onClick={() => void submit()}>{busy ? t("report.submitting") : t("report.submit")}</Button>
        )}
      </div>
    </div>
  );
}
