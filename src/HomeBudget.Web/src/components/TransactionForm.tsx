import { useMutation } from "@tanstack/react-query";
import { transactionsApi, type TransactionInput } from "../api/endpoints";
import { useCategories, useInvalidate } from "../api/queries";
import { BudgetState, CategoryKind, PaymentMethod, type Household, type Transaction } from "../api/types";
import { budgetStateLabels, formatMoney, formatPercent } from "../lib/format";
import { today } from "../lib/period";
import { transactionFormSchema, type TransactionFormValues } from "../lib/validation";
import { CategorySelect, KindSwitch, PaymentMethodSelect } from "./domain";
import { AmountInput, CurrencyInput, FormModal, useForm } from "./forms";
import { useToasts } from "./Toasts";
import { Field } from "./ui";

interface Props {
  household: Household;
  transaction?: Transaction;
  initialKind?: CategoryKind;
  onClose: () => void;
}

/** Вносить новий дохід чи витрату або змінює наявну транзакцію. */
export function TransactionForm({ household, transaction, initialKind = CategoryKind.Expense, onClose }: Props) {
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const editing = transaction !== undefined;

  const save = useMutation({
    mutationFn: async (input: TransactionInput) => {
      if (editing) {
        await transactionsApi.update(household.id, transaction.id, input);
        return null;
      }
      if (input.kind === CategoryKind.Income) {
        await transactionsApi.recordIncome(household.id, input);
        return null;
      }
      return (await transactionsApi.recordExpense(household.id, input)).budgetAlert;
    },
    onSuccess: async (alert, input) => {
      await invalidate.household(household.id);
      toasts.show("success", editing ? "Транзакцію змінено" : input.kind === CategoryKind.Income ? "Дохід внесено" : "Витрату внесено");
      if (alert) {
        toasts.show(
          alert.state === BudgetState.Exceeded ? "error" : "warning",
          `Бюджет «${alert.categoryName}»: ${budgetStateLabels[alert.state].toLowerCase()}`,
          `Витрачено ${formatMoney(alert.spent, alert.currency)} з ${formatMoney(alert.limit, alert.currency)} (${formatPercent(alert.usedPercent)}), залишок ${formatMoney(alert.remaining, alert.currency)}.`,
        );
      }
      onClose();
    },
  });

  const form = useForm(
    transactionFormSchema(today()),
    (): TransactionFormValues => ({
      kind: transaction?.kind ?? initialKind,
      categoryId: transaction?.categoryId ?? "",
      amount: transaction ? String(transaction.amount) : "",
      currency: transaction?.currency ?? household.baseCurrency,
      occurredOn: transaction?.occurredOn ?? today(),
      paymentMethod: transaction?.paymentMethod ?? PaymentMethod.Card,
      counterparty: transaction?.counterparty ?? "",
      note: transaction?.note ?? "",
    }),
    (input) => save.mutate(input),
  );
  const { values, set, errors } = form;

  return (
    <FormModal
      title={editing ? "Зміна транзакції" : "Нова транзакція"}
      onClose={onClose}
      onSubmit={form.submit}
      error={save.error}
      pending={save.isPending}
      submitLabel={editing ? "Зберегти" : "Внести"}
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
        <Field label="Дата" error={errors.occurredOn}>
          {(id, aria) => <input id={id} type="date" value={values.occurredOn} onChange={(e) => set("occurredOn", e.target.value)} required {...aria} />}
        </Field>
      </div>

      <div className="row">
        <Field label={values.kind === CategoryKind.Expense ? "Отримувач" : "Джерело доходу"} error={errors.counterparty}>
          {(id, aria) => <input id={id} value={values.counterparty} onChange={(e) => set("counterparty", e.target.value)} maxLength={128} {...aria} />}
        </Field>
        {values.kind === CategoryKind.Expense ? (
          <Field label="Спосіб оплати">{(id) => <PaymentMethodSelect id={id} value={values.paymentMethod} onChange={(v) => set("paymentMethod", v)} />}</Field>
        ) : null}
      </div>

      <Field label="Нотатка" error={errors.note}>
        {(id, aria) => <textarea id={id} value={values.note} onChange={(e) => set("note", e.target.value)} maxLength={500} rows={2} {...aria} />}
      </Field>
    </FormModal>
  );
}
