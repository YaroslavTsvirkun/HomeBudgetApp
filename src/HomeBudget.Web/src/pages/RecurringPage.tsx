import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { recurringApi } from "../api/endpoints";
import type { CategoryKind, Household, PaymentMethod, RecurrenceFrequency, RecurringItem, TemplateState } from "../api/types";
import { useToasts } from "../components/Toasts";
import { Badge, Card, ConfirmButton, Empty, ErrorBox, Field, Loading, Modal, Money, PageHeader, Segmented } from "../components/ui";
import { formatDate, formatSchedule, kindLabels, paymentLabels, templateStateLabels } from "../lib/format";
import { today } from "../lib/period";
import { useAccount } from "../session/SessionContext";
import { sortAsTree, useCategories, useHousehold } from "../session/household";

const stateTone: Record<TemplateState, "good" | "warn" | "neutral"> = { Active: "good", Paused: "warn", Completed: "neutral" };

export function RecurringPage() {
  const { household, canWrite, canManage } = useHousehold();
  const account = useAccount();
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const [editing, setEditing] = useState<RecurringItem | "new" | null>(null);

  const list = useQuery({
    queryKey: ["household", household.id, "recurring"],
    queryFn: () => recurringApi.list(household.id),
  });

  const refresh = () => queryClient.invalidateQueries({ queryKey: ["household", household.id] });
  const action = useMutation({
    mutationFn: ({ id, kind }: { id: string; kind: "pause" | "resume" | "remove" }) => recurringApi[kind](household.id, id),
    onSuccess: async (_, { kind }) => {
      await refresh();
      toasts.show("success", kind === "pause" ? "Шаблон призупинено" : kind === "resume" ? "Шаблон відновлено" : "Шаблон видалено");
    },
    onError: (e) => toasts.show("error", "Не вдалося виконати дію", e.message),
  });
  const process = useMutation({
    mutationFn: () => recurringApi.process(household.id),
    onSuccess: async (r) => {
      await refresh();
      toasts.show("success", r.transactionsCreated > 0 ? `Створено транзакцій: ${r.transactionsCreated}` : "Належних платежів немає",
        r.templatesPaused > 0 ? `Призупинено шаблонів з архівними категоріями: ${r.templatesPaused}.` : undefined);
    },
    onError: (e) => toasts.show("error", "Не вдалося згенерувати", e.message),
  });

  const canEdit = (t: RecurringItem) => canWrite && (canManage || t.ownerId === account.id);

  return (
    <>
      <PageHeader
        title="Регулярні платежі"
        subtitle="Шаблони операцій, які система вносить автоматично за розкладом"
        actions={canWrite ? (
          <>
            <button className="btn" onClick={() => process.mutate()} disabled={process.isPending}>Згенерувати належні</button>
            <button className="btn btn-primary" onClick={() => setEditing("new")}>+ Новий шаблон</button>
          </>
        ) : null}
      />

      {list.data && list.data.monthlyTotals.length > 0 ? (
        <div className="kpis">
          {list.data.monthlyTotals.map((m) => (
            <div className="kpi" key={m.currency}>
              <small>Щомісячне навантаження, {m.currency}</small>
              <strong><Money amount={m.net} currency={m.currency} signed /></strong>
              <small className="muted">доходи <Money amount={m.incomes} currency={m.currency} /> · витрати <Money amount={m.expenses} currency={m.currency} /></small>
            </div>
          ))}
        </div>
      ) : null}

      <Card>
        {list.isPending ? <Loading /> : null}
        <ErrorBox error={list.error} />
        {list.data?.templates.length === 0 ? <Empty>Шаблонів ще немає. Додайте оренду, комунальні платежі, підписки чи зарплату — і вони вноситимуться самі.</Empty> : null}
        {list.data && list.data.templates.length > 0 ? (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Категорія</th>
                  <th>Контрагент</th>
                  <th>Розклад</th>
                  <th>Наступна дата</th>
                  <th className="num">Сума</th>
                  <th className="num">На місяць</th>
                  <th>Стан</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {list.data.templates.map((t) => (
                  <tr key={t.id}>
                    <td>{t.categoryName} <small className="muted block">{kindLabels[t.kind]}</small></td>
                    <td>{t.counterparty ?? "—"}{t.note ? <small className="muted block">{t.note}</small> : null}</td>
                    <td>{formatSchedule(t.frequency, t.interval)}<small className="muted block">з {formatDate(t.startsOn)}{t.endsOn ? ` по ${formatDate(t.endsOn)}` : ""}</small></td>
                    <td>{t.state === "Active" ? formatDate(t.nextOccurrenceOn) : "—"}<small className="muted block">виконано: {t.occurrenceCount}</small></td>
                    <td className="num"><Money amount={t.kind === "Income" ? t.amount : -t.amount} currency={t.currency} signed /></td>
                    <td className="num"><Money amount={t.monthlyEquivalent} currency={t.currency} /></td>
                    <td><Badge tone={stateTone[t.state]}>{templateStateLabels[t.state]}</Badge></td>
                    <td className="actions">
                      {canEdit(t) ? (
                        <>
                          {t.state === "Active" ? <button className="btn btn-ghost btn-small" onClick={() => action.mutate({ id: t.id, kind: "pause" })}>Пауза</button> : null}
                          {t.state === "Paused" ? <button className="btn btn-ghost btn-small" onClick={() => action.mutate({ id: t.id, kind: "resume" })}>Відновити</button> : null}
                          <button className="btn btn-ghost btn-small" onClick={() => setEditing(t)}>Змінити</button>
                          <ConfirmButton className="btn btn-ghost btn-small" confirmText="Видалити?" onConfirm={() => action.mutate({ id: t.id, kind: "remove" })}>Видалити</ConfirmButton>
                        </>
                      ) : null}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : null}
      </Card>
      <p className="muted small">Створені шаблоном операції позначаються в списку транзакцій міткою «регулярний». Після відновлення призупиненого шаблону пропущені дати не дозаповнюються.</p>

      {editing ? <RecurringForm household={household} template={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} /> : null}
    </>
  );
}

const frequencies: { value: RecurrenceFrequency; label: string }[] = [
  { value: "Daily", label: "Дні" },
  { value: "Weekly", label: "Тижні" },
  { value: "Monthly", label: "Місяці" },
  { value: "Yearly", label: "Роки" },
];

function RecurringForm({ household, template, onClose }: { household: Household; template?: RecurringItem; onClose: () => void }) {
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const editing = template !== undefined;

  const [kind, setKind] = useState<CategoryKind>(template?.kind ?? "Expense");
  const [categoryId, setCategoryId] = useState(template?.categoryId ?? "");
  const [amount, setAmount] = useState(template ? String(template.amount) : "");
  const [currency, setCurrency] = useState(template?.currency ?? household.baseCurrency);
  const [frequency, setFrequency] = useState<RecurrenceFrequency>(template?.frequency ?? "Monthly");
  const [every, setEvery] = useState(String(template?.interval ?? 1));
  const [startsOn, setStartsOn] = useState(template?.startsOn ?? today());
  const [endsOn, setEndsOn] = useState(template?.endsOn ?? "");
  const [counterparty, setCounterparty] = useState(template?.counterparty ?? "");
  const [note, setNote] = useState(template?.note ?? "");
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(template?.paymentMethod ?? "Card");

  const save = useMutation({
    mutationFn: async () => {
      const common = {
        categoryId,
        amount: Number(amount.replace(",", ".")),
        currency: currency.trim().toUpperCase(),
        note: note.trim() || null,
        counterparty: counterparty.trim() || null,
        paymentMethod: kind === "Expense" ? paymentMethod : null,
      };
      if (editing) {
        await recurringApi.update(household.id, template.id, common);
        return null;
      }
      await recurringApi.create(household.id, { ...common, frequency, interval: Number(every), startsOn, endsOn: endsOn || null });
      // The server books occurrences only when templates are processed; catch up on dates already due right away.
      return startsOn <= today() ? recurringApi.process(household.id) : null;
    },
    onSuccess: async (processed) => {
      await queryClient.invalidateQueries({ queryKey: ["household", household.id] });
      const created = processed?.transactionsCreated ?? 0;
      toasts.show("success", editing ? "Шаблон змінено" : "Шаблон створено", created > 0 ? `Внесено операцій за минулі дати: ${created}.` : undefined);
      onClose();
    },
  });

  const options = sortAsTree((categories.data ?? []).filter((c) => c.kind === kind && !c.isArchived));

  return (
    <Modal title={editing ? "Зміна шаблону" : "Новий регулярний платіж"} onClose={onClose}>
      <form onSubmit={(e: FormEvent) => { e.preventDefault(); save.mutate(); }}>
        {editing ? null : (
          <Segmented value={kind} options={[{ value: "Expense", label: "Витрата" }, { value: "Income", label: "Дохід" }]} onChange={(k) => { setKind(k); setCategoryId(""); }} />
        )}
        <Field label="Категорія">
          {(id) => (
            <select id={id} value={categoryId} onChange={(e) => setCategoryId(e.target.value)} required>
              <option value="" disabled>Оберіть категорію</option>
              {options.map(({ category, depth }) => <option key={category.id} value={category.id}>{depth ? `— ${category.name}` : category.name}</option>)}
            </select>
          )}
        </Field>
        <div className="row">
          <Field label="Сума">{(id) => <input id={id} inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} required pattern="\d+([.,]\d{1,2})?" />}</Field>
          <Field label="Валюта">{(id) => <input id={id} value={currency} onChange={(e) => setCurrency(e.target.value)} required minLength={3} maxLength={3} className="narrow" />}</Field>
        </div>
        {editing ? (
          <p className="muted small">Розклад: {formatSchedule(template.frequency, template.interval)} з {formatDate(template.startsOn)}. Щоб змінити розклад, створіть новий шаблон.</p>
        ) : (
          <>
            <div className="row">
              <Field label="Кожні">{(id) => <input id={id} type="number" min={1} max={99} value={every} onChange={(e) => setEvery(e.target.value)} required className="narrow" />}</Field>
              <Field label="Одиниця">
                {(id) => (
                  <select id={id} value={frequency} onChange={(e) => setFrequency(e.target.value as RecurrenceFrequency)}>
                    {frequencies.map((f) => <option key={f.value} value={f.value}>{f.label}</option>)}
                  </select>
                )}
              </Field>
            </div>
            <div className="row">
              <Field label="Початок" hint="Не раніше ніж 12 місяців тому; операції за вже минулі дати буде внесено одразу після збереження.">{(id) => <input id={id} type="date" value={startsOn} onChange={(e) => setStartsOn(e.target.value)} required />}</Field>
              <Field label="Завершення (необов’язково)">{(id) => <input id={id} type="date" value={endsOn} onChange={(e) => setEndsOn(e.target.value)} />}</Field>
            </div>
          </>
        )}
        <div className="row">
          <Field label={kind === "Expense" ? "Отримувач" : "Джерело"}>{(id) => <input id={id} value={counterparty} onChange={(e) => setCounterparty(e.target.value)} maxLength={128} />}</Field>
          {kind === "Expense" ? (
            <Field label="Спосіб оплати">
              {(id) => (
                <select id={id} value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}>
                  {(Object.keys(paymentLabels) as PaymentMethod[]).map((m) => <option key={m} value={m}>{paymentLabels[m]}</option>)}
                </select>
              )}
            </Field>
          ) : null}
        </div>
        <Field label="Нотатка">{(id) => <input id={id} value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} />}</Field>
        <ErrorBox error={save.error} />
        <div className="form-actions">
          <button type="button" className="btn btn-ghost" onClick={onClose}>Скасувати</button>
          <button type="submit" className="btn btn-primary" disabled={save.isPending}>Зберегти</button>
        </div>
      </form>
    </Modal>
  );
}
