import { forwardRef, useEffect, useId, useRef, createContext, useContext, useState, useCallback, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from "react";
import * as Dialog from "@radix-ui/react-dialog";
import { AnimatePresence, animate, motion, useReducedMotion } from "motion/react";
import clsx from "clsx";
import { CheckCircle2, Loader2, AlertTriangle, Info, X } from "lucide-react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { fmt } from "../lib/format";

type Variant = "primary" | "danger" | "soft" | "ghost" | "outline";
type Size = "sm" | "md" | "lg" | "xl";

const variants: Record<Variant, string> = {
  primary: "bg-primary text-primary-fg hover:bg-primary-hover shadow-card",
  danger: "bg-danger text-white hover:bg-danger-hover shadow-card",
  soft: "bg-primary-soft text-primary hover:brightness-95",
  ghost: "text-fg-soft hover:bg-bg-soft hover:text-fg",
  outline: "border border-line-strong bg-card text-fg hover:bg-bg-soft"
};
const sizes: Record<Size, string> = {
  sm: "h-9 px-3 text-sm gap-1.5 rounded-lg",
  md: "h-11 px-4 text-[15px] gap-2 rounded-xl",
  lg: "h-12 px-5 text-base gap-2 rounded-xl",
  xl: "h-16 px-7 text-lg gap-3 rounded-2xl"
};

export const buttonClass = (variant: Variant = "primary", size: Size = "md", extra?: string) =>
  clsx("inline-flex select-none items-center justify-center whitespace-nowrap font-semibold transition-all active:scale-[0.98] disabled:pointer-events-none disabled:opacity-50", variants[variant], sizes[size], extra);

interface BtnProps extends ButtonHTMLAttributes<HTMLButtonElement> { variant?: Variant; size?: Size; loading?: boolean }
export const Button = forwardRef<HTMLButtonElement, BtnProps>(({ variant = "primary", size = "md", loading, className, children, disabled, ...rest }, ref) => (
  <button ref={ref} className={buttonClass(variant, size, className)} disabled={disabled || loading} {...rest}>
    {loading && <Loader2 className="size-4 animate-spin" aria-hidden />}
    {children}
  </button>
));

export function LinkButton({ to, variant = "primary", size = "md", className, children, ...rest }: { to: string; variant?: Variant; size?: Size; className?: string; children: ReactNode } & Omit<React.ComponentProps<typeof Link>, "to">) {
  return <Link to={to} className={buttonClass(variant, size, className)} {...rest}>{children}</Link>;
}

export function Card({ className, children, ...rest }: { className?: string; children: ReactNode } & React.HTMLAttributes<HTMLDivElement>) {
  return <div className={clsx("rounded-2xl border border-line bg-card shadow-card", className)} {...rest}>{children}</div>;
}

const tones = {
  neutral: "bg-bg-soft text-fg-soft", primary: "bg-primary-soft text-primary", danger: "bg-danger-soft text-danger",
  warn: "bg-warn-soft text-warn", ok: "bg-ok-soft text-ok", info: "bg-info-soft text-info"
} as const;
export type Tone = keyof typeof tones;
export function Badge({ tone = "neutral", children, className, dot }: { tone?: Tone; children: ReactNode; className?: string; dot?: boolean }) {
  return (
    <span className={clsx("inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold", tones[tone], className)}>
      {dot && <span className="size-1.5 rounded-full bg-current" aria-hidden />}
      {children}
    </span>
  );
}

export const Field = ({ label, hint, error, children, optional }: { label: string; hint?: string; error?: string | null; children: (id: string, describedBy?: string) => ReactNode; optional?: boolean }) => {
  const id = useId();
  const { t } = useTranslation();
  const desc = error ? `${id}-e` : hint ? `${id}-h` : undefined;
  return (
    <div className="space-y-1.5">
      <label htmlFor={id} className="flex items-baseline justify-between text-sm font-semibold text-fg">
        <span>{label}</span>
        {optional && <span className="text-xs font-normal text-fg-mute">{t("common.optional")}</span>}
      </label>
      {children(id, desc)}
      {error ? <p id={`${id}-e`} role="alert" className="text-sm text-danger">{error}</p> : hint ? <p id={`${id}-h`} className="text-sm text-fg-mute">{hint}</p> : null}
    </div>
  );
};

const control = "w-full rounded-xl border border-line-strong bg-card px-3.5 text-base text-fg placeholder:text-fg-mute transition-colors focus:border-primary focus:outline-none focus:ring-4 focus:ring-[var(--ring)] aria-[invalid=true]:border-danger";
export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(({ className, ...p }, ref) => <input ref={ref} className={clsx(control, "h-12", className)} {...p} />);
export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(({ className, ...p }, ref) => <textarea ref={ref} className={clsx(control, "min-h-28 py-3", className)} {...p} />);
export const Select = forwardRef<HTMLSelectElement, SelectHTMLAttributes<HTMLSelectElement>>(({ className, ...p }, ref) => <select ref={ref} className={clsx(control, "h-12 appearance-none bg-no-repeat pr-9", className)} style={{ backgroundImage: "url(\"data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%2377837d' stroke-width='2.5' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E\")", backgroundPosition: "right 0.75rem center" }} {...p} />);

export const Skeleton = ({ className }: { className?: string }) => <div className={clsx("skeleton", className)} aria-hidden />;

export function Spinner({ label }: { label?: string }) {
  const { t } = useTranslation();
  return <div role="status" className="flex items-center justify-center gap-2 py-10 text-fg-mute"><Loader2 className="size-5 animate-spin" aria-hidden />{label ?? t("common.loading")}</div>;
}

export function Empty({ icon, title, sub, action }: { icon?: ReactNode; title: string; sub?: string; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-2 px-6 py-12 text-center">
      {icon && <div className="mb-1 grid size-14 place-items-center rounded-2xl bg-bg-soft text-fg-mute">{icon}</div>}
      <p className="font-semibold text-fg">{title}</p>
      {sub && <p className="max-w-sm text-sm text-fg-mute">{sub}</p>}
      {action && <div className="mt-2">{action}</div>}
    </div>
  );
}

export function ErrorBox({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useTranslation();
  const code = (error as { code?: string })?.code;
  return (
    <div role="alert" className="flex flex-col items-center gap-3 px-6 py-10 text-center">
      <AlertTriangle className="size-8 text-warn" aria-hidden />
      <p className="text-sm text-fg-soft">{t(code ? `errors.${code}` : "common.error", { defaultValue: t("common.error") })}</p>
      {onRetry && <Button variant="outline" size="sm" onClick={onRetry}>{t("common.retry")}</Button>}
    </div>
  );
}

export function Modal({ open, onOpenChange, title, description, children, wide }: { open: boolean; onOpenChange: (o: boolean) => void; title: string; description?: string; children: ReactNode; wide?: boolean }) {
  const { t } = useTranslation();
  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <AnimatePresence>
        {open && (
          <Dialog.Portal forceMount>
            <Dialog.Overlay asChild forceMount>
              <motion.div className="fixed inset-0 z-50 bg-black/50 backdrop-blur-[2px]" initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }} />
            </Dialog.Overlay>
            <Dialog.Content asChild forceMount aria-describedby={description ? undefined : undefined}>
              <motion.div
                className={clsx("fixed z-50 flex max-h-[92dvh] flex-col overflow-hidden border border-line bg-card shadow-pop focus:outline-none", "inset-x-0 bottom-0 rounded-t-3xl sm:inset-auto sm:left-1/2 sm:top-1/2 sm:w-[calc(100%-2rem)] sm:-translate-x-1/2 sm:-translate-y-1/2 sm:rounded-3xl", wide ? "sm:max-w-2xl" : "sm:max-w-md")}
                initial={{ opacity: 0, y: 40 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, y: 40 }} transition={{ type: "spring", damping: 28, stiffness: 320 }}>
                <div className="flex items-start justify-between gap-4 px-5 pb-2 pt-5">
                  <div>
                    <Dialog.Title className="text-lg font-bold text-fg">{title}</Dialog.Title>
                    {description ? <Dialog.Description className="mt-1 text-sm text-fg-mute">{description}</Dialog.Description> : <Dialog.Description className="sr-only">{title}</Dialog.Description>}
                  </div>
                  <Dialog.Close className="grid size-9 shrink-0 place-items-center rounded-full text-fg-mute hover:bg-bg-soft" aria-label={t("common.close")}><X className="size-5" /></Dialog.Close>
                </div>
                <div className="overflow-y-auto px-5 pb-5 pt-2">{children}</div>
              </motion.div>
            </Dialog.Content>
          </Dialog.Portal>
        )}
      </AnimatePresence>
    </Dialog.Root>
  );
}

type ToastItem = { id: number; tone: "ok" | "error" | "info"; text: string };
const ToastCtx = createContext<(tone: ToastItem["tone"], text: string) => void>(() => {});
export const useToast = () => useContext(ToastCtx);

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([]);
  const push = useCallback((tone: ToastItem["tone"], text: string) => {
    const id = Date.now() + Math.random();
    setItems((s) => [...s.slice(-2), { id, tone, text }]);
    window.setTimeout(() => setItems((s) => s.filter((x) => x.id !== id)), 4500);
  }, []);
  return (
    <ToastCtx.Provider value={push}>
      {children}
      <div className="pointer-events-none fixed inset-x-0 bottom-0 z-[60] flex flex-col items-center gap-2 p-4 pb-[max(1rem,env(safe-area-inset-bottom))]" role="status" aria-live="polite">
        <AnimatePresence>
          {items.map((i) => (
            <motion.div key={i.id} layout initial={{ opacity: 0, y: 20, scale: 0.96 }} animate={{ opacity: 1, y: 0, scale: 1 }} exit={{ opacity: 0, scale: 0.96 }}
              className="pointer-events-auto flex max-w-md items-center gap-3 rounded-2xl border border-line bg-card px-4 py-3 text-sm font-medium shadow-pop">
              {i.tone === "ok" ? <CheckCircle2 className="size-5 shrink-0 text-ok" aria-hidden /> : i.tone === "error" ? <AlertTriangle className="size-5 shrink-0 text-danger" aria-hidden /> : <Info className="size-5 shrink-0 text-info" aria-hidden />}
              <span>{i.text}</span>
            </motion.div>
          ))}
        </AnimatePresence>
      </div>
    </ToastCtx.Provider>
  );
}

export function Segmented<T extends string>({ value, onChange, options, label }: { value: T; onChange: (v: T) => void; options: { value: T; label: string; count?: number }[]; label: string }) {
  return (
    <div role="tablist" aria-label={label} className="inline-flex max-w-full gap-1 overflow-x-auto rounded-xl bg-bg-soft p-1 scroll-thin">
      {options.map((o) => (
        <button key={o.value} role="tab" aria-selected={value === o.value} onClick={() => onChange(o.value)}
          className={clsx("flex h-9 shrink-0 items-center gap-1.5 rounded-lg px-3.5 text-sm font-semibold transition-colors", value === o.value ? "bg-card text-fg shadow-card" : "text-fg-mute hover:text-fg")}>
          {o.label}
          {o.count !== undefined && o.count > 0 && <span className="num rounded-full bg-danger px-1.5 text-[11px] leading-5 text-white">{o.count}</span>}
        </button>
      ))}
    </div>
  );
}

export function useTitle(title: string) {
  useEffect(() => { document.title = title ? `${title} · জরুরি সহায়তা` : "জরুরি সহায়তা · Emergency Support"; }, [title]);
}

export function Counter({ value, decimals = 0, className }: { value: number; decimals?: number; className?: string }) {
  const reduce = useReducedMotion();
  const from = useRef(0);
  const [shown, setShown] = useState(reduce ? value : 0);
  useEffect(() => {
    if (reduce) { setShown(value); from.current = value; return; }
    const run = animate(from.current, value, { duration: 0.9, ease: "easeOut", onUpdate: (v) => { from.current = v; setShown(v); } });
    return () => run.stop();
  }, [value, reduce]);
  return <span className={clsx("num", className)}>{fmt(shown, decimals)}</span>;
}
