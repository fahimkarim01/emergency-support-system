import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Cell, Pie, PieChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { Card, Counter, Empty, ErrorBox, Segmented, Skeleton, useTitle } from "../../components/ui";
import { Page } from "../../components/Layouts";
import i18n from "../../i18n";
import { api } from "../../lib/api";
import { digits, shortDay } from "../../lib/format";
import type { ReportSummary } from "../../lib/types";

const palette = ["#0b6b57", "#d98300", "#2d6ab5", "#b8327a", "#6b4fb5", "#d4291d", "#0f7d86", "#77837d", "#e5571b"];

function Stat({ label, value, sub }: { label: string; value: React.ReactNode; sub?: string }) {
  return <Card className="p-4"><p className="text-sm text-fg-mute">{label}</p><p className="num mt-1 text-3xl font-black">{value}</p>{sub && <p className="text-xs text-fg-mute">{sub}</p>}</Card>;
}
const mins = (m: number | null) => (m == null ? "—" : m < 1 ? `${digits(Math.round(m * 60))} ${i18n.t("common.sec")}` : `${digits(Math.round(m))} ${i18n.t("common.min")}`);

export default function Overview() {
  const { t } = useTranslation();
  const [days, setDays] = useState<7 | 30 | 90>(30);
  useTitle(t("nav.reports"));
  const q = useQuery({ queryKey: ["admin-report", days], queryFn: () => api.get<ReportSummary>(`/api/v1/admin/report?days=${days}`) });
  const r = q.data;
  const tick = "var(--fg-mute)";
  const tip = { contentStyle: { background: "var(--card)", border: "1px solid var(--line)", borderRadius: 12, color: "var(--fg)" }, cursor: { fill: "var(--bg-soft)" } };
  return (
    <Page title={t("admin.title")} actions={<Segmented label={t("admin.title")} value={String(days) as "7"} onChange={(v) => setDays(Number(v) as 7)} options={[{ value: "7", label: t("admin.days.7") }, { value: "30", label: t("admin.days.30") }, { value: "90", label: t("admin.days.90") }]} />}>
      {q.isLoading ? <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">{Array.from({ length: 4 }, (_, i) => <Skeleton key={i} className="h-24" />)}</div> : q.isError || !r ? <Card><ErrorBox error={q.error} onRetry={() => void q.refetch()} /></Card> : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Stat label={t("admin.total")} value={<Counter value={r.total} />} sub={`${t("admin.open")}: ${digits(r.open)} · ${t("admin.finished")}: ${digits(r.finished)}`} />
            <Stat label={t("admin.ack")} value={mins(r.ackMinutes)} />
            <Stat label={t("admin.resolve")} value={mins(r.resolveMinutes)} sub={`${t("admin.disp")}: ${mins(r.dispatchMinutes)}`} />
            <Stat label={t("admin.rating")} value={r.averageRating != null ? <Counter value={r.averageRating} decimals={1} /> : "—"} sub={t("admin.ratings", { n: digits(r.ratingCount) })} />
          </div>
          {r.total === 0 ? <Card><Empty title={t("admin.noData")} /></Card> : (
            <>
              <Card className="p-5"><h2 className="mb-4 font-bold">{t("admin.perDay")}</h2>
                <div className="h-60" role="img" aria-label={t("admin.perDay")}><ResponsiveContainer><AreaChart data={r.perDay} margin={{ left: -20, right: 8, top: 4 }}><defs><linearGradient id="ag" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#0b6b57" stopOpacity={0.35} /><stop offset="100%" stopColor="#0b6b57" stopOpacity={0} /></linearGradient></defs><CartesianGrid stroke="var(--line)" vertical={false} /><XAxis dataKey="label" tick={{ fill: tick, fontSize: 11 }} tickLine={false} axisLine={false} interval="preserveStartEnd" tickFormatter={shortDay} minTickGap={24} /><YAxis tick={{ fill: tick, fontSize: 11 }} tickLine={false} axisLine={false} allowDecimals={false} tickFormatter={(v: number) => digits(v)} /><Tooltip {...tip} labelFormatter={(l) => shortDay(String(l))} formatter={(v) => [digits(Number(v)), t("admin.total")]} /><Area type="monotone" dataKey="count" stroke="#0b6b57" strokeWidth={2.5} fill="url(#ag)" /></AreaChart></ResponsiveContainer></div></Card>
              <div className="grid gap-4 lg:grid-cols-2">
                <Card className="p-5"><h2 className="mb-2 font-bold">{t("admin.byType")}</h2>
                  <div className="h-64" role="img" aria-label={t("admin.byType")}><ResponsiveContainer><PieChart><Pie data={r.byCategory.map((c) => ({ ...c, name: t(`catShort.${c.label}`, { defaultValue: c.label }) }))} dataKey="count" nameKey="name" innerRadius={55} outerRadius={90} paddingAngle={2} stroke="var(--card)">{r.byCategory.map((_, i) => <Cell key={i} fill={palette[i % palette.length]} />)}</Pie><Tooltip {...tip} /></PieChart></ResponsiveContainer></div>
                  <ul className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-sm">{r.byCategory.map((c, i) => <li key={c.label} className="flex items-center gap-1.5"><span className="size-2.5 rounded-full" style={{ background: palette[i % palette.length] }} />{t(`catShort.${c.label}`, { defaultValue: c.label })} <span className="num font-semibold">{digits(c.count)}</span></li>)}</ul></Card>
                <Card className="p-5"><h2 className="mb-2 font-bold">{t("admin.byStatus")}</h2>
                  <div className="h-64" role="img" aria-label={t("admin.byStatus")}><ResponsiveContainer><BarChart data={r.byStatus.map((s) => ({ ...s, name: t(`statusShort.${s.label}`, { defaultValue: s.label }) }))} layout="vertical" margin={{ left: 10, right: 16 }}><CartesianGrid stroke="var(--line)" horizontal={false} /><XAxis type="number" tick={{ fill: tick, fontSize: 11 }} allowDecimals={false} tickLine={false} axisLine={false} tickFormatter={(v: number) => digits(v)} /><YAxis type="category" dataKey="name" tick={{ fill: tick, fontSize: 12 }} width={84} tickLine={false} axisLine={false} /><Tooltip {...tip} /><Bar dataKey="count" fill="#0b6b57" radius={[0, 6, 6, 0]} /></BarChart></ResponsiveContainer></div></Card>
              </div>
              <Card className="p-5"><h2 className="mb-3 font-bold">{t("admin.topResponders")}</h2>
                {r.responders.length === 0 ? <p className="text-fg-mute">{t("admin.noData")}</p> : <ul className="divide-y divide-line">{r.responders.map((x) => <li key={x.name} className="flex items-center gap-3 py-2.5"><span className="grid size-9 place-items-center rounded-full bg-primary-soft font-bold text-primary">{x.name.slice(0, 1)}</span><span className="flex-1"><span className="font-semibold">{x.name}</span> <span className="text-sm text-fg-mute">· {t(`unit.${x.unit}`)}</span></span><span className="num text-sm font-semibold">{t("admin.completed", { n: digits(x.completed) })}</span>{x.averageRating != null && <span className="num text-sm text-warn">★ {digits(x.averageRating.toFixed(1))}</span>}</li>)}</ul>}</Card>
            </>
          )}
        </>
      )}
    </Page>
  );
}
