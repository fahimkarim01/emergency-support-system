import { useEffect, useState, type ReactNode } from "react";
import { Link, NavLink, Outlet, useLocation, useNavigate } from "react-router-dom";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import * as Menu from "@radix-ui/react-dropdown-menu";
import { AnimatePresence, motion } from "motion/react";
import clsx from "clsx";
import { BarChart3, Bell, ClipboardList, History, Home, LayoutDashboard, LifeBuoy, LogOut, Map as MapIcon, Phone, ScrollText, ShieldPlus, Siren, User, Users, WifiOff, type LucideIcon } from "lucide-react";
import { Logo, LangSwitch } from "./Brand";
import { Button, LinkButton, useToast } from "./ui";
import { openTour } from "./Tour";
import { useSession, homeFor } from "../lib/session";
import { api } from "../lib/api";
import { startLive, stopLive } from "../lib/live";
import { ago, clock, digits } from "../lib/format";
import { translateNotification } from "../lib/notify";
import type { NotificationItem, Role } from "../lib/types";

export function PublicLayout() {
  const { t } = useTranslation();
  const { session } = useSession();
  const loc = useLocation();
  const user = session?.user;
  useEffect(() => { window.scrollTo(0, 0); }, [loc.pathname]);
  return (
    <div className="flex min-h-dvh flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-[70] focus:rounded-lg focus:bg-card focus:px-4 focus:py-2 focus:shadow-pop">{t("common.skip")}</a>
      <header className="sticky top-0 z-40 border-b border-line bg-bg/85 backdrop-blur-xl">
        <div className="mx-auto flex h-16 max-w-6xl items-center justify-between gap-2 px-3 sm:gap-3 sm:px-4">
          <Logo collapse />
          <nav className="hidden items-center gap-1 md:flex" aria-label="Main">
            <button onClick={openTour} className="rounded-lg px-3 py-2 text-sm font-semibold text-fg-soft hover:bg-bg-soft hover:text-fg">{t("nav.how")}</button>
            <a href="/#numbers" className="rounded-lg px-3 py-2 text-sm font-semibold text-fg-soft hover:bg-bg-soft hover:text-fg">{t("nav.numbers")}</a>
            <a href="/#demo" className="rounded-lg px-3 py-2 text-sm font-semibold text-fg-soft hover:bg-bg-soft hover:text-fg">{t("nav.demo")}</a>
          </nav>
          <div className="flex items-center gap-2">
            <LangSwitch />
            {user ? <LinkButton to={homeFor(user.role)} size="sm">{t("nav.home")}</LinkButton> : (
              <>
                <LinkButton to="/login" variant="ghost" size="sm" className="max-sm:hidden">{t("common.login")}</LinkButton>
                <LinkButton to="/register" size="sm">{t("common.register")}</LinkButton>
              </>
            )}
          </div>
        </div>
      </header>
      <main id="main" className="flex-1"><Outlet /></main>
      <Footer />
    </div>
  );
}

export function Footer() {
  const { t } = useTranslation();
  return (
    <footer className="border-t border-line bg-bg-soft">
      <div className="mx-auto flex max-w-6xl flex-col gap-4 px-4 py-8 text-sm text-fg-mute md:flex-row md:items-center md:justify-between">
        <div className="space-y-1">
          <p className="font-semibold text-fg-soft">{t("footer.project")}</p>
          <p>{t("disclaimer")}</p>
        </div>
        <div className="flex flex-wrap items-center gap-x-5 gap-y-2">
          <button onClick={openTour} className="font-semibold hover:text-fg">{t("tourReopen")}</button>
          <a className="font-semibold hover:text-fg" href="https://github.com/fahimkarim01/emergency-support-system" target="_blank" rel="noreferrer">{t("landing.source")}</a>
          <span>{t("landing.madeBy")}</span>
        </div>
      </div>
    </footer>
  );
}

export function AuthLayout() {
  const { t } = useTranslation();
  return (
    <div className="grid min-h-dvh lg:grid-cols-[1fr_1.05fr]">
      <div className="flex flex-col px-5 py-6 sm:px-10">
        <div className="flex items-center justify-between"><Logo /><div className="flex gap-2"><LangSwitch /></div></div>
        <div className="mx-auto flex w-full max-w-md flex-1 flex-col justify-center py-10"><Outlet /></div>
        <p className="text-xs text-fg-mute">{t("disclaimer")}</p>
      </div>
      <div className="relative hidden overflow-hidden bg-primary lg:block">
        <div className="absolute inset-0 opacity-30" style={{ backgroundImage: "radial-gradient(circle at 20% 20%, #fff3 0, transparent 40%), radial-gradient(circle at 80% 70%, #0003 0, transparent 45%)" }} />
        <svg className="absolute inset-0 size-full opacity-[0.12]" aria-hidden><defs><pattern id="g" width="48" height="48" patternUnits="userSpaceOnUse"><path d="M48 0H0V48" fill="none" stroke="white" strokeWidth="1" /></pattern></defs><rect width="100%" height="100%" fill="url(#g)" /></svg>
        <div className="relative flex h-full flex-col justify-end p-14 text-primary-fg">
          <LifeBuoy className="mb-6 size-12 opacity-90" aria-hidden />
          <p className="max-w-md text-4xl font-bold leading-tight">{t("landing.title")}</p>
          <p className="mt-4 max-w-md text-lg opacity-85">{t("landing.sub")}</p>
        </div>
      </div>
    </div>
  );
}

interface NavItem { to: string; label: string; icon: LucideIcon; end?: boolean }

function navFor(role: Role, t: (k: string) => string): NavItem[] {
  switch (role) {
    case "Citizen": return [
      { to: "/app", label: t("nav.home"), icon: Home, end: true },
      { to: "/app/requests", label: t("nav.requests"), icon: ClipboardList },
      { to: "/app/numbers", label: t("nav.numbers"), icon: Phone },
      { to: "/app/profile", label: t("nav.profile"), icon: User }
    ];
    case "Responder": return [
      { to: "/responder", label: t("nav.jobs"), icon: Siren, end: true },
      { to: "/responder/history", label: t("nav.history"), icon: History },
      { to: "/responder/profile", label: t("nav.profile"), icon: User }
    ];
    case "Operator": return [
      { to: "/operator", label: t("nav.console"), icon: LayoutDashboard, end: true },
      { to: "/operator/map", label: t("nav.map"), icon: MapIcon },
      { to: "/operator/responders", label: t("nav.responders"), icon: Users },
      { to: "/operator/profile", label: t("nav.profile"), icon: User }
    ];
    default: return [
      { to: "/admin", label: t("nav.reports"), icon: BarChart3, end: true },
      { to: "/admin/console", label: t("nav.console"), icon: LayoutDashboard },
      { to: "/admin/users", label: t("nav.users"), icon: Users },
      { to: "/admin/audit", label: t("nav.audit"), icon: ScrollText },
      { to: "/admin/profile", label: t("nav.profile"), icon: User }
    ];
  }
}

function DemoChip({ expires }: { expires: string }) {
  const { t } = useTranslation();
  const { refresh } = useSession();
  const nav = useNavigate();
  const [left, setLeft] = useState(() => (new Date(expires).getTime() - Date.now()) / 1000);
  useEffect(() => {
    const id = window.setInterval(() => setLeft((new Date(expires).getTime() - Date.now()) / 1000), 1000);
    return () => window.clearInterval(id);
  }, [expires]);
  useEffect(() => {
    if (left <= 0) { void refresh().then(() => nav("/demo-ended", { replace: true })); }
  }, [left <= 0]);
  return (
    <span className="num inline-flex h-8 items-center gap-1.5 rounded-full bg-warn-soft px-3 text-xs font-bold text-warn" title={t("demo.chipHint")}>
      <span className="size-1.5 rounded-full bg-warn" aria-hidden />{t("demo.chip", { time: clock(Math.max(0, left)) })}
    </span>
  );
}

function Bell_() {
  const { t } = useTranslation();
  const nav = useNavigate();
  const qc = useQueryClient();
  const q = useQuery({ queryKey: ["notif-summary"], queryFn: () => api.get<{ unread: number; latest: NotificationItem[] }>("/api/v1/notifications/summary"), refetchInterval: 60_000 });
  const open = async (n: NotificationItem) => {
    await api.post(`/api/v1/notifications/${n.id}/read`);
    void qc.invalidateQueries({ queryKey: ["notif-summary"] });
    if (n.incidentId) nav(incidentPath(n.incidentId));
  };
  const { session } = useSession();
  const role = session?.user?.role;
  const incidentPath = (id: number) => role === "Citizen" ? `/app/requests/${id}` : role === "Responder" ? "/responder" : `/operator?open=${id}`;
  const unread = q.data?.unread ?? 0;
  return (
    <Menu.Root>
      <Menu.Trigger className="relative grid size-10 place-items-center rounded-xl text-fg-soft hover:bg-bg-soft" aria-label={`${t("notif.title")}${unread ? ` (${digits(unread)})` : ""}`}>
        <Bell className="size-5" aria-hidden />
        {unread > 0 && <span className="num absolute right-1 top-1 grid min-w-4 place-items-center rounded-full bg-danger px-1 text-[10px] font-bold leading-4 text-white">{digits(unread > 9 ? "9+" : unread)}</span>}
      </Menu.Trigger>
      <Menu.Portal>
        <Menu.Content align="end" sideOffset={8} className="z-50 w-[min(92vw,22rem)] overflow-hidden rounded-2xl border border-line bg-card shadow-pop">
          <div className="flex items-center justify-between border-b border-line px-4 py-3">
            <span className="font-bold">{t("notif.title")}</span>
            {unread > 0 && <button className="text-xs font-semibold text-primary" onClick={async () => { await api.post("/api/v1/notifications/read-all"); void qc.invalidateQueries({ queryKey: ["notif-summary"] }); }}>{t("notif.markAll")}</button>}
          </div>
          <div className="max-h-96 overflow-y-auto scroll-thin">
            {(q.data?.latest ?? []).length === 0 && <p className="px-4 py-8 text-center text-sm text-fg-mute">{t("notif.none")}</p>}
            {q.data?.latest.map((n) => (
              <Menu.Item key={n.id} onSelect={() => void open(n)} className={clsx("flex cursor-pointer flex-col gap-0.5 border-b border-line px-4 py-3 outline-none last:border-0 data-[highlighted]:bg-bg-soft", !n.isRead && "bg-primary-soft/40")}>
                <span className="text-sm text-fg">{translateNotification(n.message)}</span>
                <span className="text-xs text-fg-mute">{ago(n.createdAtUtc)}</span>
              </Menu.Item>
            ))}
          </div>
        </Menu.Content>
      </Menu.Portal>
    </Menu.Root>
  );
}

export function AppShell({ roles }: { roles: Role[] }) {
  const { t } = useTranslation();
  const { session, loading, refresh } = useSession();
  const qc = useQueryClient();
  const nav = useNavigate();
  const toast = useToast();
  const [online, setOnline] = useState(true);
  const loc = useLocation();
  const user = session?.user;

  useEffect(() => { window.scrollTo(0, 0); }, [loc.pathname]);

  useEffect(() => {
    if (!user) return;
    startLive(qc, setOnline);
    return () => stopLive();
  }, [user?.id]);

  useEffect(() => {
    if (!loading && !user) nav(`/login`, { replace: true, state: { from: loc.pathname } });
    else if (user && !roles.includes(user.role)) nav(homeFor(user.role), { replace: true });
  }, [loading, user?.id, user?.role]);

  if (!user || !roles.includes(user.role)) return <div className="grid min-h-dvh place-items-center"><div className="skeleton h-10 w-40" /></div>;
  const items = navFor(user.role, t as (k: string) => string);
  const fullBleed = user.role === "Operator" || (user.role === "Admin" && loc.pathname.startsWith("/admin/console"));

  const logout = async () => {
    await api.post("/api/v1/auth/logout");
    qc.clear();
    await refresh();
    nav("/", { replace: true });
    toast("info", t("common.logout"));
  };

  return (
    <div className="flex min-h-dvh flex-col">
      {!online && <div className="flex items-center justify-center gap-2 bg-bg-soft px-3 py-1.5 text-xs font-semibold text-fg-soft"><WifiOff className="size-3.5" aria-hidden />{t("common.offline")}</div>}
      <div className="flex min-h-0 flex-1">
        <aside className="sticky top-0 hidden h-dvh w-64 shrink-0 flex-col border-r border-line bg-card p-4 lg:flex">
          <Logo to={homeFor(user.role)} />
          {user.role === "Citizen" && (
            <Link to="/app/report" className="mt-6 flex h-14 items-center justify-center gap-2 rounded-2xl bg-danger text-lg font-bold text-white shadow-card transition hover:bg-danger-hover active:scale-[0.98]"><ShieldPlus className="size-5" aria-hidden />{t("nav.help")}</Link>
          )}
          <nav className="mt-6 flex flex-1 flex-col gap-1" aria-label="Main">
            {items.map((i) => (
              <NavLink key={i.to} to={i.to} end={i.end} className={({ isActive }) => clsx("flex h-11 items-center gap-3 rounded-xl px-3 text-[15px] font-semibold transition-colors", isActive ? "bg-primary-soft text-primary" : "text-fg-soft hover:bg-bg-soft hover:text-fg")}>
                <i.icon className="size-5" aria-hidden />{i.label}
              </NavLink>
            ))}
          </nav>
          <div className="space-y-3 border-t border-line pt-4">
            <div className="flex gap-2"><LangSwitch /></div>
            <div className="flex items-center gap-3">
              <span className="grid size-10 shrink-0 place-items-center rounded-full bg-primary-soft font-bold text-primary">{user.name.slice(0, 1)}</span>
              <div className="min-w-0 flex-1"><p className="truncate text-sm font-bold">{user.name}</p><p className="text-xs text-fg-mute">{t(`admin.roles.${user.role}`)}</p></div>
              <button onClick={logout} className="grid size-9 place-items-center rounded-lg text-fg-mute hover:bg-bg-soft hover:text-fg" aria-label={t("common.logout")}><LogOut className="size-4" /></button>
            </div>
          </div>
        </aside>
        <div className="flex min-w-0 flex-1 flex-col">
          <header className="sticky top-0 z-30 flex h-14 items-center justify-between gap-2 border-b border-line bg-bg/85 px-4 backdrop-blur-xl lg:h-16">
            <div className="lg:hidden"><Logo to={homeFor(user.role)} collapse /></div>
            <div className="hidden lg:block" />
            <div className="flex items-center gap-1.5">
              {user.demo && user.expiresAtUtc && <DemoChip expires={user.expiresAtUtc} />}
              <div className="lg:hidden"><LangSwitch /></div>
              <button onClick={openTour} className="hidden h-9 rounded-lg px-3 text-sm font-semibold text-fg-soft hover:bg-bg-soft sm:block">{t("nav.how")}</button>
              <Bell_ />
              <div className="lg:hidden"><Menu.Root><Menu.Trigger className="grid size-10 place-items-center rounded-xl text-fg-soft hover:bg-bg-soft" aria-label={user.name}><User className="size-5" /></Menu.Trigger><Menu.Portal><Menu.Content align="end" className="z-50 min-w-48 rounded-2xl border border-line bg-card p-1.5 shadow-pop"><div className="px-3 py-2 text-sm font-bold">{user.name}</div><Menu.Item onSelect={() => nav(`${homeFor(user.role)}/profile`)} className="flex cursor-pointer items-center gap-2 rounded-lg px-3 py-2.5 text-sm font-semibold outline-none data-[highlighted]:bg-bg-soft"><User className="size-4" />{t("nav.profile")}</Menu.Item><Menu.Item onSelect={() => void logout()} className="flex cursor-pointer items-center gap-2 rounded-lg px-3 py-2.5 text-sm font-semibold outline-none data-[highlighted]:bg-bg-soft"><LogOut className="size-4" />{t("common.logout")}</Menu.Item></Menu.Content></Menu.Portal></Menu.Root></div>
            </div>
          </header>
          <main className={clsx("min-w-0 flex-1", fullBleed ? "" : clsx("mx-auto w-full px-4 py-6 pb-28 sm:px-6 lg:pb-10", user.role === "Admin" ? "max-w-6xl" : "max-w-4xl"))}>
            <AnimatePresence mode="wait" initial={false}>
              <motion.div key={loc.pathname.split("/").slice(0, 3).join("/")} initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.18 }} className={fullBleed ? "h-full" : ""}>
                <Outlet />
              </motion.div>
            </AnimatePresence>
          </main>
        </div>
      </div>
      <nav className="fixed inset-x-0 bottom-0 z-40 flex border-t border-line bg-card/95 pb-[env(safe-area-inset-bottom)] backdrop-blur-xl lg:hidden" aria-label="Main">
        {items.slice(0, 4).map((i) => (
          <NavLink key={i.to} to={i.to} end={i.end} className={({ isActive }) => clsx("flex flex-1 flex-col items-center gap-0.5 py-2 text-[11px] font-semibold", isActive ? "text-primary" : "text-fg-mute")}>
            <i.icon className="size-5" aria-hidden />{i.label}
          </NavLink>
        ))}
      </nav>
      {user.role === "Citizen" && !loc.pathname.includes("/report") && !loc.pathname.includes("/requests/") && (
        <Link to="/app/report" className="fixed bottom-20 right-4 z-40 grid h-14 place-items-center rounded-full bg-danger px-5 font-bold text-white shadow-pop lg:hidden" aria-label={t("nav.help")}><span className="flex items-center gap-2"><ShieldPlus className="size-5" aria-hidden />{t("nav.help")}</span></Link>
      )}
    </div>
  );
}

export function Page({ title, sub, actions, children }: { title: string; sub?: string; actions?: ReactNode; children: ReactNode }) {
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div><h1 className="text-2xl font-bold tracking-tight sm:text-3xl">{title}</h1>{sub && <p className="mt-1 text-fg-mute">{sub}</p>}</div>
        {actions}
      </div>
      {children}
    </div>
  );
}

export { Button };
