import i18n from "../i18n";

const TZ = "Asia/Dhaka";
const lang = () => (i18n.language === "en" ? "en" : "bn");
const locale = () => (lang() === "bn" ? "bn-BD-u-nu-beng" : "en-BD");

export function digits(value: string | number): string {
  const s = String(value);
  if (lang() !== "bn") return s;
  return s.replace(/[0-9]/g, (d) => "০১২৩৪৫৬৭৮৯"[Number(d)]);
}

export function num(n: number): string {
  return new Intl.NumberFormat(locale()).format(n);
}

function banglaClock(iso: string): string {
  const parts = new Intl.DateTimeFormat("en-GB", { timeZone: TZ, hour: "2-digit", minute: "2-digit", hourCycle: "h23" }).formatToParts(new Date(iso));
  const h = Number(parts.find((p) => p.type === "hour")!.value);
  const m = parts.find((p) => p.type === "minute")!.value;
  const period = h < 4 ? "রাত" : h < 6 ? "ভোর" : h < 12 ? "সকাল" : h < 15 ? "দুপুর" : h < 18 ? "বিকেল" : h < 20 ? "সন্ধ্যা" : "রাত";
  return digits(`${period} ${h % 12 === 0 ? 12 : h % 12}:${m}`);
}

export function dateTime(iso: string): string {
  const day = new Intl.DateTimeFormat(locale(), { timeZone: TZ, day: "numeric", month: "short" }).format(new Date(iso));
  if (lang() === "bn") return `${day}, ${banglaClock(iso)}`;
  return new Intl.DateTimeFormat(locale(), { timeZone: TZ, day: "numeric", month: "short", hour: "numeric", minute: "2-digit" }).format(new Date(iso));
}

export function timeOnly(iso: string): string {
  if (lang() === "bn") return banglaClock(iso);
  return new Intl.DateTimeFormat(locale(), { timeZone: TZ, hour: "numeric", minute: "2-digit" }).format(new Date(iso));
}

export function dateOnly(iso: string): string {
  return new Intl.DateTimeFormat(locale(), { timeZone: TZ, day: "numeric", month: "short", year: "numeric" }).format(new Date(iso));
}

export function ago(iso: string, now = Date.now()): string {
  const t = i18n.t.bind(i18n);
  const diff = Math.max(0, Math.floor((now - new Date(iso).getTime()) / 1000));
  if (diff < 45) return t("common.justNow");
  const m = Math.round(diff / 60);
  if (m < 60) return t("common.minutesAgo", { n: num(m) });
  const h = Math.round(m / 60);
  if (h < 24) return t("common.hoursAgo", { n: num(h) });
  return t("common.daysAgo", { n: num(Math.round(h / 24)) });
}

export function clock(totalSeconds: number): string {
  const s = Math.abs(Math.round(totalSeconds));
  const h = Math.floor(s / 3600), m = Math.floor((s % 3600) / 60), sec = s % 60;
  const pad = (n: number) => String(n).padStart(2, "0");
  return digits(h > 0 ? `${h}:${pad(m)}:${pad(sec)}` : `${pad(m)}:${pad(sec)}`);
}

export function phoneDisplay(p: string): string {
  const d = p.replace(/\D/g, "");
  if (/^8801\d{9}$/.test(d)) return digits(`0${d.slice(3, 7)} ${d.slice(7)}`);
  if (/^01\d{9}$/.test(d)) return digits(`${d.slice(0, 5)} ${d.slice(5)}`);
  return digits(p);
}

export const isBdMobile = (v: string) => /^(?:\+?88)?01\d{9}$/.test(v.replace(/[\s-]/g, ""));
export const telHref = (p: string) => `tel:${p.replace(/[^\d+]/g, "")}`;

export function localName(item: { en: string; bn: string }): string {
  return lang() === "bn" ? item.bn : item.en;
}

export function fmt(n: number, decimals = 0): string {
  return new Intl.NumberFormat(locale(), { minimumFractionDigits: decimals, maximumFractionDigits: decimals }).format(n);
}

export function distanceKm(lat1: number, lon1: number, lat2: number, lon2: number): number {
  const rad = (d: number) => (d * Math.PI) / 180;
  const a = Math.sin(rad(lat2 - lat1) / 2) ** 2 + Math.cos(rad(lat1)) * Math.cos(rad(lat2)) * Math.sin(rad(lon2 - lon1) / 2) ** 2;
  return 6371 * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

export const etaMinutes = (km: number, speedKmh = 25) => Math.max(1, Math.round((km / speedKmh) * 60));

export function shortDay(isoDate: string): string {
  return new Intl.DateTimeFormat(locale(), { timeZone: "UTC", day: "numeric", month: "short" }).format(new Date(isoDate + "T00:00:00Z"));
}
