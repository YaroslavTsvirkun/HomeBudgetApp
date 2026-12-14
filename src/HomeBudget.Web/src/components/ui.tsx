import { useEffect, useId, useRef, useState, type ReactNode } from "react";
import { ApiError } from "../api/client";
import type { BudgetItem, BudgetState } from "../api/types";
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

/** Смуга витрат бюджету з позначкою порогу попередження та прогнозом на кінець місяця. */
export function BudgetBar({ budget }: { budget: BudgetItem }) {
  const used = Math.min(budget.usedPercent, 100);
  const projected = Math.min(budget.limit > 0 ? (budget.projectedSpent / budget.limit) * 100 : budget.usedPercent, 100);
  const threshold = budget.alertThresholdPercent;
  return (
    <div className="budget-bar" role="progressbar" aria-valuenow={Math.round(budget.usedPercent)} aria-valuemin={0} aria-valuemax={100}>
      {projected > used ? <div className="budget-bar-forecast" style={{ width: `${projected}%` }} /> : null}
      <div className={`budget-bar-fill state-${budget.state}`} style={{ width: `${used}%` }} />
      <div className="budget-bar-threshold" style={{ left: `${threshold}%` }} title={`Поріг ${threshold} %`} />
    </div>
  );
}

/** Атрибути, якими поле введення пов'язується з підказкою та помилкою свого Field. */
export interface FieldAria {
  "aria-invalid"?: boolean;
  "aria-describedby"?: string;
}

/** Підпис, поле, підказка й помилка перевірки; children отримує id поля та атрибути для нього. */
export function Field({ label, hint, error, children }: {
  label: string;
  hint?: string;
  error?: string;
  children: (id: string, aria: FieldAria) => ReactNode;
}) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [errorId, hintId].filter((part) => part !== undefined).join(" ");
  const aria: FieldAria = { "aria-invalid": error ? true : undefined, "aria-describedby": describedBy || undefined };
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children(id, aria)}
      {error ? <small className="field-error" id={errorId}>{error}</small> : null}
      {hint ? <small className="muted" id={hintId}>{hint}</small> : null}
    </div>
  );
}

function errorMessage(error: unknown): string {
  if (error instanceof Error) {
    return error.message;
  }
  return typeof error === "string" ? error : "Сталася неочікувана помилка.";
}

export function ErrorBox({ error }: { error: unknown }) {
  if (!error) {
    return null;
  }
  const lines = error instanceof ApiError ? error.lines : [errorMessage(error)];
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

interface QueryLike<T> {
  isPending: boolean;
  error: unknown;
  data: T | undefined;
}

/**
 * Індикатор завантаження, помилка й повідомлення про порожній результат запиту. Список вважається порожнім,
 * коли в ньому немає елементів; для інших даних потрібен isEmpty.
 */
export function QueryState<T>({ query, empty, isEmpty }: { query: QueryLike<T>; empty?: ReactNode; isEmpty?: (data: T) => boolean }) {
  const data = query.data;
  const showEmpty = empty !== undefined && data !== undefined && (isEmpty ? isEmpty(data) : Array.isArray(data) && data.length === 0);
  return (
    <>
      {query.isPending ? <Loading /> : null}
      <ErrorBox error={query.error} />
      {showEmpty ? <Empty>{empty}</Empty> : null}
    </>
  );
}

/**
 * Таблиця з прокручуванням: клітинки заголовка передаються в head, рядки — в children.
 * cards: на телефоні кожен рядок стає карткою, а підпис колонки береться з data-label клітинки.
 */
export function DataTable({ head, children, cards = false }: { head: ReactNode; children: ReactNode; cards?: boolean }) {
  return (
    <div className="table-wrap">
      <table className={cards ? "table table-cards" : "table"}>
        <thead>
          <tr>{head}</tr>
        </thead>
        <tbody>{children}</tbody>
      </table>
    </div>
  );
}

/** Ключовий показник: підпис, значення й необов'язкове пояснення під ним. */
export function Kpi({ label, children, hint, tone }: { label: string; children: ReactNode; hint?: ReactNode; tone?: "positive" | "negative" }) {
  return (
    <div className="kpi">
      <small>{label}</small>
      <strong className={tone}>{children}</strong>
      {hint ? <small className="muted">{hint}</small> : null}
    </div>
  );
}

/** Перша літера імені в колі. */
export function Avatar({ name, small = false }: { name: string; small?: boolean }) {
  return <span className={small ? "avatar small" : "avatar"}>{name.slice(0, 1).toUpperCase()}</span>;
}

/** Додатковий рядок під основним текстом клітинки таблиці. */
export function SubText({ children }: { children: ReactNode }) {
  return <small className="muted block">{children}</small>;
}

/** Пояснювальна примітка під карткою чи таблицею. */
export function Note({ children }: { children: ReactNode }) {
  return <p className="muted small">{children}</p>;
}

/** Компактна другорядна кнопка для дій у рядках. */
export function ActionButton({ onClick, children, disabled }: { onClick: () => void; children: ReactNode; disabled?: boolean }) {
  return <button type="button" className="btn btn-ghost btn-small" onClick={onClick} disabled={disabled}>{children}</button>;
}

/**
 * Модальний діалог на нативному <dialog>: браузер утримує фокус усередині й робить решту сторінки недоступною,
 * а після закриття фокус повертається на елемент, що відкрив діалог. Діалог показаний, поки компонент змонтований.
 */
export function Modal({ title, onClose, children, wide }: { title: string; onClose: () => void; children: ReactNode; wide?: boolean }) {
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) {
      return undefined;
    }
    const opener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    dialog.showModal();
    // Фокус одразу на першому полі форми, а не на кнопці закриття в заголовку.
    dialog.querySelector<HTMLElement>("input, select, textarea")?.focus();
    return () => {
      dialog.close();
      // React прибирає <dialog> зі сторінки раніше, ніж браузер повернув би фокус сам, тож повертаємо його явно.
      if (opener?.isConnected) {
        opener.focus();
      }
    };
  }, []);

  return (
    <dialog
      ref={ref}
      className={`modal ${wide ? "modal-wide" : ""}`}
      aria-labelledby={titleId}
      // Esc: браузер закрив би діалог сам, але відкритість діалогу визначає сторінка.
      onCancel={(e) => {
        e.preventDefault();
        onClose();
      }}
      // Натискання на затемнений фон потрапляє на сам <dialog>, бо весь вміст лежить у .modal-body.
      // preventDefault не дає браузеру після закриття перевести фокус на body замість кнопки, що відкрила діалог.
      onMouseDown={(e) => {
        if (e.target === e.currentTarget) {
          e.preventDefault();
          onClose();
        }
      }}
    >
      <div className="modal-body">
        <div className="modal-header">
          <h2 id={titleId}>{title}</h2>
          <button type="button" className="icon-button" onClick={onClose} aria-label="Закрити">×</button>
        </div>
        {children}
      </div>
    </dialog>
  );
}

/** Кнопка, що просить повторного натискання перед незворотною дією. */
export function ConfirmButton({ onConfirm, children, confirmText = "Підтвердити?", className = "btn btn-ghost btn-small", disabled }: {
  onConfirm: () => void;
  children: ReactNode;
  confirmText?: string;
  className?: string;
  disabled?: boolean;
}) {
  const [armed, setArmed] = useState(false);
  useEffect(() => {
    if (!armed) {
      return undefined;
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
        <button key={o.value} type="button" className={o.value === value ? "active" : ""} aria-pressed={o.value === value} onClick={() => onChange(o.value)}>
          {o.label}
        </button>
      ))}
    </div>
  );
}
