import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Button, Field, Input, LinkButton, useTitle } from "../components/ui";
import { DemoCards, useStartDemo } from "../components/DemoStart";
import { api, ApiError, loadSession } from "../lib/api";
import { homeFor, useSession } from "../lib/session";
import { isBdMobile } from "../lib/format";
import { Headset, Siren, UserRound } from "lucide-react";

function useAuthErr() {
  const { t } = useTranslation();
  return (e: unknown) => {
    const code = e instanceof ApiError ? e.code : "server";
    return t(`auth.errors.${code}`, { defaultValue: t(`errors.${code}`, { defaultValue: t("common.error") }) });
  };
}

export function Login() {
  const { t } = useTranslation();
  const nav = useNavigate();
  const loc = useLocation();
  const { refresh, session } = useSession();
  const err = useAuthErr();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [remember, setRemember] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const { start, busy: demoBusy } = useStartDemo();
  const demo = session?.demoEnabled;
  useTitle(t("common.login"));

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await api.post("/api/v1/auth/login", { email: email.trim(), password, remember });
      const s = await loadSession();
      await refresh();
      const from = (loc.state as { from?: string } | null)?.from;
      nav(from && from !== "/login" ? from : homeFor(s.user?.role), { replace: true });
    } catch (x) { setError(err(x)); } finally { setBusy(false); }
  };

  return (
    <div className="space-y-8">
      <div><h1 className="text-3xl font-bold tracking-tight">{t("auth.loginTitle")}</h1><p className="mt-2 text-fg-mute">{t("auth.loginSub")}</p></div>
      <form onSubmit={submit} className="space-y-4" noValidate>
        <Field label={t("auth.email")}>{(id) => <Input id={id} type="email" autoComplete="email" inputMode="email" required value={email} onChange={(e) => setEmail(e.target.value)} />}</Field>
        <Field label={t("auth.password")}>{(id) => <Input id={id} type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} />}</Field>
        <label className="flex cursor-pointer items-center gap-2.5 text-sm text-fg-soft"><input type="checkbox" className="size-4 accent-[var(--primary)]" checked={remember} onChange={(e) => setRemember(e.target.checked)} />{t("auth.remember")}</label>
        {error && <p role="alert" className="rounded-xl bg-danger-soft px-4 py-3 text-sm font-medium text-danger">{error}</p>}
        <Button type="submit" size="lg" className="w-full" loading={busy} disabled={!email || !password}>{t("common.login")}</Button>
      </form>
      <p className="text-center text-sm text-fg-mute">{t("auth.noAccount")} <Link to="/register" className="font-semibold text-primary hover:underline">{t("common.register")}</Link></p>
      {demo && (
        <div className="rounded-2xl border border-line bg-bg-soft p-5">
          <p className="font-bold">{t("auth.demoTitle")}</p>
          <p className="mt-1 text-sm text-fg-mute">{t("auth.demoSub")}</p>
          <div className="mt-4 flex flex-wrap gap-2">
            {([["citizen", UserRound, t("landing.roleCitizen.t")], ["responder", Siren, t("landing.roleResponder.t")], ["operator", Headset, t("landing.roleOperator.t")]] as const).map(([id, Icon, label]) => (
              <Button key={id} variant="outline" size="sm" loading={demoBusy === id} disabled={!!demoBusy} onClick={() => void start(id)}><Icon className="size-4" aria-hidden />{label}</Button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export function Register() {
  const { t } = useTranslation();
  const nav = useNavigate();
  const { refresh } = useSession();
  const err = useAuthErr();
  const [f, setF] = useState({ fullName: "", email: "", phone: "", password: "" });
  const [touched, setTouched] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  useTitle(t("common.register"));
  const set = (k: keyof typeof f) => (e: React.ChangeEvent<HTMLInputElement>) => setF({ ...f, [k]: e.target.value });
  const errors = {
    fullName: f.fullName.trim().length < 2 ? t("auth.nameShort") : null,
    email: /^\S+@\S+\.\S+$/.test(f.email) ? null : t("auth.invalidEmail"),
    phone: isBdMobile(f.phone) ? null : t("auth.invalidPhone"),
    password: f.password.length < 8 ? t("auth.passShort") : /\d/.test(f.password) ? null : t("auth.passDigit")
  };
  const valid = Object.values(errors).every((x) => !x);

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    setTouched(true);
    if (!valid) return;
    setBusy(true);
    setError(null);
    try {
      await api.post("/api/v1/auth/register", { fullName: f.fullName.trim(), email: f.email.trim(), phone: f.phone.replace(/[\s-]/g, ""), password: f.password });
      const s = await loadSession();
      await refresh();
      nav(homeFor(s.user?.role), { replace: true });
    } catch (x) { setError(err(x)); } finally { setBusy(false); }
  };

  return (
    <div className="space-y-8">
      <div><h1 className="text-3xl font-bold tracking-tight">{t("auth.registerTitle")}</h1><p className="mt-2 text-fg-mute">{t("auth.registerSub")}</p></div>
      <form onSubmit={submit} className="space-y-4" noValidate>
        <Field label={t("auth.fullName")} error={touched ? errors.fullName : null}>{(id, d) => <Input id={id} autoComplete="name" value={f.fullName} onChange={set("fullName")} aria-invalid={touched && !!errors.fullName} aria-describedby={d} />}</Field>
        <Field label={t("auth.email")} error={touched ? errors.email : null}>{(id, d) => <Input id={id} type="email" autoComplete="email" inputMode="email" value={f.email} onChange={set("email")} aria-invalid={touched && !!errors.email} aria-describedby={d} />}</Field>
        <Field label={t("auth.phone")} hint={t("auth.phoneHint")} error={touched ? errors.phone : null}>{(id, d) => <Input id={id} type="tel" autoComplete="tel" inputMode="tel" value={f.phone} onChange={set("phone")} aria-invalid={touched && !!errors.phone} aria-describedby={d} />}</Field>
        <Field label={t("auth.password")} hint={t("auth.passwordHint")} error={touched ? errors.password : null}>{(id, d) => <Input id={id} type="password" autoComplete="new-password" value={f.password} onChange={set("password")} aria-invalid={touched && !!errors.password} aria-describedby={d} />}</Field>
        {error && <p role="alert" className="rounded-xl bg-danger-soft px-4 py-3 text-sm font-medium text-danger">{error}</p>}
        <Button type="submit" size="lg" className="w-full" loading={busy}>{t("common.register")}</Button>
      </form>
      <p className="text-center text-sm text-fg-mute">{t("auth.haveAccount")} <Link to="/login" className="font-semibold text-primary hover:underline">{t("common.login")}</Link></p>
    </div>
  );
}

export function DemoEnded() {
  const { t } = useTranslation();
  useTitle(t("demo.ended"));
  return (
    <div className="mx-auto max-w-5xl space-y-8 px-4 py-16">
      <div className="max-w-xl"><h1 className="text-3xl font-bold tracking-tight">{t("demo.ended")}</h1><p className="mt-2 text-fg-mute">{t("demo.endedSub")}</p></div>
      <DemoCards />
      <LinkButton to="/" variant="ghost">{t("notFound.home")}</LinkButton>
    </div>
  );
}
