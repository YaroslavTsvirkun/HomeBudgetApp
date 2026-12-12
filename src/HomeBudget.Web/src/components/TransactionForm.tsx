import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { transactionsApi, type TransactionInput } from "../api/endpoints";
import { useCategories, useInvalidate } from "../api/queries";
import { BudgetState, CategoryKind, PaymentMethod, type Household, type Transaction } from "../api/types";
import { budgetStateLabels, formatMoney, formatPercent } from "../lib/format";
import { normalizeCurrency, optionalText, parseAmount } from "../lib/input";
import { today } from "../lib/period";
import { CategorySelect, KindSwitch, PaymentMethodSelect } from "./domain";
import { AmountInput, CurrencyInput, FormModal } from "./forms";
import { useToasts } from "./Toasts";
import { Field } from "./ui";

interface Props {
  household: Household;
  transaction?: Transaction;
  initialKind?: CategoryKind;
  onClose: () => void;
}

/** Records a new income or expense, or edits an existing transaction. */
export function TransactionForm({ household, transaction, initialKind = CategoryKind.Expense, onClose }: Props) {
  const invalidate = useInvalidate();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const editing = transaction !== undefined;

  const [kind, setKind] = useState<CategoryKind>(transaction?.kind ?? initialKind);
  const [categoryId, setCategoryId] = useState(transaction?.categoryId ?? "");
  const [amount, setAmount] = useState(transaction ? String(transaction.amount) : "");
  const [currency, setCurrency] = useState(transaction?.currency ?? household.baseCurrency);
  const [occurredOn, setOccurredOn] = useState(transaction?.occurredOn ?? today());
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(transaction?.paymentMethod ?? PaymentMethod.Card);
  const [counterparty, setCounterparty] = useState(transaction?.counterparty ?? "");
  const [note, setNote] = useState(transaction?.note ?? "");

  const save = useMutation({
    mutationFn: async () => {
      const input: TransactionInput = {
        kind,
        categoryId,
        amount: parseAmount(amount),
        currency: normalizeCurrency(currency),
        occurredOn,
        note: optionalText(note),
        counterparty: optionalText(counterparty),
        paymentMethod: kind === CategoryKind.Expense ? paymentMethod : null,
      };
      if (editing) {
        await transactionsApi.update(household.id, transaction.id, input);
        return null;
      }
      if (kind === CategoryKind.Income) {
        await transactionsApi.recordIncome(household.id, input);
        return null;
      }
      return (await transactionsApi.recordExpense(household.id, input)).budgetAlert;
    },
    onSuccess: async (alert) => {
      await invalidate.household(household.id);
      toasts.show("success", editing ? "Транзакцію змінено" : kind === CategoryKind.Income ? "Дохід внесено" : "Витрату внесено");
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

  return (
    <FormModal
      title={editing ? "Зміна транзакції" : "Нова транзакція"}
      onClose={onClose}
      onSubmit={() => save.mutate()}
      error={save.error}
      pending={save.isPending}
      submitLabel={editing ? "Зберегти" : "Внести"}
    >
      {editing ? null : <KindSwitch value={kind} onChange={(k) => { setKind(k); setCategoryId(""); }} />}

      <Field label="Категорія">
        {(id) => <CategorySelect id={id} categories={categories.data} kind={kind} value={categoryId} onChange={setCategoryId} placeholder="Оберіть категорію" required />}
      </Field>

      <div className="row">
        <Field label="Сума">{(id) => <AmountInput id={id} value={amount} onChange={setAmount} />}</Field>
        <Field label="Валюта">{(id) => <CurrencyInput id={id} value={currency} onChange={setCurrency} />}</Field>
        <Field label="Дата">{(id) => <input id={id} type="date" value={occurredOn} onChange={(e) => setOccurredOn(e.target.value)} required />}</Field>
      </div>

      <div className="row">
        <Field label={kind === CategoryKind.Expense ? "Отримувач" : "Джерело доходу"}>
          {(id) => <input id={id} value={counterparty} onChange={(e) => setCounterparty(e.target.value)} maxLength={128} />}
        </Field>
        {kind === CategoryKind.Expense ? (
          <Field label="Спосіб оплати">{(id) => <PaymentMethodSelect id={id} value={paymentMethod} onChange={setPaymentMethod} />}</Field>
        ) : null}
      </div>

      <Field label="Нотатка">{(id) => <textarea id={id} value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} rows={2} />}</Field>
    </FormModal>
  );
}
