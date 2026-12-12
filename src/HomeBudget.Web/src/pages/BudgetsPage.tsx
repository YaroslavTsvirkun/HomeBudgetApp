import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { budgetsApi } from "../api/endpoints";
import { useBudgetStatus, useCategories, useInvalidate } from "../api/queries";
import { CategoryKind, type BudgetItem, type Household } from "../api/types";
import { CategorySelect } from "../components/domain";
import { AmountInput, CurrencyInput, FormModal, useForm } from "../components/forms";
import { useToasts } from "../components/Toasts";
import { ActionButton, BudgetBar, Card, ConfirmButton, Field, Money, PageHeader, QueryState, StateBadge } from "../components/ui";
import { formatMonth, formatPercent } from "../lib/format";
import { addMonths, monthOf, today } from "../lib/period";
import { readMonth, useFilterParams } from "../lib/searchParams";
import { totalsByCurrency } from "../lib/totals";
import { budgetFormSchema, type BudgetFormValues, type BudgetInput } from "../lib/validation";
import { useHousehold } from "../session/household";

export function BudgetsPage() {
  const { household, canManage } = useHousehold();
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const { params, update } = useFilterParams();
  const currentMonth = monthOf(today());
  const month = readMonth(params, currentMonth);
  const [editing, setEditing] = useState<BudgetItem | "new" | null>(null);
  const isCurrent = month === currentMonth;
  // Поточний місяць не записується в URL, тож посилання без параметра завжди відкриває поточний.
  const setMonth = (next: string) => update({ month: next === currentMonth ? undefined : next });

  const status = useBudgetStatus(household.id, month);

  const remove = useMutation({
    mutationFn: (id: string) => budgetsApi.remove(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("info", "Ліміт видалено"); },
    onError: toasts.failed("Не вдалося видалити"),
  });

  const data = status.data;
  const totals = totalsByCurrency(data?.budgets ?? [], () => ({ limit: 0, spent: 0 }), (sum, b) => {
    sum.limit += b.limit;
    sum.spent += b.spent;
  });

  return (
    <>
      <PageHeader
        title="Бюджети"
        subtitle="Місячні ліміти витрат за категоріями з прогнозом на кінець місяця"
        actions={canManage ? <button className="btn btn-primary" onClick={() => setEditing("new")}>+ Новий ліміт</button> : null}
      />

      <div className="month-nav">
        <button className="btn btn-ghost" onClick={() => setMonth(addMonths(month, -1))} aria-label="Попередній місяць">←</button>
        <strong>{formatMonth(month, true)}</strong>
        <button className="btn btn-ghost" onClick={() => setMonth(addMonths(month, 1))} aria-label="Наступний місяць">→</button>
        {!isCurrent ? <ActionButton onClick={() => setMonth(currentMonth)}>Поточний</ActionButton> : null}
        {data ? <span className="muted">Минуло {data.elapsedDays} з {data.daysInMonth} днів</span> : null}
      </div>

      <QueryState
        query={status}
        isEmpty={(d) => d.budgets.length === 0}
        empty={<>Лімітів ще немає. {canManage ? "Натисніть «Новий ліміт», щоб обмежити витрати категорії." : "Встановлювати ліміти може власник домогосподарства."}</>}
      />

      {totals.map(({ currency, totals: t }) => (
        <p key={currency} className="totals-line">
          Разом ({currency}): витрачено <strong><Money amount={t.spent} currency={currency} /></strong> з <strong><Money amount={t.limit} currency={currency} /></strong> запланованих
        </p>
      ))}

      <div className="budget-grid">
        {data?.budgets.map((b) => (
          <Card key={b.budgetId} className="budget-card">
            <div className="budget-card-head">
              <h3>{b.categoryName}</h3>
              <StateBadge state={b.state} />
            </div>
            <div className="budget-amounts">
              <span className="big"><Money amount={b.spent} currency={b.currency} /></span>
              <span className="muted">з <Money amount={b.limit} currency={b.currency} /></span>
            </div>
            <BudgetBar budget={b} />
            <dl className="budget-facts">
              <div><dt>Використано</dt><dd>{formatPercent(b.usedPercent)}</dd></div>
              <div><dt>Залишок</dt><dd><Money amount={b.remaining} currency={b.currency} signed={b.remaining < 0} /></dd></div>
              <div>
                <dt>Прогноз на кінець місяця</dt>
                <dd><Money amount={b.projectedSpent} currency={b.currency} /> {b.projectedState !== b.state ? <StateBadge state={b.projectedState} /> : null}</dd>
              </div>
              <div><dt>Поріг попередження</dt><dd>{b.alertThresholdPercent} %</dd></div>
            </dl>
            {canManage ? (
              <div className="card-actions">
                <ActionButton onClick={() => setEditing(b)}>Змінити</ActionButton>
                <ConfirmButton confirmText="Видалити ліміт?" onConfirm={() => remove.mutate(b.budgetId)} disabled={remove.isPending && remove.variables === b.budgetId}>Видалити</ConfirmButton>
              </div>
            ) : null}
          </Card>
        ))}
      </div>

      {editing ? <BudgetForm household={household} budget={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} /> : null}
    </>
  );
}

function BudgetForm({ household, budget, onClose }: { household: Household; budget?: BudgetItem; onClose: () => void }) {
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const categories = useCategories(household.id);

  const save = useMutation({
    mutationFn: async (input: BudgetInput) => {
      if (budget) {
        await budgetsApi.update(household.id, budget.budgetId, { limit: input.limit, currency: input.currency, alertThresholdPercent: input.alertThresholdPercent });
      } else {
        await budgetsApi.create(household.id, input);
      }
    },
    onSuccess: async () => {
      await invalidate.household(household.id);
      toasts.show("success", budget ? "Ліміт змінено" : "Ліміт встановлено");
      onClose();
    },
  });

  const form = useForm(
    budgetFormSchema(budget === undefined),
    (): BudgetFormValues => ({
      categoryId: budget?.categoryId ?? "",
      limit: budget ? String(budget.limit) : "",
      currency: budget?.currency ?? household.baseCurrency,
      threshold: String(budget?.alertThresholdPercent ?? 80),
    }),
    (input) => save.mutate(input),
  );
  const { values, set, errors } = form;

  return (
    <FormModal
      title={budget ? `Ліміт «${budget.categoryName}»` : "Новий ліміт"}
      onClose={onClose}
      onSubmit={form.submit}
      error={save.error}
      pending={save.isPending}
    >
      {budget ? null : (
        <Field label="Категорія витрат" hint="Ліміт батьківської категорії охоплює всі її підкатегорії." error={errors.categoryId}>
          {(id, aria) => (
            <CategorySelect id={id} aria={aria} categories={categories.data} kind={CategoryKind.Expense} value={values.categoryId} onChange={(v) => set("categoryId", v)} placeholder="Оберіть категорію" required />
          )}
        </Field>
      )}
      <div className="row">
        <Field label="Ліміт на місяць" error={errors.limit}>{(id, aria) => <AmountInput id={id} aria={aria} value={values.limit} onChange={(v) => set("limit", v)} />}</Field>
        <Field label="Валюта" error={errors.currency}>{(id, aria) => <CurrencyInput id={id} aria={aria} value={values.currency} onChange={(v) => set("currency", v)} />}</Field>
      </div>
      <Field label={`Поріг попередження: ${values.threshold} %`} hint="Після досягнення порогу під час внесення витрати з’являється попередження." error={errors.threshold}>
        {(id, aria) => <input id={id} type="range" min={1} max={100} value={values.threshold} onChange={(e) => set("threshold", e.target.value)} {...aria} />}
      </Field>
    </FormModal>
  );
}
