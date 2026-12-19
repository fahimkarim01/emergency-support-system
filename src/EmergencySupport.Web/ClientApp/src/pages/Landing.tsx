import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { motion, useScroll, useTransform } from "motion/react";
import * as Accordion from "@radix-ui/react-accordion";
import { ChevronDown, Phone, ShieldAlert, MessageSquareText, MapPin, CheckCircle2, Truck } from "lucide-react";
import { LinkButton, useTitle } from "../components/ui";
import { CategoryIcon, categories } from "../components/domain";
import { Numbers } from "../components/Numbers";
import { DemoCards } from "../components/DemoStart";
import { LiveStats, RecentFeed } from "../components/LiveStats";
import { openTour } from "../components/Tour";
import { useSession, homeFor } from "../lib/session";
import { digits } from "../lib/format";

const reveal = { initial: { opacity: 0, y: 22 }, whileInView: { opacity: 1, y: 0 }, viewport: { once: true, margin: "-60px" }, transition: { duration: 0.5, ease: "easeOut" as const } };

function HeroPreview() {
  const { t } = useTranslation();
  const steps = ["Submitted", "Triaged", "EnRoute", "OnScene"] as const;
  const [i, setI] = useState(0);
  useEffect(() => {
    const id = window.setInterval(() => setI((n) => (n + 1) % (steps.length + 1)), 2600);
    return () => window.clearInterval(id);
  }, []);
  const idx = Math.min(i, steps.length - 1);
  const eta = [8, 6, 3, 0][idx];
  const dotX = [8, 22, 58, 86][idx];
  return (
    <div className="relative mx-auto w-full max-w-sm" aria-hidden>
      <div className="absolute -inset-6 rounded-[2.5rem] bg-primary/10 blur-3xl" />
      <div className="relative overflow-hidden rounded-[2rem] border border-line bg-card shadow-pop">
        <div className="relative h-52 overflow-hidden bg-primary-soft">
          <svg viewBox="0 0 100 60" className="absolute inset-0 size-full" preserveAspectRatio="none">
            <defs><pattern id="gr" width="10" height="10" patternUnits="userSpaceOnUse"><path d="M10 0H0V10" fill="none" stroke="var(--primary)" strokeOpacity="0.14" strokeWidth="0.3" /></pattern></defs>
            <rect width="100" height="60" fill="url(#gr)" />
            <path d="M-5 44 C 18 36, 28 20, 50 26 S 82 18, 105 12" fill="none" stroke="var(--card)" strokeWidth="5" strokeLinecap="round" />
            <path d="M-5 44 C 18 36, 28 20, 50 26 S 82 18, 105 12" fill="none" stroke="var(--primary)" strokeOpacity="0.5" strokeWidth="1" strokeDasharray="2 2" strokeLinecap="round" />
            <path d="M20 62 C 26 44, 40 40, 52 28" fill="none" stroke="var(--card)" strokeWidth="3.4" strokeLinecap="round" />
          </svg>
          <motion.div className="absolute top-[38%] grid size-9 place-items-center rounded-full bg-primary text-primary-fg shadow-card" animate={{ left: `${dotX}%` }} transition={{ type: "spring", damping: 20, stiffness: 90 }} style={{ marginLeft: -18 }}>
            <Truck className="size-4" />
          </motion.div>
          <div className="absolute right-[10%] top-[12%] grid size-9 place-items-center rounded-full bg-danger text-white shadow-card">
            <span className="pulse relative inline-block size-3 rounded-full bg-white text-danger" />
          </div>
        </div>
        <div className="space-y-4 p-5">
          <div className="flex items-center justify-between">
            <div>
              <p className="text-xs font-semibold text-fg-mute">{t("track.helper")}</p>
              <p className="text-lg font-bold">{t(`status.${steps[idx]}`)}</p>
            </div>
            <div className="text-right">
              <p className="num text-3xl font-black text-primary">{digits(eta)}<span className="ml-1 text-sm font-semibold text-fg-mute">{t("common.min")}</span></p>
            </div>
          </div>
          <div className="flex gap-1.5">
            {steps.map((s, n) => <span key={s} className={`h-1.5 flex-1 rounded-full transition-colors duration-500 ${n <= idx ? "bg-primary" : "bg-line"}`} />)}
          </div>
          <ul className="space-y-2.5 text-sm">
            {steps.slice(0, idx + 1).reverse().map((s) => (
              <motion.li key={s} initial={{ opacity: 0, x: -10 }} animate={{ opacity: 1, x: 0 }} className="flex items-center gap-2.5 text-fg-soft"><CheckCircle2 className="size-4 text-ok" />{t(`event.${s === "EnRoute" ? "EnRoute" : s}`)}</motion.li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  );
}

const stepIcons = [MessageSquareText, MapPin, Truck];

export default function Landing() {
  const { t } = useTranslation();
  const { session } = useSession();
  const user = session?.user;
  useTitle("");
  const heroRef = useRef<HTMLDivElement>(null);
  const { scrollYProgress } = useScroll({ target: heroRef, offset: ["start start", "end start"] });
  const blobY = useTransform(scrollYProgress, [0, 1], [0, 120]);
  const steps = t("landing.steps", { returnObjects: true }) as { t: string; d: string }[];
  const faq = t("landing.faq", { returnObjects: true }) as { q: string; a: string }[];
  const tips = ["fire", "medical", "accident", "flood", "water", "safety"] as const;

  return (
    <>
      <section ref={heroRef} className="relative overflow-hidden">
        <motion.div style={{ y: blobY }} className="pointer-events-none absolute -right-32 -top-32 size-[20rem] sm:-right-40 sm:-top-40 sm:size-[34rem] rounded-full bg-primary/10 blur-3xl" aria-hidden />
        <div className="mx-auto grid max-w-6xl items-center gap-12 px-4 pb-16 pt-10 lg:grid-cols-[1.1fr_0.9fr] lg:pb-24 lg:pt-16">
          <div>
            <motion.p {...reveal} className="mb-4 inline-flex items-center gap-2 rounded-full border border-line bg-card px-3 py-1 text-sm font-semibold text-primary"><span className="relative grid size-2 place-items-center"><span className="pulse absolute inset-0 rounded-full text-primary" /><span className="size-2 rounded-full bg-primary" /></span>{t("landing.kicker")}</motion.p>
            <motion.h1 {...reveal} transition={{ delay: 0.05, duration: 0.5 }} className="text-balance text-4xl font-extrabold tracking-tight sm:text-5xl lg:text-[3.2rem] lg:leading-[1.3]">{t("landing.title")}</motion.h1>
            <motion.p {...reveal} transition={{ delay: 0.12, duration: 0.5 }} className="mt-5 max-w-xl text-lg text-fg-soft">{t("landing.sub")}</motion.p>
            <motion.div {...reveal} transition={{ delay: 0.2, duration: 0.5 }} className="mt-8 flex flex-wrap gap-3">
              <LinkButton to={user ? (user.role === "Citizen" ? "/app/report" : homeFor(user.role)) : "/register"} variant="danger" size="xl"><ShieldAlert className="size-6" aria-hidden />{t("landing.cta")}</LinkButton>
              <a href="#demo" className="inline-flex h-16 items-center rounded-2xl border border-line-strong bg-card px-6 text-lg font-semibold hover:bg-bg-soft">{t("landing.ctaDemo")}</a>
            </motion.div>
            <motion.a {...reveal} transition={{ delay: 0.28, duration: 0.5 }} href="tel:999" className="mt-8 flex max-w-xl items-center gap-4 rounded-2xl border border-danger/30 bg-danger-soft p-4 text-danger">
              <span className="num grid size-14 shrink-0 place-items-center rounded-xl bg-danger text-xl font-black text-white">{digits(999)}</span>
              <span><span className="block font-bold">{t("landing.callFirst")}</span><span className="block text-sm">{t("landing.callFirstSub")}</span></span>
              <Phone className="ml-auto hidden size-5 shrink-0 sm:block" aria-hidden />
            </motion.a>
          </div>
          <motion.div initial={{ opacity: 0, y: 30, rotate: 1.5 }} animate={{ opacity: 1, y: 0, rotate: 0 }} transition={{ delay: 0.25, duration: 0.7, ease: "easeOut" }}><HeroPreview /></motion.div>
        </div>
      </section>

      <section className="mx-auto max-w-6xl px-4 pb-14" aria-label={t("stats.title")}>
        <motion.div {...reveal} className="grid gap-5 lg:grid-cols-[1.35fr_1fr]">
          <div className="space-y-3"><h2 className="text-xl font-bold tracking-tight sm:text-2xl">{t("stats.title")}</h2><LiveStats /></div>
          <RecentFeed />
        </motion.div>
      </section>

      <section className="border-y border-line bg-bg-soft" aria-labelledby="how-h">
        <div className="mx-auto max-w-6xl px-4 py-16">
          <motion.div {...reveal} className="max-w-2xl"><h2 id="how-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.howTitle")}</h2><p className="mt-2 text-fg-mute">{t("landing.howSub")}</p></motion.div>
          <ol className="mt-10 grid gap-5 md:grid-cols-3">
            {steps.map((s, i) => {
              const Icon = stepIcons[i];
              return (
                <motion.li key={i} {...reveal} transition={{ delay: i * 0.1, duration: 0.5 }} className="relative rounded-2xl border border-line bg-card p-6 shadow-card">
                  <span className="num absolute right-5 top-4 text-5xl font-black text-line">{digits(i + 1)}</span>
                  <span className="grid size-12 place-items-center rounded-xl bg-primary text-primary-fg"><Icon className="size-6" aria-hidden /></span>
                  <h3 className="mt-5 text-lg font-bold">{s.t}</h3>
                  <p className="mt-2 text-fg-mute">{s.d}</p>
                </motion.li>
              );
            })}
          </ol>
          <button onClick={openTour} className="mt-6 text-sm font-semibold text-primary hover:underline">{t("tourReopen")} →</button>
        </div>
      </section>

      <section className="mx-auto max-w-6xl px-4 py-16" aria-labelledby="types-h">
        <motion.div {...reveal} className="max-w-2xl"><h2 id="types-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.typesTitle")}</h2><p className="mt-2 text-fg-mute">{t("landing.typesSub")}</p></motion.div>
        <ul className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
          {categories.filter((c) => c !== "Other").map((c, i) => (
            <motion.li key={c} initial={{ opacity: 0, scale: 0.94 }} whileInView={{ opacity: 1, scale: 1 }} viewport={{ once: true }} transition={{ delay: i * 0.04 }}
              className="flex flex-col items-start gap-3 rounded-2xl border border-line bg-card p-4 shadow-card transition-transform hover:-translate-y-1">
              <CategoryIcon category={c} size="lg" />
              <span className="font-semibold leading-snug">{t(`cat.${c}`)}</span>
            </motion.li>
          ))}
        </ul>
      </section>

      <section id="demo" className="scroll-mt-20 border-y border-line bg-bg-soft" aria-labelledby="demo-h">
        <div className="mx-auto max-w-6xl px-4 py-16">
          <motion.div {...reveal} className="max-w-2xl"><h2 id="demo-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.rolesTitle")}</h2><p className="mt-2 text-fg-mute">{t("landing.rolesSub")}</p></motion.div>
          <div className="mt-8">{session?.demoEnabled === false ? null : <DemoCards />}</div>
        </div>
      </section>

      <section id="numbers" className="mx-auto max-w-6xl scroll-mt-20 px-4 py-16"><Numbers /></section>

      <section className="border-y border-line bg-bg-soft" aria-labelledby="tips-h">
        <div className="mx-auto max-w-6xl px-4 py-16">
          <motion.div {...reveal} className="max-w-2xl"><h2 id="tips-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.tipsTitle")}</h2><p className="mt-2 text-fg-mute">{t("landing.tipsSub")}</p></motion.div>
          <ul className="mt-8 grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            {tips.map((k, i) => (
              <motion.li key={k} {...reveal} transition={{ delay: (i % 3) * 0.08, duration: 0.5 }} className="rounded-2xl border border-line bg-card p-5 shadow-card">
                <h3 className="font-bold">{t(`tips.${k}.t`)}</h3>
                <p className="mt-1.5 text-[15px] text-fg-mute">{t(`tips.${k}.d`)}</p>
              </motion.li>
            ))}
          </ul>
        </div>
      </section>

      <section className="mx-auto max-w-3xl px-4 py-16" aria-labelledby="faq-h">
        <h2 id="faq-h" className="text-2xl font-bold tracking-tight sm:text-3xl">{t("landing.faqTitle")}</h2>
        <Accordion.Root type="single" collapsible className="mt-6 divide-y divide-line overflow-hidden rounded-2xl border border-line bg-card">
          {faq.map((f, i) => (
            <Accordion.Item key={i} value={`q${i}`}>
              <Accordion.Header>
                <Accordion.Trigger className="group flex w-full items-center justify-between gap-4 px-5 py-4 text-left font-semibold hover:bg-bg-soft">
                  {f.q}<ChevronDown className="size-5 shrink-0 text-fg-mute transition-transform group-data-[state=open]:rotate-180" aria-hidden />
                </Accordion.Trigger>
              </Accordion.Header>
              <Accordion.Content className="overflow-hidden px-5 pb-4 text-fg-soft data-[state=closed]:animate-none">{f.a}</Accordion.Content>
            </Accordion.Item>
          ))}
        </Accordion.Root>
      </section>
    </>
  );
}
