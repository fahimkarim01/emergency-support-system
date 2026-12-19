import { useTranslation } from "react-i18next";
import { Check } from "lucide-react";
import clsx from "clsx";
import { dateTime } from "../lib/format";
import type { EventDto } from "../lib/types";

export function Timeline({ events }: { events: EventDto[] }) {
  const { t } = useTranslation();
  const list = [...events].reverse();
  return (
    <ol className="relative space-y-5 border-s-2 border-line ps-6" aria-label={t("track.timeline")}>
      {list.map((e, i) => (
        <li key={`${e.type}-${e.at}-${i}`} className="relative">
          <span className={clsx("absolute -start-[34px] top-0.5 grid size-5 place-items-center rounded-full border-2", i === 0 ? "border-primary bg-primary text-primary-fg" : "border-line-strong bg-card text-fg-mute")}>
            <Check className="size-3" aria-hidden strokeWidth={3} />
          </span>
          <p className={clsx("font-semibold", i === 0 ? "text-fg" : "text-fg-soft")}>{t(`event.${e.type}`, { defaultValue: e.type })}</p>
          <p className="text-sm text-fg-mute">{dateTime(e.at)}{e.actor ? ` · ${e.actor}` : ""}</p>
          {e.note && <p className="mt-1 rounded-lg bg-bg-soft px-3 py-2 text-sm text-fg-soft">{e.note}</p>}
        </li>
      ))}
    </ol>
  );
}

const flow = ["Submitted", "Triaged", "Dispatched", "EnRoute", "OnScene", "Resolved"];
export function Stepper({ status }: { status: string }) {
  const { t } = useTranslation();
  const at = Math.max(0, flow.indexOf(status));
  return (
    <div>
      <div className="flex gap-1.5" role="progressbar" aria-valuemin={0} aria-valuemax={flow.length - 1} aria-valuenow={at} aria-label={t(`status.${status}`)}>
        {flow.map((s, i) => <span key={s} className={clsx("h-2 flex-1 rounded-full transition-colors duration-500", i <= at ? "bg-primary" : "bg-line")} />)}
      </div>
    </div>
  );
}
