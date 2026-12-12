import type { FormEvent, ReactNode } from "react";
import { ErrorBox, Modal } from "./ui";

/** Form that runs the handler instead of reloading the page; the failure of the action is shown between the fields and the buttons. */
export function Form({ onSubmit, error, actions, children }: { onSubmit: () => void; error?: unknown; actions: ReactNode; children: ReactNode }) {
  return (
    <form
      onSubmit={(e: FormEvent) => {
        e.preventDefault();
        onSubmit();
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

/** Dialog with a form: fields go to children, Cancel and submit buttons are added at the bottom. */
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

/** Select over a fixed set of string values; only those values ever reach onChange. */
export function EnumSelect<T extends string>({ id, value, values, labels, onChange, label }: {
  id?: string;
  value: T;
  values: readonly T[];
  labels: Readonly<Record<T, string>>;
  onChange: (value: T) => void;
  /** Accessible name when the select has no visible label. */
  label?: string;
}) {
  return (
    <select
      id={id}
      value={value}
      aria-label={label}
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

/** Money amount with up to two decimals; both "," and "." are accepted as the separator. */
export function AmountInput({ id, value, onChange }: { id: string; value: string; onChange: (value: string) => void }) {
  return (
    <input id={id} inputMode="decimal" value={value} onChange={(e) => onChange(e.target.value)} required pattern="\d+([.,]\d{1,2})?" placeholder="0,00" />
  );
}

/** Three-letter ISO 4217 currency code. */
export function CurrencyInput({ id, value, onChange }: { id: string; value: string; onChange: (value: string) => void }) {
  return <input id={id} value={value} onChange={(e) => onChange(e.target.value)} required minLength={3} maxLength={3} className="narrow" />;
}
