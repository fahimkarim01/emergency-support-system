import { Link } from "react-router-dom";
import { Languages } from "lucide-react";
import { useTranslation } from "react-i18next";
import { setLang } from "../i18n";

export function Logo({ to = "/", compact, collapse }: { to?: string; compact?: boolean; collapse?: boolean }) {
  const { t } = useTranslation();
  return (
    <Link to={to} className="flex items-center gap-2.5 font-bold" aria-label={t("app.name")}>
      <span className="grid size-9 place-items-center rounded-xl bg-primary text-primary-fg shadow-card">
        <svg viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M12 21s7-6.2 7-11.5A7 7 0 0 0 5 9.5C5 14.8 12 21 12 21z" /><path d="M12 7v5M9.5 9.5h5" /></svg>
      </span>
      {!compact && (
        <span className={collapse ? "hidden flex-col leading-tight min-[480px]:flex" : "flex flex-col leading-tight"}>
          <span className="whitespace-nowrap text-[17px] text-fg">{t("app.name")}</span>
          <span className="text-[11px] font-medium text-fg-mute">{t("app.bnName")}</span>
        </span>
      )}
    </Link>
  );
}

export function LangSwitch() {
  const { i18n, t } = useTranslation();
  const next = i18n.language === "bn" ? "en" : "bn";
  return (
    <button onClick={() => setLang(next)} className="flex h-9 items-center gap-1.5 rounded-lg border border-line-strong bg-card px-2.5 text-sm font-semibold text-fg hover:bg-bg-soft" aria-label={`${t("common.language")}: ${next === "bn" ? "বাংলা" : "English"}`} lang={next}>
      <Languages className="size-4" aria-hidden />
      <span className="sm:hidden">{next === "bn" ? "বাং" : "EN"}</span>
      <span className="hidden sm:inline">{next === "bn" ? "বাংলা" : "English"}</span>
    </button>
  );
}
