import { useMemo, useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { transactionsApi } from "../api/endpoints";
import { useCategories, useInvalidate, useTransactions } from "../api/queries";
import { CategoryKind, type Transaction } from "../api/types";
import { CategorySelect, KindMoney, PeriodFilter, categoryKinds } from "../components/domain";
import { EnumSelect } from "../components/forms";
import { TransactionForm } from "../components/TransactionForm";
import { useToasts } from "../components/Toasts";
import { ActionButton, Badge, Card, ConfirmButton, DataTable, Field, Note, PageHeader, QueryState, SubText } from "../components/ui";
import { formatDate, formatMoney, kindPluralLabels, paymentLabels } from "../lib/format";
import { resolvePeriod } from "../lib/period";
import { flagParam, periodChoiceParams, readEnum, readFlag, readId, readPeriodChoice, useFilterParams } from "../lib/searchParams";
import { totalsByCurrency } from "../lib/totals";
import { useHousehold } from "../session/household";

type KindFilter = "all" | CategoryKind;

const kindFilters: readonly KindFilter[] = ["all", ...categoryKinds];
const kindFilterLabels: Record<KindFilter, string> = { all: "Усі", ...kindPluralLabels };

/** Найбільша кількість транзакцій, яку API повертає за один запит. */
const pageSize = 200;

export function TransactionsPage() {
  const { household, canWrite } = useHousehold();
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const categories = useCategories(household.id, true);

  const { params, update } = useFilterParams();
  const periodChoice = readPeriodChoice(params);
  const period = resolvePeriod(periodChoice);
  const kind: KindFilter = readEnum(params, "kind", CategoryKind) ?? "all";
  const categoryId = readId(params, "category");
  const deleted = readFlag(params, "deleted");
  const [editing, setEditing] = useState<Transaction | "new" | null>(null);

  const filter = { from: period.from, to: period.to, kind: kind === "all" ? undefined : kind, categoryId: categoryId || undefined, deleted, take: pageSize };
  const transactions = useTransactions(household.id, filter);

  const remove = useMutation({
    mutationFn: (id: string) => transactionsApi.remove(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("info", "Транзакцію видалено", "Її можна відновити, увімкнувши «Показати видалені»."); },
    onError: toasts.failed("Не вдалося видалити"),
  });
  const restore = useMutation({
    mutationFn: (id: string) => transactionsApi.restore(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("success", "Транзакцію відновлено"); },
    onError: toasts.failed("Не вдалося відновити"),
  });

  const totals = useMemo(
    () => totalsByCurrency(transactions.data ?? [], () => ({ incomes: 0, expenses: 0 }), (sum, t) => {
      if (t.kind === CategoryKind.Income) {
        sum.incomes += t.amount;
      } else {
        sum.expenses += t.amount;
      }
    }),
    [transactions.data],
  );

  return (
    <>
      <PageHeader
        title="Транзакції"
        subtitle="Доходи та витрати домогосподарства"
        actions={canWrite ? <button className="btn btn-primary" onClick={() => setEditing("new")}>+ Нова транзакція</button> : null}
      />

      <Card>
        <div className="filters">
          <PeriodFilter value={periodChoice} onChange={(choice) => update(periodChoiceParams(choice))} />
          <div className="row compact">
            <Field label="Тип">
              {(id) => <EnumSelect id={id} value={kind} values={kindFilters} labels={kindFilterLabels} onChange={(k) => update({ kind: k === "all" ? undefined : k, category: undefined })} />}
            </Field>
            <Field label="Категорія">
              {(id) => (
                <CategorySelect
                  id={id}
                  categories={categories.data}
                  kind={kind === "all" ? undefined : kind}
                  includeArchived
                  value={categoryId}
                  onChange={(selected) => update({ category: selected })}
                  placeholder="Усі категорії"
                />
              )}
            </Field>
            <label className="checkbox">
              <input type="checkbox" checked={deleted} onChange={(e) => update({ deleted: flagParam(e.target.checked) })} /> Показати видалені
            </label>
          </div>
        </div>
      </Card>

      {totals.length > 0 ? (
        <div className="totals-line">
          {totals.map(({ currency, totals: { incomes, expenses } }) => (
            <span key={currency}>
              {currency}: доходи <strong className="positive">{formatMoney(incomes, currency)}</strong>, витрати <strong className="negative">{formatMoney(expenses, currency)}</strong>
            </span>
          ))}
        </div>
      ) : null}

      <Card>
        <QueryState query={transactions} empty="За обраними умовами операцій немає." />
        {transactions.data && transactions.data.length > 0 ? (
          <DataTable
            head={
              <>
                <th>Дата</th>
                <th>Категорія</th>
                <th>Контрагент / нотатка</th>
                <th>Оплата</th>
                <th>Вніс</th>
                <th className="num">Сума</th>
                {canWrite ? <th aria-label="Дії" /> : null}
              </>
            }
          >
            {transactions.data.map((t) => (
              <tr key={t.id} className={t.isDeleted ? "deleted" : ""}>
                <td>{formatDate(t.occurredOn)}</td>
                <td>
                  {t.categoryName}
                  {t.recurringTransactionId ? <> <Badge tone="info">регулярний</Badge></> : null}
                  {t.isDeleted ? <> <Badge tone="bad">видалено</Badge></> : null}
                </td>
                <td>
                  {t.counterparty ?? ""}
                  {t.note ? <SubText>{t.note}</SubText> : null}
                </td>
                <td>{t.paymentMethod ? paymentLabels[t.paymentMethod] : "—"}</td>
                <td>{t.recordedByName}</td>
                <td className="num"><KindMoney kind={t.kind} amount={t.amount} currency={t.currency} /></td>
                {canWrite ? (
                  <td className="actions">
                    {t.isDeleted ? (
                      <ActionButton onClick={() => restore.mutate(t.id)} disabled={restore.isPending && restore.variables === t.id}>Відновити</ActionButton>
                    ) : (
                      <>
                        <ActionButton onClick={() => setEditing(t)}>Змінити</ActionButton>
                        <ConfirmButton confirmText="Видалити?" onConfirm={() => remove.mutate(t.id)} disabled={remove.isPending && remove.variables === t.id}>Видалити</ConfirmButton>
                      </>
                    )}
                  </td>
                ) : null}
              </tr>
            ))}
          </DataTable>
        ) : null}
        {transactions.data?.length === pageSize ? (
          <Note>Показано останні {pageSize} операцій — звузьте період або оберіть категорію, щоб побачити решту.</Note>
        ) : null}
      </Card>

      {editing ? (
        <TransactionForm household={household} transaction={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} />
      ) : null}
    </>
  );
}
