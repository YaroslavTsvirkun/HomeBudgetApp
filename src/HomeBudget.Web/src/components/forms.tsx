import { useState, type FormEvent, type ReactNode } from "react";
import type { z } from "zod";
import { fieldErrors, type FieldErrors } from "../lib/validation";
import { ErrorBox, Modal, type FieldAria } from "./ui";

export interface FormState<T> {
  values: T;
  set: <K extends keyof T>(field: K, value: T[K]) => void;
  /** Помилки полів: з'являються після першої спроби надіслати форму й оновлюються, поки користувач їх виправляє. */
  errors: FieldErrors;
  /** Надсилає форму: обробник отримує перетворені схемою значення лише тоді, коли всі поля коректні. */
  submit: () => void;
}

/** Стан форми одним об'єктом, перевірений схемою zod. */
export function useForm<T extends object, R>(schema: z.ZodType<R, T>, initial: () => T, onValid: (data: R) => void): FormState<T> {
  const [values, setValues] = useState(initial);
  const [submitted, setSubmitted] = useState(false);
  const parsed = schema.safeParse(values);
  return {
    values,
    set: (field, value) => setValues((current) => ({ ...current, [field]: value })),
    errors: submitted && !parsed.success ? fieldErrors(parsed.error) : {},
    submit: () => {
      setSubmitted(true);
      if (parsed.success) {
        onValid(parsed.data);
      }
    },
  };
}

/**
 * Форма, що викликає обробник замість перезавантаження сторінки; помилка дії показується між полями та кнопками.
 * З noValidate поля перевіряє схема, а не браузер: після невдалої спроби фокус переходить на перше поле з помилкою.
 */
export function Form({ onSubmit, error, actions, children, noValidate = false }: {
  onSubmit: () => void;
  error?: unknown;
  actions: ReactNode;
  children: ReactNode;
  noValidate?: boolean;
}) {
  return (
    <form
      noValidate={noValidate}
      onSubmit={(e: FormEvent<HTMLFormElement>) => {
        e.preventDefault();
        const form = e.currentTarget;
        onSubmit();
        if (noValidate) {
          // Помилки з'являються після рендеру, тож поле шукаємо в наступному кадрі.
          requestAnimationFrame(() => form.querySelector<HTMLElement>("[aria-invalid='true']")?.focus());
        }
      }}
    >
      {children}
      <ErrorBox error={error} />
      {actions}
    </form>
  );
}

export function SubmitButton({ pending, disabled = false, secondary = false, children }: {
  pending: boolean;
  disabled?: boolean;
  secondary?: boolean;
  children: ReactNode;
}) {
  return (
    <button type="submit" className={secondary ? "btn" : "btn btn-primary"} disabled={pending || disabled}>
      {children}
    </button>
  );
}

/** Діалог із формою: поля передаються в children, кнопки «Скасувати» та надсилання додаються внизу. */
export function FormModal({ title, onClose, onSubmit, error, pending, submitLabel = "Зберегти", children }: {
  title: string;
  onClose: () => void;
  onSubmit: () => void;
  error: unknown;
  pending: boolean;
  submitLabel?: string;
  children: ReactNode;
}) {
  return (
    <Modal title={title} onClose={onClose}>
      <Form
        noValidate
        onSubmit={onSubmit}
        error={error}
        actions={
          <div className="form-actions">
            <button type="button" className="btn btn-ghost" onClick={onClose}>Скасувати</button>
            <SubmitButton pending={pending}>{submitLabel}</SubmitButton>
          </div>
        }
      >
        {children}
      </Form>
    </Modal>
  );
}

/** Список із фіксованого набору рядкових значень; в onChange потрапляють лише вони. */
export function EnumSelect<T extends string>({ id, value, values, labels, onChange, label, aria }: {
  id?: string;
  aria?: FieldAria;
  value: T;
  values: readonly T[];
  labels: Readonly<Record<T, string>>;
  onChange: (value: T) => void;
  /** Доступна назва, коли список не має видимого підпису. */
  label?: string;
}) {
  return (
    <select
      id={id}
      value={value}
      aria-label={label}
      {...aria}
      onChange={(e) => {
        const next = values.find((v) => v === e.target.value);
        if (next !== undefined) {
          onChange(next);
        }
      }}
    >
      {values.map((v) => <option key={v} value={v}>{labels[v]}</option>)}
    </select>
  );
}

/** Грошова сума з не більш ніж двома знаками після коми; роздільником може бути і «,», і «.». */
export function AmountInput({ id, value, onChange, aria }: { id: string; value: string; onChange: (value: string) => void; aria?: FieldAria }) {
  return <input id={id} inputMode="decimal" value={value} onChange={(e) => onChange(e.target.value)} required placeholder="0,00" {...aria} />;
}

/** Трилітерний код валюти ISO 4217. */
export function CurrencyInput({ id, value, onChange, aria }: { id: string; value: string; onChange: (value: string) => void; aria?: FieldAria }) {
  return <input id={id} value={value} onChange={(e) => onChange(e.target.value)} required minLength={3} maxLength={3} className="narrow" {...aria} />;
}
