import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { recurringApi, type RecurringInput } from "../api/endpoints";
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
import { AmountInput, CurrencyInput, EnumSelect, FormModal, useForm } from "../components/forms";
import { useToasts } from "../components/Toasts";
import { ActionButton, Badge, Card, ConfirmButton, DataTable, Field, Kpi, Money, Note, PageHeader, QueryState, SubText } from "../components/ui";
import { formatDate, formatSchedule, frequencyUnitLabels, kindLabels, templateStateLabels } from "../lib/format";
import { today } from "../lib/period";
import { recurringFormSchema, type RecurringFormValues } from "../lib/validation";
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
            cards
            head={
              <>
                <th>Категорія</th>
                <th>Контрагент</th>
                <th>Розклад</th>
                <th>Наступна дата</th>
                <th className="num">Сума</th>
                <th className="num">На місяць</th>
                <th>Стан</th>
                <th aria-label="Дії" />
              </>
            }
          >
            {list.data.templates.map((t) => (
              <tr key={t.id}>
                <td data-label="Категорія">{t.categoryName} <SubText>{kindLabels[t.kind]}</SubText></td>
                <td data-label="Контрагент">{t.counterparty ?? "—"}{t.note ? <SubText>{t.note}</SubText> : null}</td>
                <td data-label="Розклад">{formatSchedule(t.frequency, t.interval)}<SubText>з {formatDate(t.startsOn)}{t.endsOn ? ` по ${formatDate(t.endsOn)}` : ""}</SubText></td>
                <td data-label="Наступна дата">{t.state === TemplateState.Active ? formatDate(t.nextOccurrenceOn) : "—"}<SubText>виконано: {t.occurrenceCount}</SubText></td>
                <td data-label="Сума" className="num"><KindMoney kind={t.kind} amount={t.amount} currency={t.currency} /></td>
                <td data-label="На місяць" className="num"><Money amount={t.monthlyEquivalent} currency={t.currency} /></td>
                <td data-label="Стан"><Badge tone={stateTone[t.state]}>{templateStateLabels[t.state]}</Badge></td>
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

  const save = useMutation({
    mutationFn: async (input: RecurringInput) => {
      if (editing) {
        await recurringApi.update(household.id, template.id, {
          categoryId: input.categoryId,
          amount: input.amount,
          currency: input.currency,
          note: input.note,
          counterparty: input.counterparty,
          paymentMethod: input.paymentMethod,
        });
        return false;
      }
      await recurringApi.create(household.id, input);
      // Сервер вносить операції лише під час обробки шаблонів; дати, що вже настали, дозаповнюються після збереження.
      return input.startsOn <= today();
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

  const form = useForm(
    recurringFormSchema(today(), !editing),
    (): RecurringFormValues => ({
      kind: template?.kind ?? CategoryKind.Expense,
      categoryId: template?.categoryId ?? "",
      amount: template ? String(template.amount) : "",
      currency: template?.currency ?? household.baseCurrency,
      frequency: template?.frequency ?? RecurrenceFrequency.Monthly,
      every: String(template?.interval ?? 1),
      startsOn: template?.startsOn ?? today(),
      endsOn: template?.endsOn ?? "",
      counterparty: template?.counterparty ?? "",
      note: template?.note ?? "",
      paymentMethod: template?.paymentMethod ?? PaymentMethod.Card,
    }),
    (input) => save.mutate(input),
  );
  const { values, set, errors } = form;

  return (
    <FormModal
      title={editing ? "Зміна шаблону" : "Новий регулярний платіж"}
      onClose={onClose}
      onSubmit={form.submit}
      error={save.error}
      pending={save.isPending}
    >
      {editing ? null : <KindSwitch value={values.kind} onChange={(k) => { set("kind", k); set("categoryId", ""); }} />}
      <Field label="Категорія" error={errors.categoryId}>
        {(id, aria) => (
          <CategorySelect id={id} aria={aria} categories={categories.data} kind={values.kind} value={values.categoryId} onChange={(v) => set("categoryId", v)} placeholder="Оберіть категорію" required />
        )}
      </Field>
      <div className="row">
        <Field label="Сума" error={errors.amount}>{(id, aria) => <AmountInput id={id} aria={aria} value={values.amount} onChange={(v) => set("amount", v)} />}</Field>
        <Field label="Валюта" error={errors.currency}>{(id, aria) => <CurrencyInput id={id} aria={aria} value={values.currency} onChange={(v) => set("currency", v)} />}</Field>
      </div>
      {editing ? (
        <Note>Розклад: {formatSchedule(template.frequency, template.interval)} з {formatDate(template.startsOn)}. Щоб змінити розклад, створіть новий шаблон.</Note>
      ) : (
        <>
          <div className="row">
            <Field label="Кожні" error={errors.every}>
              {(id, aria) => <input id={id} type="number" inputMode="numeric" min={1} max={99} value={values.every} onChange={(e) => set("every", e.target.value)} required className="narrow" {...aria} />}
            </Field>
            <Field label="Одиниця">{(id) => <EnumSelect id={id} value={values.frequency} values={frequencies} labels={frequencyUnitLabels} onChange={(v) => set("frequency", v)} />}</Field>
          </div>
          <div className="row">
            <Field label="Початок" error={errors.startsOn} hint="Не раніше ніж 12 місяців тому; операції за вже минулі дати буде внесено одразу після збереження.">
              {(id, aria) => <input id={id} type="date" value={values.startsOn} onChange={(e) => set("startsOn", e.target.value)} required {...aria} />}
            </Field>
            <Field label="Завершення (необов’язково)" error={errors.endsOn}>
              {(id, aria) => <input id={id} type="date" value={values.endsOn} onChange={(e) => set("endsOn", e.target.value)} {...aria} />}
            </Field>
          </div>
        </>
      )}
      <div className="row">
        <Field label={values.kind === CategoryKind.Expense ? "Отримувач" : "Джерело"} error={errors.counterparty}>
          {(id, aria) => <input id={id} value={values.counterparty} onChange={(e) => set("counterparty", e.target.value)} maxLength={128} {...aria} />}
        </Field>
        {values.kind === CategoryKind.Expense ? (
          <Field label="Спосіб оплати">{(id) => <PaymentMethodSelect id={id} value={values.paymentMethod} onChange={(v) => set("paymentMethod", v)} />}</Field>
        ) : null}
      </div>
      <Field label="Нотатка" error={errors.note}>{(id, aria) => <input id={id} value={values.note} onChange={(e) => set("note", e.target.value)} maxLength={500} {...aria} />}</Field>
    </FormModal>
  );
}
