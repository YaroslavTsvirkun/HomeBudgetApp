import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { budgetsApi } from "../api/endpoints";
import type { BudgetItem, Household } from "../api/types";
import { useToasts } from "../components/Toasts";
import { BudgetBar, Card, ConfirmButton, Empty, ErrorBox, Field, Loading, Modal, Money, PageHeader, StateBadge } from "../components/ui";
import { formatMonth, formatPercent } from "../lib/format";
import { addMonths, monthOf, today } from "../lib/period";
import { sortAsTree, useCategories, useHousehold } from "../session/household";

export function BudgetsPage() {
  const { household, canManage } = useHousehold();
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const [month, setMonth] = useState(() => monthOf(today()));
  const [editing, setEditing] = useState<BudgetItem | "new" | null>(null);
  const isCurrent = month === monthOf(today());

  const status = useQuery({
    queryKey: ["household", household.id, "budgets", month],
    queryFn: () => budgetsApi.status(household.id, month),
  });

  const remove = useMutation({
    mutationFn: (id: string) => budgetsApi.remove(household.id, id),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ["household", household.id, "budgets"] }); toasts.show("info", "Ліміт видалено"); },
    onError: (e) => toasts.show("error", "Не вдалося видалити", e.message),
  });

  const data = status.data;
  const totals = new Map<string, { limit: number; spent: number }>();
  for (const b of data?.budgets ?? []) {
    const t = totals.get(b.currency) ?? { limit: 0, spent: 0 };
    t.limit += b.limit;
    t.spent += b.spent;
    totals.set(b.currency, t);
  }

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
        {!isCurrent ? <button className="btn btn-ghost btn-small" onClick={() => setMonth(monthOf(today()))}>Поточний</button> : null}
        {data ? <span className="muted">Минуло {data.elapsedDays} з {data.daysInMonth} днів</span> : null}
      </div>

      {status.isPending ? <Loading /> : null}
      <ErrorBox error={status.error} />
      {data?.budgets.length === 0 ? (
        <Empty>Лімітів ще немає. {canManage ? "Натисніть «Новий ліміт», щоб обмежити витрати категорії." : "Встановлювати ліміти може власник домогосподарства."}</Empty>
      ) : null}

      {[...totals.entries()].map(([currency, t]) => (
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
            <BudgetBar usedPercent={b.usedPercent} projectedPercent={(b.projectedSpent / b.limit) * 100} threshold={b.alertThresholdPercent} state={b.state} />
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
                <button className="btn btn-ghost btn-small" onClick={() => setEditing(b)}>Змінити</button>
                <ConfirmButton className="btn btn-ghost btn-small" confirmText="Видалити ліміт?" onConfirm={() => remove.mutate(b.budgetId)}>Видалити</ConfirmButton>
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
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const [categoryId, setCategoryId] = useState(budget?.categoryId ?? "");
  const [limit, setLimit] = useState(budget ? String(budget.limit) : "");
  const [currency, setCurrency] = useState(budget?.currency ?? household.baseCurrency);
  const [threshold, setThreshold] = useState(String(budget?.alertThresholdPercent ?? 80));

  const save = useMutation({
    mutationFn: async () => {
      const input = { limit: Number(limit.replace(",", ".")), currency: currency.trim().toUpperCase(), alertThresholdPercent: Number(threshold) };
      if (budget) {
        await budgetsApi.update(household.id, budget.budgetId, input);
      } else {
        await budgetsApi.create(household.id, { ...input, categoryId });
      }
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ["household", household.id, "budgets"] });
      toasts.show("success", budget ? "Ліміт змінено" : "Ліміт встановлено");
      onClose();
    },
  });

  const options = sortAsTree((categories.data ?? []).filter((c) => c.kind === "Expense" && !c.isArchived));

  return (
    <Modal title={budget ? `Ліміт «${budget.categoryName}»` : "Новий ліміт"} onClose={onClose}>
      <form onSubmit={(e: FormEvent) => { e.preventDefault(); save.mutate(); }}>
        {budget ? null : (
          <Field label="Категорія витрат" hint="Ліміт батьківської категорії охоплює всі її підкатегорії.">
            {(id) => (
              <select id={id} value={categoryId} onChange={(e) => setCategoryId(e.target.value)} required>
                <option value="" disabled>Оберіть категорію</option>
                {options.map(({ category, depth }) => <option key={category.id} value={category.id}>{depth ? `— ${category.name}` : category.name}</option>)}
              </select>
            )}
          </Field>
        )}
        <div className="row">
          <Field label="Ліміт на місяць">{(id) => <input id={id} inputMode="decimal" value={limit} onChange={(e) => setLimit(e.target.value)} required pattern="\d+([.,]\d{1,2})?" />}</Field>
          <Field label="Валюта">{(id) => <input id={id} value={currency} onChange={(e) => setCurrency(e.target.value)} required minLength={3} maxLength={3} className="narrow" />}</Field>
        </div>
        <Field label={`Поріг попередження: ${threshold} %`} hint="Після досягнення порогу під час внесення витрати з’являється попередження.">
          {(id) => <input id={id} type="range" min={1} max={100} value={threshold} onChange={(e) => setThreshold(e.target.value)} />}
        </Field>
        <ErrorBox error={save.error} />
        <div className="form-actions">
          <button type="button" className="btn btn-ghost" onClick={onClose}>Скасувати</button>
          <button type="submit" className="btn btn-primary" disabled={save.isPending}>Зберегти</button>
        </div>
      </form>
    </Modal>
  );
}
