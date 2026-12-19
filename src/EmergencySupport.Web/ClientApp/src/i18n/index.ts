import i18n from "i18next";
import { initReactI18next } from "react-i18next";
import { en } from "./en";
import { bn } from "./bn";

export type Lang = "bn" | "en";

const stored = (): Lang => {
  try { return localStorage.getItem("ess.lang") === "en" ? "en" : "bn"; } catch { return "bn"; }
};

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, bn: { translation: bn } },
  lng: stored(),
  fallbackLng: "en",
  interpolation: { escapeValue: false },
  returnObjects: true
});

export function setLang(l: Lang) {
  try { localStorage.setItem("ess.lang", l); } catch { }
  document.documentElement.lang = l;
  void i18n.changeLanguage(l);
}

document.documentElement.lang = i18n.language;
export default i18n;
