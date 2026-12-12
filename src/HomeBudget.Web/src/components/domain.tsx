import { useMemo } from "react";
import { CategoryKind, PaymentMethod, type Category } from "../api/types";
import { kindLabels, kindPluralLabels, paymentLabels } from "../lib/format";
import { presetKeys, presetLabels, resolvePeriod, type Period, type PeriodChoice, type PresetKey } from "../lib/period";
import { sortAsTree } from "../session/household";
import { EnumSelect } from "./forms";
import { Field, Money, Segmented, type FieldAria } from "./ui";

/** Порядок, у якому типи операцій пропонуються всюди: витрати вносять значно частіше. */
export const categoryKinds = [CategoryKind.Expense, CategoryKind.Income] as const;

export const paymentMethods = Object.values(PaymentMethod);

/** Перемикач витрата / дохід; підписи в множині підходять для фільтрів і звітів. */
export function KindSwitch({ value, onChange, plural = false }: { value: CategoryKind; onChange: (kind: CategoryKind) => void; plural?: boolean }) {
  const labels = plural ? kindPluralLabels : kindLabels;
  return <Segmented value={value} options={categoryKinds.map((k) => ({ value: k, label: labels[k] }))} onChange={onChange} />;
}

/** Сума транзакції зі знаком за її типом: доходи додатні, витрати від'ємні. */
export function KindMoney({ kind, amount, currency }: { kind: CategoryKind; amount: number; currency: string }) {
  return <Money amount={kind === CategoryKind.Income ? amount : -amount} currency={currency} signed />;
}

/** Категорії деревом із відступами, за потреби лише одного типу; архівні — тільки на запит. */
export function CategorySelect({ id, categories, value, onChange, placeholder, kind, includeArchived = false, required = false, aria }: {
  id: string;
  aria?: FieldAria;
  categories: Category[] | undefined;
  value: string;
  onChange: (categoryId: string) => void;
  /** Підпис порожнього варіанта: підказка для обов'язкових списків, «усі» для фільтрів. */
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
    <select id={id} value={value} onChange={(e) => onChange(e.target.value)} required={required} {...aria}>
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

export function PaymentMethodSelect({ id, value, onChange, aria }: { id: string; value: PaymentMethod; onChange: (method: PaymentMethod) => void; aria?: FieldAria }) {
  return <EnumSelect id={id} value={value} values={paymentMethods} labels={paymentLabels} onChange={onChange} aria={aria} />;
}

/**
 * Готові періоди та довільний діапазон. Компонент повністю контрольований: вибір (пресет чи діапазон)
 * зберігає сторінка, тож обраний пресет завжди відповідає показаному періоду.
 */
export function PeriodFilter({ value, onChange }: { value: PeriodChoice; onChange: (choice: PeriodChoice) => void }) {
  const selected: PresetKey | "custom" = typeof value === "string" ? value : "custom";
  return (
    <>
      <Segmented
        value={selected}
        options={[...presetKeys.map((k) => ({ value: k, label: presetLabels[k] })), { value: "custom" as const, label: "Період…" }]}
        // Власний діапазон починається з дат, показаних зараз.
        onChange={(p) => onChange(p === "custom" ? resolvePeriod(value) : p)}
      />
      {typeof value === "string" ? null : (
        <div className="row compact">
          <Field label="З">{(id) => <input id={id} type="date" value={value.from} onChange={(e) => onChange(withFrom(value, e.target.value))} />}</Field>
          <Field label="По">{(id) => <input id={id} type="date" value={value.to} onChange={(e) => onChange(withTo(value, e.target.value))} />}</Field>
        </div>
      )}
    </>
  );
}

// Очищене поле дати не змінює діапазон, а дата за межами іншого кінця зсуває і його, тож діапазон лишається коректним.
function withFrom(period: Period, from: string): Period {
  return from ? { from, to: from > period.to ? from : period.to } : period;
}

function withTo(period: Period, to: string): Period {
  return to ? { from: to < period.from ? to : period.from, to } : period;
}
