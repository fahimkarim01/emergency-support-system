import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { motion } from "motion/react";
import { ChevronRight, ShieldAlert, Phone } from "lucide-react";
import { Card, Empty, ErrorBox, Skeleton, useTitle } from "../../components/ui";
import { CategoryIcon, StatusBadge } from "../../components/domain";
import { Stepper } from "../../components/IncidentBits";
import { Page } from "../../components/Layouts";
import { CoachMarks } from "../../components/Coach";
import { api } from "../../lib/api";
import { useSession } from "../../lib/session";
import { ago, digits } from "../../lib/format";
import type { IncidentListItem, Paged } from "../../lib/types";

const OPEN = ["Submitted", "Triaged", "Dispatched", "EnRoute", "OnScene"];

export default function CitizenHome() {
  const { t } = useTranslation();
  const { session } = useSession();
  const user = session!.user!;
  useTitle(t("nav.home"));
  const q = useQuery({ queryKey: ["my-incidents", "home"], queryFn: () => api.get<Paged<IncidentListItem>>("/api/v1/incidents?view=all&page=1") });
  const items = q.data?.items ?? [];
  const active = items.find((i) => OPEN.includes(i.status));
  const recent = items.filter((i) => i !== active).slice(0, 4);

  return (
    <Page title={t("citizen.greeting", { name: user.name.split(" ")[0] })}>
      {user.demo && <CoachMarks role="citizen" />}
      <motion.div initial={{ opacity: 0, scale: 0.97 }} animate={{ opacity: 1, scale: 1 }}>
        <Link to="/app/report" id="coach-sos" className="group relative flex items-center gap-5 overflow-hidden rounded-3xl bg-danger p-6 text-white shadow-pop transition-transform active:scale-[0.99] sm:p-8">
          <div className="pointer-events-none absolute -right-10 -top-10 size-56 rounded-full bg-white/10" aria-hidden />
          <div className="pointer-events-none absolute -bottom-16 right-10 size-44 rounded-full bg-white/10" aria-hidden />
          <span className="relative grid size-20 shrink-0 place-items-center rounded-full bg-white text-danger sm:size-24"><span className="pulse absolute inset-0 rounded-full text-white/60" /><ShieldAlert className="relative size-10 sm:size-12" aria-hidden /></span>
          <span className="relative">
            <span className="block text-2xl font-black sm:text-3xl">{t("citizen.help")}</span>
            <span className="mt-1 block text-white/85">{t("citizen.helpSub")}</span>
          </span>
          <ChevronRight className="relative ml-auto size-7 shrink-0 transition-transform group-hover:translate-x-1" aria-hidden />
        </Link>
      </motion.div>
      <a href="tel:999" className="flex items-center gap-3 rounded-2xl border border-danger/25 bg-danger-soft px-4 py-3 text-sm font-semibold text-danger"><Phone className="size-4 shrink-0" aria-hidden />{t("citizen.callFirst")}<span className="num ml-auto rounded-lg bg-danger px-2.5 py-1 text-white">{digits(999)}</span></a>

      <section aria-labelledby="active-h" className="space-y-3">
        <h2 id="active-h" className="text-lg font-bold">{t("citizen.active")}</h2>
        {q.isLoading ? <Skeleton className="h-36" /> : q.isError ? <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card> : active ? (
          <Link to={`/app/requests/${active.id}`} className="block">
            <Card className="space-y-4 p-5 transition-colors hover:border-primary">
              <div className="flex items-start gap-3">
                <CategoryIcon category={active.category} />
                <div className="min-w-0 flex-1"><p className="font-bold">{t(`cat.${active.category}`)}</p><p className="num text-sm text-fg-mute">{active.reference} · {ago(active.createdAtUtc)}</p></div>
                <StatusBadge status={active.status} />
              </div>
              <Stepper status={active.status} />
              <p className="text-fg-soft">{t(`status.${active.status}`)}</p>
            </Card>
          </Link>
        ) : <Card><p className="px-5 py-6 text-fg-mute">{t("citizen.noActive")}</p></Card>}
      </section>

      <section aria-labelledby="recent-h" className="space-y-3">
        <div className="flex items-center justify-between"><h2 id="recent-h" className="text-lg font-bold">{t("citizen.recent")}</h2><Link to="/app/requests" className="text-sm font-semibold text-primary">{t("citizen.viewAll")}</Link></div>
        {q.isLoading ? <Skeleton className="h-24" /> : recent.length === 0 ? <Card><Empty title={t("citizen.empty")} sub={t("citizen.emptySub")} /></Card> : (
          <Card className="divide-y divide-line overflow-hidden">
            {recent.map((i) => <RequestRow key={i.id} item={i} />)}
          </Card>
        )}
      </section>
    </Page>
  );
}

export function RequestRow({ item }: { item: IncidentListItem }) {
  const { t } = useTranslation();
  return (
    <Link to={`/app/requests/${item.id}`} className="flex items-center gap-3 px-4 py-3.5 transition-colors hover:bg-bg-soft">
      <CategoryIcon category={item.category} />
      <div className="min-w-0 flex-1"><p className="truncate font-semibold">{t(`cat.${item.category}`)}</p><p className="num truncate text-sm text-fg-mute">{item.reference} · {ago(item.createdAtUtc)}</p></div>
      <StatusBadge status={item.status} />
    </Link>
  );
}
