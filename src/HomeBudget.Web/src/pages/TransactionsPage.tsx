import { useMemo, useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { transactionsApi } from "../api/endpoints";
import { useCategories, useInvalidate, useTransactionPages } from "../api/queries";
import { CategoryKind, type Transaction } from "../api/types";
import { CategorySelect, KindMoney, PeriodFilter, categoryKinds } from "../components/domain";
import { EnumSelect } from "../components/forms";
import { TransactionForm } from "../components/TransactionForm";
import { useToasts } from "../components/Toasts";
import { ActionButton, Badge, Card, ConfirmButton, DataTable, Field, Note, PageHeader, QueryState, SubText } from "../components/ui";
import { downloadText, fetchAllTransactions, transactionsCsv } from "../lib/csv";
import { formatDate, formatMoney, kindPluralLabels, paymentLabels } from "../lib/format";
import { resolvePeriod } from "../lib/period";
import { flagParam, periodChoiceParams, readEnum, readFlag, readId, readPeriodChoice, useFilterParams } from "../lib/searchParams";
import { useHousehold } from "../session/household";

type KindFilter = "all" | CategoryKind;

const kindFilters: readonly KindFilter[] = ["all", ...categoryKinds];
const kindFilterLabels: Record<KindFilter, string> = { all: "Усі", ...kindPluralLabels };

/** Транзакцій на сторінку; наступні підвантажує кнопка «Показати ще». */
export const pageSize = 50;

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

  // Той самий фільтр для сторінок і для експорту; експорт бере сторінки найбільшого розміру сам.
  const conditions = { from: period.from, to: period.to, kind: kind === "all" ? undefined : kind, categoryId: categoryId || undefined, deleted };
  const filter = { ...conditions, take: pageSize };
  const pages = useTransactionPages(household.id, filter);
  const items = useMemo(() => pages.data?.pages.flatMap((p) => p.items), [pages.data]);
  // Підсумки однакові на кожній сторінці й рахуються за всім фільтром, тож беремо їх із першої.
  const totals = pages.data?.pages[0]?.totals ?? [];
  const totalCount = totals.reduce((sum, t) => sum + t.count, 0);
  const transactions = { isPending: pages.isPending, error: pages.error, data: items };

  const remove = useMutation({
    mutationFn: (id: string) => transactionsApi.remove(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("info", "Транзакцію видалено", "Її можна відновити, увімкнувши «Показати видалені»."); },
    onError: toasts.failed("Не вдалося видалити"),
  });
  const exportCsv = useMutation({
    mutationFn: async () => {
      const all = await fetchAllTransactions(household.id, conditions);
      downloadText(`transactions-${period.from}-${period.to}.csv`, transactionsCsv(all));
      return all.length;
    },
    onSuccess: (count) => toasts.show("success", "Експорт готовий", `Операцій у файлі: ${count}.`),
    onError: toasts.failed("Не вдалося експортувати"),
  });
  const restore = useMutation({
    mutationFn: (id: string) => transactionsApi.restore(household.id, id),
    onSuccess: async () => { await invalidate.household(household.id); toasts.show("success", "Транзакцію відновлено"); },
    onError: toasts.failed("Не вдалося відновити"),
  });

  return (
    <>
      <PageHeader
        title="Транзакції"
        subtitle="Доходи та витрати домогосподарства"
        actions={
          <>
            <button className="btn" onClick={() => exportCsv.mutate()} disabled={exportCsv.isPending}>
              {exportCsv.isPending ? "Експорт…" : "Експорт CSV"}
            </button>
            {canWrite ? <button className="btn btn-primary" onClick={() => setEditing("new")}>+ Нова транзакція</button> : null}
          </>
        }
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
          {totals.map(({ currency, incomes, expenses }) => (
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
            cards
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
                <td data-label="Дата">{formatDate(t.occurredOn)}</td>
                <td data-label="Категорія">
                  {t.categoryName}
                  {t.recurringTransactionId ? <> <Badge tone="info">регулярний</Badge></> : null}
                  {t.isDeleted ? <> <Badge tone="bad">видалено</Badge></> : null}
                </td>
                <td data-label="Контрагент">
                  {t.counterparty ?? ""}
                  {t.note ? <SubText>{t.note}</SubText> : null}
                </td>
                <td data-label="Оплата">{t.paymentMethod ? paymentLabels[t.paymentMethod] : "—"}</td>
                <td data-label="Вніс">{t.recordedByName}</td>
                <td data-label="Сума" className="num"><KindMoney kind={t.kind} amount={t.amount} currency={t.currency} /></td>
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
        {items && items.length > 0 ? (
          <div className="load-more">
            <Note>Показано {items.length} з {totalCount}</Note>
            {pages.hasNextPage ? (
              <button className="btn" onClick={() => void pages.fetchNextPage()} disabled={pages.isFetchingNextPage}>
                {pages.isFetchingNextPage ? "Завантаження…" : "Показати ще"}
              </button>
            ) : null}
          </div>
        ) : null}
      </Card>

      {editing ? (
        <TransactionForm household={household} transaction={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} />
      ) : null}
    </>
  );
}
