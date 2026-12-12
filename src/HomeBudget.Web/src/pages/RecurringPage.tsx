import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { recurringApi } from "../api/endpoints";
import { useCategories, useInvalidate, useRecurring } from "../api/queries";
import {
  CategoryKind,
  PaymentMethod,
  RecurrenceFrequency,
  TemplateState,
  type Household,
  type RecurringItem,
} from "../api/types";
import { CategorySelect, KindMoney, KindSwitch, PaymentMethodSelect } from "../components/domain";
import { AmountInput, CurrencyInput, EnumSelect, FormModal } from "../components/forms";
import { useToasts } from "../components/Toasts";
import { ActionButton, Badge, Card, ConfirmButton, DataTable, Field, Kpi, Money, Note, PageHeader, QueryState, SubText } from "../components/ui";
import { formatDate, formatSchedule, frequencyUnitLabels, kindLabels, templateStateLabels } from "../lib/format";
import { normalizeCurrency, optionalText, parseAmount } from "../lib/input";
import { today } from "../lib/period";
import { useAccount } from "../session/SessionContext";
import { useHousehold } from "../session/household";

const stateTone: Record<TemplateState, "good" | "warn" | "neutral"> = { [TemplateState.Active]: "good", [TemplateState.Paused]: "warn", [TemplateState.Completed]: "neutral" };

const frequencies = Object.values(RecurrenceFrequency);

type TemplateAction = "pause" | "resume" | "remove";

const actionToasts: Record<TemplateAction, string> = { pause: "Шаблон призупинено", resume: "Шаблон відновлено", remove: "Шаблон видалено" };

export function RecurringPage() {
  const { household, canWrite, canManage } = useHousehold();
  const account = useAccount();
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const [editing, setEditing] = useState<RecurringItem | "new" | null>(null);

  const list = useRecurring(household.id);

  const action = useMutation({
    mutationFn: ({ id, kind }: { id: string; kind: TemplateAction }) => recurringApi[kind](household.id, id),
    onSuccess: async (_, { kind }) => {
      await invalidate.household(household.id);
      toasts.show("success", actionToasts[kind]);
    },
    onError: toasts.failed("Не вдалося виконати дію"),
  });
  const process = useMutation({
    mutationFn: () => recurringApi.process(household.id),
    onSuccess: async (r) => {
      await invalidate.household(household.id);
      toasts.show("success", r.transactionsCreated > 0 ? `Створено транзакцій: ${r.transactionsCreated}` : "Належних платежів немає",
        r.templatesPaused > 0 ? `Призупинено шаблонів з архівними категоріями: ${r.templatesPaused}.` : undefined);
    },
    onError: toasts.failed("Не вдалося згенерувати"),
  });

  const canEdit = (t: RecurringItem) => canWrite && (canManage || t.ownerId === account.id);
  /** Шаблон, для якого ще виконується пауза, відновлення чи видалення; його кнопки чекають на результат. */
  const busy = (t: RecurringItem) => action.isPending && action.variables.id === t.id;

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
            <Kpi
              key={m.currency}
              label={`Щомісячне навантаження, ${m.currency}`}
              hint={<>доходи <Money amount={m.incomes} currency={m.currency} /> · витрати <Money amount={m.expenses} currency={m.currency} /></>}
            >
              <Money amount={m.net} currency={m.currency} signed />
            </Kpi>
          ))}
        </div>
      ) : null}

      <Card>
        <QueryState
          query={list}
          isEmpty={(d) => d.templates.length === 0}
          empty="Шаблонів ще немає. Додайте оренду, комунальні платежі, підписки чи зарплату — і вони вноситимуться самі."
        />
        {list.data && list.data.templates.length > 0 ? (
          <DataTable
            head={
              <>
                <th>Категорія</th>
                <th>Контрагент</th>
                <th>Розклад</th>
                <th>Наступна дата</th>
                <th className="num">Сума</th>
                <th className="num">На місяць</th>
                <th>Стан</th>
                <th />
              </>
            }
          >
            {list.data.templates.map((t) => (
              <tr key={t.id}>
                <td>{t.categoryName} <SubText>{kindLabels[t.kind]}</SubText></td>
                <td>{t.counterparty ?? "—"}{t.note ? <SubText>{t.note}</SubText> : null}</td>
                <td>{formatSchedule(t.frequency, t.interval)}<SubText>з {formatDate(t.startsOn)}{t.endsOn ? ` по ${formatDate(t.endsOn)}` : ""}</SubText></td>
                <td>{t.state === TemplateState.Active ? formatDate(t.nextOccurrenceOn) : "—"}<SubText>виконано: {t.occurrenceCount}</SubText></td>
                <td className="num"><KindMoney kind={t.kind} amount={t.amount} currency={t.currency} /></td>
                <td className="num"><Money amount={t.monthlyEquivalent} currency={t.currency} /></td>
                <td><Badge tone={stateTone[t.state]}>{templateStateLabels[t.state]}</Badge></td>
                <td className="actions">
                  {canEdit(t) ? (
                    <>
                      {t.state === TemplateState.Active ? <ActionButton onClick={() => action.mutate({ id: t.id, kind: "pause" })} disabled={busy(t)}>Пауза</ActionButton> : null}
                      {t.state === TemplateState.Paused ? <ActionButton onClick={() => action.mutate({ id: t.id, kind: "resume" })} disabled={busy(t)}>Відновити</ActionButton> : null}
                      <ActionButton onClick={() => setEditing(t)} disabled={busy(t)}>Змінити</ActionButton>
                      <ConfirmButton confirmText="Видалити?" onConfirm={() => action.mutate({ id: t.id, kind: "remove" })} disabled={busy(t)}>Видалити</ConfirmButton>
                    </>
                  ) : null}
                </td>
              </tr>
            ))}
          </DataTable>
        ) : null}
      </Card>
      <Note>Створені шаблоном операції позначаються в списку транзакцій міткою «регулярний». Після відновлення призупиненого шаблону пропущені дати не дозаповнюються.</Note>

      {editing ? <RecurringForm household={household} template={editing === "new" ? undefined : editing} onClose={() => setEditing(null)} /> : null}
    </>
  );
}

function RecurringForm({ household, template, onClose }: { household: Household; template?: RecurringItem; onClose: () => void }) {
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const editing = template !== undefined;

  const [kind, setKind] = useState<CategoryKind>(template?.kind ?? CategoryKind.Expense);
  const [categoryId, setCategoryId] = useState(template?.categoryId ?? "");
  const [amount, setAmount] = useState(template ? String(template.amount) : "");
  const [currency, setCurrency] = useState(template?.currency ?? household.baseCurrency);
  const [frequency, setFrequency] = useState<RecurrenceFrequency>(template?.frequency ?? RecurrenceFrequency.Monthly);
  const [every, setEvery] = useState(String(template?.interval ?? 1));
  const [startsOn, setStartsOn] = useState(template?.startsOn ?? today());
  const [endsOn, setEndsOn] = useState(template?.endsOn ?? "");
  const [counterparty, setCounterparty] = useState(template?.counterparty ?? "");
  const [note, setNote] = useState(template?.note ?? "");
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(template?.paymentMethod ?? PaymentMethod.Card);

  const save = useMutation({
    mutationFn: async () => {
      const common = {
        categoryId,
        amount: parseAmount(amount),
        currency: normalizeCurrency(currency),
        note: optionalText(note),
        counterparty: optionalText(counterparty),
        paymentMethod: kind === CategoryKind.Expense ? paymentMethod : null,
      };
      if (editing) {
        await recurringApi.update(household.id, template.id, common);
        return false;
      }
      await recurringApi.create(household.id, { ...common, frequency, interval: Number(every), startsOn, endsOn: endsOn || null });
      // Сервер вносить операції лише під час обробки шаблонів; дати, що вже настали, дозаповнюються після збереження.
      return startsOn <= today();
    },
    onSuccess: async (catchUp) => {
      // Тут шаблон уже збережено: спершу закриваємо форму, щоб збій дозаповнення не призвів до повторного збереження.
      onClose();
      toasts.show("success", editing ? "Шаблон змінено" : "Шаблон створено");
      if (catchUp) {
        try {
          const processed = await recurringApi.process(household.id);
          if (processed.transactionsCreated > 0) {
            toasts.show("success", `Внесено операцій за минулі дати: ${processed.transactionsCreated}`);
          }
        } catch (error) {
          toasts.show(
            "warning",
            "Не вдалося внести операції за минулі дати",
            `${error instanceof Error ? error.message : String(error)} Натисніть «Згенерувати належні», щоб повторити.`,
          );
        }
      }
      await invalidate.household(household.id);
    },
  });

  return (
    <FormModal
      title={editing ? "Зміна шаблону" : "Новий регулярний платіж"}
      onClose={onClose}
      onSubmit={() => save.mutate()}
      error={save.error}
      pending={save.isPending}
    >
      {editing ? null : <KindSwitch value={kind} onChange={(k) => { setKind(k); setCategoryId(""); }} />}
      <Field label="Категорія">
        {(id) => <CategorySelect id={id} categories={categories.data} kind={kind} value={categoryId} onChange={setCategoryId} placeholder="Оберіть категорію" required />}
      </Field>
      <div className="row">
        <Field label="Сума">{(id) => <AmountInput id={id} value={amount} onChange={setAmount} />}</Field>
        <Field label="Валюта">{(id) => <CurrencyInput id={id} value={currency} onChange={setCurrency} />}</Field>
      </div>
      {editing ? (
        <Note>Розклад: {formatSchedule(template.frequency, template.interval)} з {formatDate(template.startsOn)}. Щоб змінити розклад, створіть новий шаблон.</Note>
      ) : (
        <>
          <div className="row">
            <Field label="Кожні">{(id) => <input id={id} type="number" min={1} max={99} value={every} onChange={(e) => setEvery(e.target.value)} required className="narrow" />}</Field>
            <Field label="Одиниця">{(id) => <EnumSelect id={id} value={frequency} values={frequencies} labels={frequencyUnitLabels} onChange={setFrequency} />}</Field>
          </div>
          <div className="row">
            <Field label="Початок" hint="Не раніше ніж 12 місяців тому; операції за вже минулі дати буде внесено одразу після збереження.">{(id) => <input id={id} type="date" value={startsOn} onChange={(e) => setStartsOn(e.target.value)} required />}</Field>
            <Field label="Завершення (необов’язково)">{(id) => <input id={id} type="date" value={endsOn} onChange={(e) => setEndsOn(e.target.value)} />}</Field>
          </div>
        </>
      )}
      <div className="row">
        <Field label={kind === CategoryKind.Expense ? "Отримувач" : "Джерело"}>{(id) => <input id={id} value={counterparty} onChange={(e) => setCounterparty(e.target.value)} maxLength={128} />}</Field>
        {kind === CategoryKind.Expense ? (
          <Field label="Спосіб оплати">{(id) => <PaymentMethodSelect id={id} value={paymentMethod} onChange={setPaymentMethod} />}</Field>
        ) : null}
      </div>
      <Field label="Нотатка">{(id) => <input id={id} value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} />}</Field>
    </FormModal>
  );
}
