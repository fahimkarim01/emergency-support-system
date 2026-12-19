import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { motion } from "motion/react";
import { Phone } from "lucide-react";
import { api } from "../lib/api";
import { digits, telHref } from "../lib/format";
import type { EmergencyNumber } from "../lib/types";
import { Skeleton } from "./ui";

export function Numbers({ compact }: { compact?: boolean }) {
  const { t } = useTranslation();
  const q = useQuery({ queryKey: ["numbers"], queryFn: () => api.get<EmergencyNumber[]>("/api/v1/meta/numbers"), staleTime: Infinity });
  return (
    <section aria-labelledby="numbers-h" className="space-y-5">
      {!compact && (
        <div className="max-w-2xl">
          <h2 id="numbers-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.numbersTitle")}</h2>
          <p className="mt-2 text-fg-mute">{t("landing.numbersSub")}</p>
        </div>
      )}
      <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {q.isLoading && Array.from({ length: 6 }, (_, i) => <li key={i}><Skeleton className="h-28" /></li>)}
        {q.data?.map((n, i) => (
          <motion.li key={n.number} initial={{ opacity: 0, y: 14 }} whileInView={{ opacity: 1, y: 0 }} viewport={{ once: true, margin: "-40px" }} transition={{ delay: (i % 3) * 0.06 }}>
            <a href={telHref(n.number)} className="group flex h-full items-center gap-4 rounded-2xl border border-line bg-card p-4 shadow-card transition-all hover:-translate-y-0.5 hover:border-primary">
              <span className={`num grid h-14 min-w-20 place-items-center rounded-xl px-3 text-2xl font-black ${n.number === "999" ? "bg-danger text-white" : "bg-primary-soft text-primary"}`}>{digits(n.number)}</span>
              <span className="min-w-0 flex-1">
                <span className="block font-bold leading-snug">{t(`numbers.${n.key}.n`)}</span>
                <span className="mt-0.5 block text-sm leading-snug text-fg-mute">{t(`numbers.${n.key}.d`)}</span>
              </span>
              <span className="grid size-10 shrink-0 place-items-center rounded-full bg-bg-soft text-fg-soft transition-colors group-hover:bg-primary group-hover:text-primary-fg" aria-hidden><Phone className="size-4" /></span>
              <span className="sr-only">{t("common.callNow", { number: digits(n.number) })}</span>
            </a>
          </motion.li>
        ))}
      </ul>
      <p className="text-xs text-fg-mute">{t("numbers.note")}</p>
    </section>
  );
}
