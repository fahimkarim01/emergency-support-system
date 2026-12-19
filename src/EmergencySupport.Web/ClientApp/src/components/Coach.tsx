import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { AnimatePresence, motion } from "motion/react";
import { Lightbulb, X } from "lucide-react";
import { Button } from "./ui";

export function CoachMarks({ role }: { role: "citizen" | "operator" | "responder" }) {
  const { t } = useTranslation();
  const key = `ess.coach.${role}`;
  const [i, setI] = useState(0);
  const [hidden, setHidden] = useState(true);
  const steps = t(`demo.${role}Coach`, { returnObjects: true }) as string[];
  useEffect(() => { try { setHidden(sessionStorage.getItem(key) === "1"); } catch { setHidden(false); } }, [key]);
  const close = () => { setHidden(true); try { sessionStorage.setItem(key, "1"); } catch { } };
  if (hidden) return null;
  return (
    <AnimatePresence>
      <motion.aside initial={{ opacity: 0, y: -10 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0 }} className="flex items-start gap-3 rounded-2xl border border-primary/30 bg-primary-soft p-4" aria-label={t("demo.coachTitle")}>
        <Lightbulb className="mt-0.5 size-5 shrink-0 text-primary" aria-hidden />
        <div className="min-w-0 flex-1">
          <p className="text-xs font-bold uppercase tracking-wide text-primary">{t("demo.coachTitle")} · {i + 1}/{steps.length}</p>
          <p className="mt-1 font-medium text-fg">{steps[i]}</p>
          <div className="mt-3 flex gap-2">
            {i < steps.length - 1 ? <Button size="sm" onClick={() => setI(i + 1)}>{t("common.next")}</Button> : <Button size="sm" onClick={close}>{t("common.done")}</Button>}
            <Button size="sm" variant="ghost" onClick={close}>{t("demo.coachSkip")}</Button>
          </div>
        </div>
        <button onClick={close} className="grid size-8 place-items-center rounded-lg text-fg-mute hover:bg-card" aria-label={t("common.close")}><X className="size-4" /></button>
      </motion.aside>
    </AnimatePresence>
  );
}
