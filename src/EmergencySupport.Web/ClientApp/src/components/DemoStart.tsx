import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Headset, Siren, UserRound, type LucideIcon } from "lucide-react";
import { motion } from "motion/react";
import { api, ApiError } from "../lib/api";
import { useSession, homeFor } from "../lib/session";
import { Button, useToast } from "./ui";
import { loadSession } from "../lib/api";

const roles: { id: "citizen" | "responder" | "operator"; icon: LucideIcon; key: "roleCitizen" | "roleResponder" | "roleOperator"; label: string; labelBn: string }[] = [
  { id: "citizen", icon: UserRound, key: "roleCitizen", label: "Citizen", labelBn: "নাগরিক" },
  { id: "responder", icon: Siren, key: "roleResponder", label: "Responder", labelBn: "রেসপন্ডার" },
  { id: "operator", icon: Headset, key: "roleOperator", label: "Operator", labelBn: "অপারেটর" }
];

export function useStartDemo() {
  const nav = useNavigate();
  const { refresh } = useSession();
  const toast = useToast();
  const { t } = useTranslation();
  const [busy, setBusy] = useState<string | null>(null);
  const start = async (role: string) => {
    setBusy(role);
    try {
      await api.post("/api/v1/demo/start", { role });
      const s = await loadSession();
      await refresh();
      nav(homeFor(s.user?.role), { replace: true });
    } catch (e) {
      const code = e instanceof ApiError ? e.code : "server";
      toast("error", t(`auth.errors.${code}`, { defaultValue: t(`errors.${code}`, { defaultValue: t("common.error") }) }));
    } finally { setBusy(null); }
  };
  return { start, busy };
}

export function DemoCards() {
  const { t, i18n } = useTranslation();
  const { start, busy } = useStartDemo();
  return (
    <div className="grid gap-4 md:grid-cols-3">
      {roles.map((r, i) => (
        <motion.div key={r.id} initial={{ opacity: 0, y: 18 }} whileInView={{ opacity: 1, y: 0 }} viewport={{ once: true, margin: "-40px" }} transition={{ delay: i * 0.08 }}
          className="flex flex-col gap-4 rounded-2xl border border-line bg-card p-5 shadow-card">
          <span className="grid size-12 place-items-center rounded-xl bg-primary-soft text-primary"><r.icon className="size-6" aria-hidden /></span>
          <div className="flex-1">
            <h3 className="text-lg font-bold">{t(`landing.${r.key}.t`)}</h3>
            <p className="mt-1.5 text-[15px] text-fg-mute">{t(`landing.${r.key}.d`)}</p>
          </div>
          <Button variant={r.id === "citizen" ? "primary" : "outline"} loading={busy === r.id} disabled={!!busy} onClick={() => void start(r.id)}>
            {t("landing.startAs", { role: i18n.language === "bn" ? r.labelBn : r.label })}
          </Button>
        </motion.div>
      ))}
    </div>
  );
}
