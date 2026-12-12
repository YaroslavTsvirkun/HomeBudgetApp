import { useMemo, useState } from "react";
import { CategoryKind, PaymentMethod, type Category } from "../api/types";
import { kindLabels, kindPluralLabels, paymentLabels } from "../lib/format";
import { defaultPreset, presetKeys, presetLabels, presetPeriod, type Period, type PresetKey } from "../lib/period";
import { sortAsTree } from "../session/household";
import { EnumSelect } from "./forms";
import { Field, Money, Segmented } from "./ui";

/** Order in which kinds are offered everywhere: expenses are recorded far more often. */
export const categoryKinds = [CategoryKind.Expense, CategoryKind.Income] as const;

export const paymentMethods = Object.values(PaymentMethod);

/** Expense / income switch; plural captions suit filters and reports. */
export function KindSwitch({ value, onChange, plural = false }: { value: CategoryKind; onChange: (kind: CategoryKind) => void; plural?: boolean }) {
  const labels = plural ? kindPluralLabels : kindLabels;
  return <Segmented value={value} options={categoryKinds.map((k) => ({ value: k, label: labels[k] }))} onChange={onChange} />;
}

/** Amount of a transaction signed by its kind: incomes positive, expenses negative. */
export function KindMoney({ kind, amount, currency }: { kind: CategoryKind; amount: number; currency: string }) {
  return <Money amount={kind === CategoryKind.Income ? amount : -amount} currency={currency} signed />;
}

/** Categories as an indented tree, optionally limited to one kind; archived ones only when asked for. */
export function CategorySelect({ id, categories, value, onChange, placeholder, kind, includeArchived = false, required = false }: {
  id: string;
  categories: Category[] | undefined;
  value: string;
  onChange: (categoryId: string) => void;
  /** Caption of the empty choice: a prompt for required selects, "all" for filters. */
  placeholder: string;
  kind?: CategoryKind;
  includeArchived?: boolean;
  required?: boolean;
}) {
  const options = useMemo(
    () => sortAsTree((categories ?? []).filter((c) => (kind === undefined || c.kind === kind) && (includeArchived || !c.isArchived))),
    [categories, kind, includeArchived],
  );
  return (
    <select id={id} value={value} onChange={(e) => onChange(e.target.value)} required={required}>
      <option value="" disabled={required}>{placeholder}</option>
      {options.map(({ category, depth }) => (
        <option key={category.id} value={category.id}>
          {depth ? `— ${category.name}` : category.name}
          {category.isArchived ? " (архів)" : ""}
        </option>
      ))}
    </select>
  );
}

export function PaymentMethodSelect({ id, value, onChange }: { id: string; value: PaymentMethod; onChange: (method: PaymentMethod) => void }) {
  return <EnumSelect id={id} value={value} values={paymentMethods} labels={paymentLabels} onChange={onChange} />;
}

/**
 * Preset periods plus an arbitrary range. The page keeps the period itself and starts it with defaultPeriod(),
 * which matches the preset selected here initially.
 */
export function PeriodFilter({ period, onChange }: { period: Period; onChange: (period: Period) => void }) {
  const [preset, setPreset] = useState<PresetKey | "custom">(defaultPreset);
  return (
    <>
      <Segmented
        value={preset}
        options={[...presetKeys.map((k) => ({ value: k, label: presetLabels[k] })), { value: "custom" as const, label: "Період…" }]}
        onChange={(p) => {
          setPreset(p);
          if (p !== "custom") {
            onChange(presetPeriod(p));
          }
        }}
      />
      {preset === "custom" ? (
        <div className="row compact">
          <Field label="З">{(id) => <input id={id} type="date" value={period.from} onChange={(e) => onChange({ ...period, from: e.target.value })} />}</Field>
          <Field label="По">{(id) => <input id={id} type="date" value={period.to} onChange={(e) => onChange({ ...period, to: e.target.value })} />}</Field>
        </div>
      ) : null}
    </>
  );
}
