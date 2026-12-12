import { useEffect, useId, useState, type ReactNode } from "react";
import { ApiError } from "../api/client";
import type { BudgetState } from "../api/types";
import { budgetStateLabels, formatMoney } from "../lib/format";

export function PageHeader({ title, subtitle, actions }: { title: string; subtitle?: ReactNode; actions?: ReactNode }) {
  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        {subtitle ? <p className="muted">{subtitle}</p> : null}
      </div>
      {actions ? <div className="page-actions">{actions}</div> : null}
    </header>
  );
}

export function Card({ title, actions, children, className }: { title?: ReactNode; actions?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <section className={`card ${className ?? ""}`}>
      {title || actions ? (
        <div className="card-header">
          {title ? <h2>{title}</h2> : <span />}
          {actions}
        </div>
      ) : null}
      {children}
    </section>
  );
}

export function Money({ amount, currency, signed = false }: { amount: number; currency: string; signed?: boolean }) {
  const cls = signed ? (amount < 0 ? "money negative" : amount > 0 ? "money positive" : "money") : "money";
  const text = formatMoney(Math.abs(amount), currency);
  return <span className={cls}>{signed && amount < 0 ? `−${text}` : signed && amount > 0 ? `+${text}` : text}</span>;
}

export function StateBadge({ state }: { state: BudgetState }) {
  return <span className={`badge state-${state}`}>{budgetStateLabels[state]}</span>;
}

export function Badge({ tone = "neutral", children }: { tone?: "neutral" | "good" | "warn" | "bad" | "info"; children: ReactNode }) {
  return <span className={`badge tone-${tone}`}>{children}</span>;
}

/** Spending bar with the alert threshold mark and an optional forecast segment. */
export function BudgetBar({ usedPercent, projectedPercent, threshold, state }: { usedPercent: number; projectedPercent?: number; threshold: number; state: BudgetState }) {
  const used = Math.min(usedPercent, 100);
  const projected = Math.min(projectedPercent ?? usedPercent, 100);
  return (
    <div className="budget-bar" role="progressbar" aria-valuenow={Math.round(usedPercent)} aria-valuemin={0} aria-valuemax={100}>
      {projected > used ? <div className="budget-bar-forecast" style={{ width: `${projected}%` }} /> : null}
      <div className={`budget-bar-fill state-${state}`} style={{ width: `${used}%` }} />
      <div className="budget-bar-threshold" style={{ left: `${threshold}%` }} title={`Поріг ${threshold} %`} />
    </div>
  );
}

export function Field({ label, hint, children }: { label: string; hint?: string; children: (id: string) => ReactNode }) {
  const id = useId();
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children(id)}
      {hint ? <small className="muted">{hint}</small> : null}
    </div>
  );
}

export function ErrorBox({ error }: { error: unknown }) {
  if (!error) {
    return null;
  }
  const lines = error instanceof ApiError ? error.lines : [error instanceof Error ? error.message : String(error)];
  return (
    <div className="alert alert-error" role="alert">
      {lines.length === 1 ? lines[0] : <ul>{lines.map((l) => <li key={l}>{l}</li>)}</ul>}
    </div>
  );
}

export function Loading({ text = "Завантаження…" }: { text?: string }) {
  return <div className="loading">{text}</div>;
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="empty">{children}</div>;
}

export function Modal({ title, onClose, children, wide }: { title: string; onClose: () => void; children: ReactNode; wide?: boolean }) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  return (
    <div className="modal-backdrop" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className={`modal ${wide ? "modal-wide" : ""}`} role="dialog" aria-modal="true" aria-label={title}>
        <div className="modal-header">
          <h2>{title}</h2>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Закрити">×</button>
        </div>
        {children}
      </div>
    </div>
  );
}

/** A button that asks for a second click before running a destructive action. */
export function ConfirmButton({ onConfirm, children, confirmText = "Підтвердити?", className = "btn btn-ghost", disabled }: {
  onConfirm: () => void;
  children: ReactNode;
  confirmText?: string;
  className?: string;
  disabled?: boolean;
}) {
  const [armed, setArmed] = useState(false);
  useEffect(() => {
    if (!armed) {
      return;
    }
    const timer = setTimeout(() => setArmed(false), 3000);
    return () => clearTimeout(timer);
  }, [armed]);

  return (
    <button
      type="button"
      className={armed ? "btn btn-danger" : className}
      disabled={disabled}
      onClick={() => {
        if (armed) {
          setArmed(false);
          onConfirm();
        } else {
          setArmed(true);
        }
      }}
    >
      {armed ? confirmText : children}
    </button>
  );
}

export function Segmented<T extends string>({ value, options, onChange }: { value: T; options: { value: T; label: string }[]; onChange: (value: T) => void }) {
  return (
    <div className="segmented" role="group">
      {options.map((o) => (
        <button key={o.value} type="button" className={o.value === value ? "active" : ""} onClick={() => onChange(o.value)}>
          {o.label}
        </button>
      ))}
    </div>
  );
}
