import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Card, Empty, ErrorBox, Skeleton, Badge, useTitle } from "../../components/ui";
import { Page } from "../../components/Layouts";
import { api } from "../../lib/api";
import { ago, digits, phoneDisplay, telHref } from "../../lib/format";
import type { ResponderRow } from "../../lib/types";

export default function Responders() {
  const { t } = useTranslation();
  useTitle(t("nav.responders"));
  const q = useQuery({ queryKey: ["op-responders"], queryFn: () => api.get<ResponderRow[]>("/api/v1/operator/responders"), refetchInterval: 20_000 });
  return (
    <Page title={t("ops.helpersTitle")}>
      {q.isLoading ? <Skeleton className="h-64" /> : q.isError ? <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card> : q.data!.length === 0 ? <Card><Empty title={t("ops.helpersEmpty")} /></Card> : (
        <Card className="divide-y divide-line overflow-hidden">
          {q.data!.map((r) => (
            <div key={r.id} className="flex flex-wrap items-center gap-x-4 gap-y-1 px-4 py-3.5">
              <span className="grid size-10 place-items-center rounded-full bg-primary-soft font-bold text-primary">{r.name.slice(0, 1)}</span>
              <div className="min-w-40 flex-1"><p className="font-semibold">{r.name}</p><p className="text-sm text-fg-mute">{t(`unit.${r.unit}`)} · {t("admin.completed", { n: digits(r.completedCount) })}{r.lastLocationAtUtc ? ` · ${ago(r.lastLocationAtUtc)}` : ""}</p></div>
              {r.currentReference && <span className="num text-sm text-fg-soft">{t("ops.job", { ref: r.currentReference })}</span>}
              <Badge tone={r.availability === "Available" ? "ok" : r.availability === "Busy" ? "warn" : "neutral"} dot>{t(`avail.${r.availability}`)}</Badge>
              {r.phone && <a href={telHref(r.phone)} className="num text-sm font-semibold text-primary">{phoneDisplay(r.phone)}</a>}
            </div>
          ))}
        </Card>
      )}
    </Page>
  );
}
