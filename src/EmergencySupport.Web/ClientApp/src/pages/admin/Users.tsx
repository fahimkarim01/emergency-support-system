import { useState } from "react";
import { useMutation, useQuery, useQueryClient, keepPreviousData } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { Copy, Plus, Search } from "lucide-react";
import { Badge, Button, Card, Empty, ErrorBox, Field, Input, Modal, Select, Skeleton, useToast, useTitle } from "../../components/ui";
import { Page } from "../../components/Layouts";
import { api, ApiError } from "../../lib/api";
import { useSession } from "../../lib/session";
import { digits } from "../../lib/format";
import type { Paged, Role, Unit, UserRow } from "../../lib/types";

const roles: Role[] = ["Citizen", "Responder", "Operator", "Admin"];
const units: Unit[] = ["Ambulance", "Fire", "Police", "Rescue"];

export default function Users() {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const toast = useToast();
  const { session } = useSession();
  const demo = session?.user?.demo;
  const [q, setQ] = useState("");
  const [role, setRole] = useState("");
  const [page, setPage] = useState(1);
  const [add, setAdd] = useState(false);
  const [form, setForm] = useState({ fullName: "", email: "", role: "Operator", unit: "Ambulance" });
  const [created, setCreated] = useState<{ email: string; temporaryPassword: string } | null>(null);
  useTitle(t("nav.users"));
  const res = useQuery({ queryKey: ["admin-users", q, role, page], queryFn: () => api.get<Paged<UserRow>>(`/api/v1/admin/users?q=${encodeURIComponent(q)}&role=${role}&page=${page}`), placeholderData: keepPreviousData });
  const fail = (e: unknown) => { const c = e instanceof ApiError ? e.code : "server"; toast("error", t(`errors.${c}`, { defaultValue: t("common.error") })); };
  const refresh = () => void qc.invalidateQueries({ queryKey: ["admin-users"] });
  const setActive = useMutation({ mutationFn: (v: { id: number; active: boolean }) => api.post(`/api/v1/admin/users/${v.id}/active`, { active: v.active }), onSuccess: refresh, onError: fail });
  const reset = useMutation({ mutationFn: (id: number) => api.post<{ email: string; temporaryPassword: string }>(`/api/v1/admin/users/${id}/reset-password`), onSuccess: setCreated, onError: fail });
  const create = useMutation({ mutationFn: () => api.post<{ email: string; temporaryPassword: string }>("/api/v1/admin/users", { ...form, unit: form.role === "Responder" ? form.unit : null }), onSuccess: (r) => { setAdd(false); setCreated(r); refresh(); }, onError: fail });
  const pages = res.data ? Math.max(1, Math.ceil(res.data.total / res.data.pageSize)) : 1;

  return (
    <Page title={t("admin.users")} sub={demo ? t("admin.demoLocked") : t("admin.usersSub")} actions={<Button onClick={() => setAdd(true)} disabled={demo}><Plus className="size-4" aria-hidden />{t("admin.addStaff")}</Button>}>
      <div className="flex flex-wrap gap-3">
        <div className="relative min-w-52 flex-1"><Search className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-fg-mute" aria-hidden /><Input className="h-11 pl-10" type="search" aria-label={t("common.search")} placeholder={t("common.search")} value={q} onChange={(e) => { setQ(e.target.value); setPage(1); }} /></div>
        <Select className="h-11 w-auto min-w-40" aria-label={t("admin.role")} value={role} onChange={(e) => { setRole(e.target.value); setPage(1); }}><option value="">{t("admin.allRoles")}</option>{roles.map((r) => <option key={r} value={r}>{t(`admin.roles.${r}`)}</option>)}</Select>
      </div>
      {res.isLoading ? <Skeleton className="h-64" /> : res.isError ? <Card><ErrorBox error={res.error} onRetry={() => void res.refetch()} /></Card> : res.data!.items.length === 0 ? <Card><Empty title={t("common.noResults")} /></Card> : (
        <>
          <Card className="divide-y divide-line overflow-hidden">
            {res.data!.items.map((u) => (
              <div key={u.id} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3.5">
                <span className="grid size-10 place-items-center rounded-full bg-primary-soft font-bold text-primary">{u.name.slice(0, 1)}</span>
                <div className="min-w-44 flex-1"><p className="font-semibold">{u.name}</p><p className="truncate text-sm text-fg-mute">{u.email}</p></div>
                <Badge tone={u.role === "Admin" ? "danger" : u.role === "Operator" ? "info" : u.role === "Responder" ? "primary" : "neutral"}>{t(`admin.roles.${u.role}`)}{u.unit ? ` · ${t(`unit.${u.unit}`)}` : ""}</Badge>
                <Badge tone={u.isActive ? "ok" : "neutral"} dot>{u.isActive ? t("admin.active") : t("admin.inactive")}</Badge>
                <div className="flex gap-1.5">
                  <Button size="sm" variant="outline" disabled={demo || u.id === session?.user?.id} onClick={() => setActive.mutate({ id: u.id, active: !u.isActive })}>{u.isActive ? t("admin.deactivate") : t("admin.activate")}</Button>
                  <Button size="sm" variant="ghost" disabled={demo} onClick={() => reset.mutate(u.id)}>{t("admin.resetPassword")}</Button>
                </div>
              </div>
            ))}
          </Card>
          {pages > 1 && <div className="flex items-center justify-between"><Button variant="outline" size="sm" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("common.prev")}</Button><span className="text-sm text-fg-mute">{t("common.page", { n: digits(page), total: digits(pages) })}</span><Button variant="outline" size="sm" disabled={page >= pages} onClick={() => setPage(page + 1)}>{t("common.next")}</Button></div>}
        </>
      )}

      <Modal open={add} onOpenChange={setAdd} title={t("admin.staffTitle")}>
        <form className="space-y-4" onSubmit={(e) => { e.preventDefault(); create.mutate(); }}>
          <Field label={t("auth.fullName")}>{(id) => <Input id={id} value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />}</Field>
          <Field label={t("auth.email")}>{(id) => <Input id={id} type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} required />}</Field>
          <Field label={t("admin.role")}>{(id) => <Select id={id} value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value })}>{(["Operator", "Responder", "Admin"] as Role[]).map((r) => <option key={r} value={r}>{t(`admin.roles.${r}`)}</option>)}</Select>}</Field>
          {form.role === "Responder" && <Field label={t("admin.unitLabel")}>{(id) => <Select id={id} value={form.unit} onChange={(e) => setForm({ ...form, unit: e.target.value })}>{units.map((u) => <option key={u} value={u}>{t(`unit.${u}`)}</option>)}</Select>}</Field>}
          <div className="flex justify-end gap-2"><Button type="button" variant="ghost" onClick={() => setAdd(false)}>{t("common.cancel")}</Button><Button type="submit" loading={create.isPending}>{t("common.create")}</Button></div>
        </form>
      </Modal>
      <Modal open={!!created} onOpenChange={(o) => !o && setCreated(null)} title={t("admin.created")} description={t("admin.tempPasswordSub")}>
        {created && <div className="space-y-3"><p className="text-sm text-fg-mute">{created.email}</p><div className="flex items-center gap-2 rounded-xl bg-bg-soft px-4 py-3"><code className="num flex-1 break-all text-lg font-bold">{created.temporaryPassword}</code><Button size="sm" variant="outline" onClick={() => { void navigator.clipboard.writeText(created.temporaryPassword); toast("ok", t("common.copied")); }} aria-label={t("common.copy")}><Copy className="size-4" /></Button></div></div>}
      </Modal>
    </Page>
  );
}
