import { useState } from "react";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Button, Card, Empty, ErrorBox, Skeleton, useTitle } from "../../components/ui";
import { Page } from "../../components/Layouts";
import { api } from "../../lib/api";
import { dateTime, digits } from "../../lib/format";
import type { AuditItem, Paged } from "../../lib/types";

export default function Audit() {
  const { t } = useTranslation();
  const [page, setPage] = useState(1);
  useTitle(t("nav.audit"));
  const q = useQuery({ queryKey: ["admin-audit", page], queryFn: () => api.get<Paged<AuditItem>>(`/api/v1/admin/audit?page=${page}`), placeholderData: keepPreviousData });
  const pages = q.data ? Math.max(1, Math.ceil(q.data.total / q.data.pageSize)) : 1;
  return (
    <Page title={t("admin.audit")} sub={t("admin.auditSub")}>
      {q.isLoading ? <Skeleton className="h-64" /> : q.isError ? <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card> : q.data!.items.length === 0 ? <Card><Empty title={t("common.noResults")} /></Card> : (
        <>
          <Card className="divide-y divide-line overflow-hidden">
            {q.data!.items.map((a, i) => (
              <div key={i} className="grid gap-1 px-4 py-3 sm:grid-cols-[11rem_12rem_1fr] sm:gap-4">
                <span className="num text-sm text-fg-mute">{dateTime(a.at)}</span>
                <span className="font-semibold">{a.actor ?? t("admin.system")}</span>
                <span className="text-sm text-fg-soft"><span className="font-semibold text-fg">{t(`admin.actions.${a.action}`, { defaultValue: a.action })}</span>{a.details ? ` · ${a.details}` : ""}</span>
              </div>
            ))}
          </Card>
          {pages > 1 && <div className="flex items-center justify-between"><Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("common.prev")}</Button><span className="text-sm text-fg-mute">{t("common.page", { n: digits(page), total: digits(pages) })}</span><Button variant="outline" size="sm" disabled={page >= pages} onClick={() => setPage(page + 1)}>{t("common.next")}</Button></div>}
        </>
      )}
    </Page>
  );
}
