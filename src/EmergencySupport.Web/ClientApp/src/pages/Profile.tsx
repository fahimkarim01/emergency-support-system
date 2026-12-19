import { useEffect, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Button, Card, Field, Input, useToast, useTitle } from "../components/ui";
import { Page } from "../components/Layouts";
import { api, ApiError } from "../lib/api";
import { useSession } from "../lib/session";
import { isBdMobile } from "../lib/format";

export default function Profile() {
  const { t } = useTranslation();
  const { session, refresh } = useSession();
  const toast = useToast();
  const user = session!.user!;
  const [f, setF] = useState({ fullName: user.name, phone: user.phone ?? "", address: user.address ?? "" });
  const [pw, setPw] = useState({ current: "", next: "" });
  const [busy, setBusy] = useState(false);
  useTitle(t("profile.title"));
  useEffect(() => setF({ fullName: user.name, phone: user.phone ?? "", address: user.address ?? "" }), [user.id]);
  const fail = (e: unknown) => { const c = e instanceof ApiError ? e.code : "server"; toast("error", t(`auth.errors.${c}`, { defaultValue: t(`errors.${c}`, { defaultValue: t("common.error") }) })); };

  const save = async (e: FormEvent) => {
    e.preventDefault();
    if (!isBdMobile(f.phone)) { toast("error", t("auth.invalidPhone")); return; }
    setBusy(true);
    try { await api.put("/api/v1/profile", { fullName: f.fullName, phone: f.phone.replace(/[\s-]/g, ""), address: f.address }); await refresh(); toast("ok", t("profile.saved")); } catch (x) { fail(x); } finally { setBusy(false); }
  };
  const changePw = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try { await api.post("/api/v1/profile/password", { current: pw.current, new: pw.next }); setPw({ current: "", next: "" }); toast("ok", t("profile.changed")); } catch (x) { fail(x); } finally { setBusy(false); }
  };

  return (
    <Page title={t("profile.title")} sub={`${user.email} · ${t(`admin.roles.${user.role}`)}`}>
      {user.demo && <p className="rounded-xl bg-warn-soft px-4 py-3 text-sm font-medium text-warn">{t("profile.demoNote")}</p>}
      <Card className="p-5 sm:p-6">
        <form onSubmit={save} className="space-y-4">
          <Field label={t("auth.fullName")}>{(id) => <Input id={id} value={f.fullName} onChange={(e) => setF({ ...f, fullName: e.target.value })} disabled={user.demo} />}</Field>
          <Field label={t("auth.phone")}>{(id) => <Input id={id} type="tel" inputMode="tel" value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} disabled={user.demo} />}</Field>
          <Field label={t("profile.address")} optional>{(id) => <Input id={id} value={f.address} onChange={(e) => setF({ ...f, address: e.target.value })} disabled={user.demo} />}</Field>
          <Button type="submit" loading={busy} disabled={user.demo}>{t("common.save")}</Button>
        </form>
      </Card>
      <Card className="p-5 sm:p-6">
        <h2 className="mb-4 text-lg font-bold">{t("profile.password")}</h2>
        <form onSubmit={changePw} className="space-y-4">
          <Field label={t("profile.current")}>{(id) => <Input id={id} type="password" autoComplete="current-password" value={pw.current} onChange={(e) => setPw({ ...pw, current: e.target.value })} disabled={user.demo} />}</Field>
          <Field label={t("profile.newPassword")} hint={t("auth.passwordHint")}>{(id) => <Input id={id} type="password" autoComplete="new-password" value={pw.next} onChange={(e) => setPw({ ...pw, next: e.target.value })} disabled={user.demo} />}</Field>
          <Button type="submit" variant="outline" loading={busy} disabled={user.demo || !pw.current || pw.next.length < 8}>{t("common.change")}</Button>
        </form>
      </Card>
    </Page>
  );
}
