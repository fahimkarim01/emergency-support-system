import { useState } from "react";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Button, Card, Empty, ErrorBox, Skeleton, useTitle } from "../../components/ui";
import { CategoryIcon, StatusBadge } from "../../components/domain";
import { Page } from "../../components/Layouts";
import { api } from "../../lib/api";
import { dateTime, digits } from "../../lib/format";
import type { JobBrief, Paged } from "../../lib/types";

export default function History() {
  const { t } = useTranslation();
  const [page, setPage] = useState(1);
  useTitle(t("responder.history"));
  const q = useQuery({ queryKey: ["responder-history", page], queryFn: () => api.get<Paged<JobBrief>>(`/api/v1/responder/history?page=${page}`), placeholderData: keepPreviousData });
  const pages = q.data ? Math.max(1, Math.ceil(q.data.total / q.data.pageSize)) : 1;
  return (
    <Page title={t("responder.history")}>
      {q.isLoading ? <Skeleton className="h-64" /> : q.isError ? <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card> : q.data!.items.length === 0 ? <Card><Empty title={t("responder.noHistory")} /></Card> : (
        <>
          <Card className="divide-y divide-line overflow-hidden">
            {q.data!.items.map((j) => (
              <div key={j.assignmentId} className="flex items-center gap-3 px-4 py-3.5">
                <CategoryIcon category={j.category} />
                <div className="min-w-0 flex-1"><p className="truncate font-semibold">{t(`cat.${j.category}`)} · <span className="num text-fg-mute">{j.reference}</span></p><p className="truncate text-sm text-fg-mute">{dateTime(j.offeredAt)}{j.address ? ` · ${j.address}` : ""}</p></div>
                <StatusBadge status={j.incidentStatus} />
              </div>
            ))}
          </Card>
          {pages > 1 && <div className="flex items-center justify-between"><Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("common.prev")}</Button><span className="text-sm text-fg-mute">{t("common.page", { n: digits(page), total: digits(pages) })}</span><Button variant="outline" size="sm" disabled={page >= pages} onClick={() => setPage(page + 1)}>{t("common.next")}</Button></div>}
        </>
      )}
    </Page>
  );
}
