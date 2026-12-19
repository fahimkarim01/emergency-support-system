import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { AnimatePresence, motion } from "motion/react";
import { HandHeart, ListChecks, MapPinned, PhoneCall, type LucideIcon } from "lucide-react";
import { Modal, Button } from "./ui";

const icons: LucideIcon[] = [HandHeart, ListChecks, MapPinned, PhoneCall];
const KEY = "ess.tour";

export const openTour = () => window.dispatchEvent(new Event("ess:tour"));

export function Tour({ autoOpen }: { autoOpen: boolean }) {
  const { t } = useTranslation();
  const [open, setOpen] = useState(false);
  const [i, setI] = useState(0);
  const [never, setNever] = useState(false);
  const cards = t("tour.cards", { returnObjects: true }) as { t: string; d: string }[];

  useEffect(() => {
    const show = () => { setI(0); setOpen(true); };
    window.addEventListener("ess:tour", show);
    let seen = false;
    try { seen = localStorage.getItem(KEY) === "done"; } catch { }
    const timer = autoOpen && !seen ? window.setTimeout(show, 900) : undefined;
    return () => { window.removeEventListener("ess:tour", show); window.clearTimeout(timer); };
  }, [autoOpen]);

  const finish = () => {
    setOpen(false);
    try { if (never || i === cards.length - 1) localStorage.setItem(KEY, "done"); } catch { }
  };
  const Icon = icons[i];
  const last = i === cards.length - 1;

  return (
    <Modal open={open} onOpenChange={(o) => (o ? setOpen(true) : finish())} title={t("tour.title")} description={t("tour.step", { n: i + 1, total: cards.length })}>
      <div className="min-h-52">
        <AnimatePresence mode="wait">
          <motion.div key={i} initial={{ opacity: 0, x: 24 }} animate={{ opacity: 1, x: 0 }} exit={{ opacity: 0, x: -24 }} transition={{ duration: 0.2 }} className="flex flex-col items-start gap-4 py-3">
            <span className="grid size-14 place-items-center rounded-2xl bg-primary-soft text-primary"><Icon className="size-7" aria-hidden /></span>
            <h3 className="text-xl font-bold">{cards[i].t}</h3>
            <p className="text-[17px] text-fg-soft">{cards[i].d}</p>
          </motion.div>
        </AnimatePresence>
      </div>
      <div className="mt-2 flex items-center justify-center gap-2" aria-hidden>
        {cards.map((_, n) => <span key={n} className={`h-1.5 rounded-full transition-all ${n === i ? "w-6 bg-primary" : "w-1.5 bg-line-strong"}`} />)}
      </div>
      <label className="mt-5 flex cursor-pointer items-center gap-2.5 text-sm text-fg-soft">
        <input type="checkbox" className="size-4 accent-[var(--primary)]" checked={never} onChange={(e) => setNever(e.target.checked)} />
        {t("tour.dontShow")}
      </label>
      <div className="mt-5 flex items-center justify-between gap-3">
        <Button variant="ghost" onClick={finish}>{t("tour.skip")}</Button>
        <div className="flex gap-2">
          {i > 0 && <Button variant="outline" onClick={() => setI(i - 1)}>{t("tour.back")}</Button>}
          <Button onClick={() => (last ? finish() : setI(i + 1))}>{last ? t("tour.start") : t("tour.next")}</Button>
        </div>
      </div>
    </Modal>
  );
}
