import { useState } from "react";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Search } from "lucide-react";
import { Button, Card, Empty, ErrorBox, Input, Segmented, Skeleton, useTitle } from "../../components/ui";
import { Page } from "../../components/Layouts";
import { RequestRow } from "./Home";
import { api } from "../../lib/api";
import { digits } from "../../lib/format";
import type { IncidentListItem, Paged } from "../../lib/types";

export default function Requests() {
  const { t } = useTranslation();
  const [view, setView] = useState<"all" | "open" | "done">("all");
  const [q, setQ] = useState("");
  const [page, setPage] = useState(1);
  useTitle(t("nav.requests"));
  const res = useQuery({
    queryKey: ["my-incidents", view, q, page],
    queryFn: () => api.get<Paged<IncidentListItem>>(`/api/v1/incidents?view=${view}&q=${encodeURIComponent(q)}&page=${page}`),
    placeholderData: keepPreviousData
  });
  const total = res.data ? Math.max(1, Math.ceil(res.data.total / res.data.pageSize)) : 1;
  return (
    <Page title={t("nav.requests")}>
      <div className="flex flex-wrap items-center gap-3">
        <Segmented label={t("nav.requests")} value={view} onChange={(v) => { setView(v); setPage(1); }} options={[{ value: "all", label: t("citizen.tabs.all") }, { value: "open", label: t("citizen.tabs.open") }, { value: "done", label: t("citizen.tabs.done") }]} />
        <div className="relative min-w-48 flex-1"><Search className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-fg-mute" aria-hidden /><Input className="h-11 pl-10" type="search" placeholder={t("citizen.searchPlaceholder")} aria-label={t("common.search")} value={q} onChange={(e) => { setQ(e.target.value); setPage(1); }} /></div>
      </div>
      {res.isLoading ? <Skeleton className="h-64" /> : res.isError ? <Card><ErrorBox error={res.error} onRetry={() => void res.refetch()} /></Card> : res.data!.items.length === 0 ? <Card><Empty title={t("citizen.empty")} sub={t("citizen.emptySub")} /></Card> : (
        <>
          <Card className="divide-y divide-line overflow-hidden">{res.data!.items.map((i) => <RequestRow key={i.id} item={i} />)}</Card>
          {total > 1 && (
            <div className="flex items-center justify-between">
              <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("common.prev")}</Button>
              <span className="text-sm text-fg-mute">{t("common.page", { n: digits(page), total: digits(total) })}</span>
              <Button variant="outline" size="sm" disabled={page >= total} onClick={() => setPage(page + 1)}>{t("common.next")}</Button>
            </div>
          )}
        </>
      )}
    </Page>
  );
}
