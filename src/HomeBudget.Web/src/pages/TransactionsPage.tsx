import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { transactionsApi } from "../api/endpoints";
import type { CategoryKind, Transaction } from "../api/types";
import { TransactionForm } from "../components/TransactionForm";
import { useToasts } from "../components/Toasts";
import { Badge, Card, ConfirmButton, Empty, ErrorBox, Field, Loading, Money, PageHeader, Segmented } from "../components/ui";
import { formatDate, formatMoney, paymentLabels } from "../lib/format";
import { presetLabels, presetPeriod, type PresetKey } from "../lib/period";
import { sortAsTree, useCategories, useHousehold } from "../session/household";

type KindFilter = "all" | CategoryKind;

/** The API returns at most this many transactions per request. */
const pageSize = 200;

export function TransactionsPage() {
  const { household, canWrite } = useHousehold();
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const categories = useCategories(household.id, true);

  const [preset, setPreset] = useState<PresetKey | "custom">("thisMonth");
  const [period, setPeriod] = useState(() => presetPeriod("thisMonth"));
  const [kind, setKind] = useState<KindFilter>("all");
  const [categoryId, setCategoryId] = useState("");
  const [deleted, setDeleted] = useState(false);
  const [editing, setEditing] = useState<Transaction | "new" | null>(null);

  const filter = { from: period.from, to: period.to, kind: kind === "all" ? undefined : kind, categoryId: categoryId || undefined, deleted, take: pageSize };
  const transactions = useQuery({
    queryKey: ["household", household.id, "transactions", filter],
    queryFn: () => transactionsApi.list(household.id, filter),
  });

  const refresh = () => queryClient.invalidateQueries({ queryKey: ["household", household.id] });
  const remove = useMutation({
    mutationFn: (id: string) => transactionsApi.remove(household.id, id),
    onSuccess: async () => { await refresh(); toasts.show("info", "Транзакцію видалено", "Її можна відновити, увімкнувши «Показати видалені»."); },
    onError: (e) => toasts.show("error", "Не вдалося видалити", e.message),
  });
  const restore = useMutation({
    mutationFn: (id: string) => transactionsApi.restore(household.id, id),
    onSuccess: async () => { await refresh(); toasts.show("success", "Транзакцію відновлено"); },
    onError: (e) => toasts.show("error", "Не вдалося відновити", e.message),
  });

  const totals = useMemo(() => {
    const map = new Map<string, { incomes: number; expenses: number }>();
    for (const t of transactions.data ?? []) {
      const entry = map.get(t.currency) ?? { incomes: 0, expenses: 0 };
      if (t.kind === "Income") entry.incomes += t.amount; else entry.expenses += t.amount;
      map.set(t.currency, entry);
    }
    return [...map.entries()];
  }, [transactions.data]);

  const categoryOptions = sortAsTree((categories.data ?? []).filter((c) => kind === "all" || c.kind === kind));

  return (
    <>
      <PageHeader
        title="Транзакції"
        subtitle="Доходи та витрати домогосподарства"
        actions={canWrite ? <button className="btn btn-primary" onClick={() => setEditing("new")}>+ Нова транзакція</button> : null}
      />

      <Card>
        <div className="filters">
          <Segmented
            value={preset}
            options={[...(Object.keys(presetLabels) as PresetKey[]).map((k) => ({ value: k, label: presetLabels[k] })), { value: "custom" as const, label: "Період…" }]}
            onChange={(p) => { setPreset(p); if (p !== "custom") setPeriod(presetPeriod(p)); }}
          />
          {preset === "custom" ? (
            <div className="row compact">
              <Field label="З">{(id) => <input id={id} type="date" value={period.from} onChange={(e) => setPeriod({ ...period, from: e.target.value })} />}</Field>
              <Field label="По">{(id) => <input id={id} type="date" value={period.to} onChange={(e) => setPeriod({ ...period, to: e.target.value })} />}</Field>
            </div>
          ) : null}
          <div className="row compact">
            <Field label="Тип">
              {(id) => (
                <select id={id} value={kind} onChange={(e) => { setKind(e.target.value as KindFilter); setCategoryId(""); }}>
                  <option value="all">Усі</option>
                  <option value="Income">Доходи</option>
                  <option value="Expense">Витрати</option>
                </select>
              )}
            </Field>
            <Field label="Категорія">
              {(id) => (
                <select id={id} value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
                  <option value="">Усі категорії</option>
                  {categoryOptions.map(({ category, depth }) => (
                    <option key={category.id} value={category.id}>{depth ? `— ${category.name}` : category.name}{category.isArchived ? " (архів)" : ""}</option>
                  ))}
                </select>
              )}
            </Field>
            <label className="checkbox">
              <input type="checkbox" checked={deleted} onChange={(e) => setDeleted(e.target.checked)} /> Показати видалені
            </label>
          </div>
        </div>
      </Card>

      {totals.length > 0 ? (
        <div className="totals-line">
          {totals.map(([currency, t]) => (
            <span key={currency}>
              {currency}: доходи <strong className="positive">{formatMoney(t.incomes, currency)}</strong>, витрати <strong className="negative">{formatMoney(t.expenses, currency)}</strong>
            </span>
          ))}
        </div>
      ) : null}

      <Card>
        {transactions.isPending ? <Loading /> : null}
        <ErrorBox error={transactions.error} />
        {transactions.data?.length === 0 ? <Empty>За обраними умовами операцій немає.</Empty> : null}
        {transactions.data && transactions.data.length > 0 ? (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Дата</th>
                  <th>Категорія</th>
                  <th>Контрагент / нотатка</th>
                  <th>Оплата</th>
                  <th>Вніс</th>
                  <th className="num">Сума</th>
                  {canWrite ? <th /> : null}
                </tr>
              </thead>
              <tbody>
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
                      {t.note ? <small className="muted block">{t.note}</small> : null}
                    </td>
                    <td>{t.paymentMethod ? paymentLabels[t.paymentMethod] : "—"}</td>
                    <td>{t.recordedByName}</td>
                    <td className="num"><Money amount={t.kind === "Income" ? t.amount : -t.amount} currency={t.currency} signed /></td>
                    {canWrite ? (
                      <td className="actions">
                        {t.isDeleted ? (
                          <button className="btn btn-ghost btn-small" onClick={() => restore.mutate(t.id)}>Відновити</button>
                        ) : (
                          <>
                            <button className="btn btn-ghost btn-small" onClick={() => setEditing(t)}>Змінити</button>
                            <ConfirmButton className="btn btn-ghost btn-small" confirmText="Видалити?" onConfirm={() => remove.mutate(t.id)}>Видалити</ConfirmButton>
                          </>
                        )}
                      </td>
                    ) : null}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : null}
        {transactions.data?.length === pageSize ? (
          <p className="muted small">Показано останні {pageSize} операцій — звузьте період або оберіть категорію, щоб побачити решту.</p>
        ) : null}
      </Card>

      {editing ? (
        <TransactionForm household={household} transaction={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} />
      ) : null}
    </>
  );
}
