import { useMemo, useState, type FormEvent } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { transactionsApi, type TransactionInput } from "../api/endpoints";
import type { CategoryKind, Household, PaymentMethod, Transaction } from "../api/types";
import { budgetStateLabels, formatMoney, formatPercent, paymentLabels } from "../lib/format";
import { today } from "../lib/period";
import { sortAsTree, useCategories } from "../session/household";
import { useToasts } from "./Toasts";
import { ErrorBox, Field, Modal, Segmented } from "./ui";

interface Props {
  household: Household;
  transaction?: Transaction;
  initialKind?: CategoryKind;
  onClose: () => void;
}

/** Records a new income or expense, or edits an existing transaction. */
export function TransactionForm({ household, transaction, initialKind = "Expense", onClose }: Props) {
  const queryClient = useQueryClient();
  const toasts = useToasts();
  const categories = useCategories(household.id);
  const editing = transaction !== undefined;

  const [kind, setKind] = useState<CategoryKind>(transaction?.kind ?? initialKind);
  const [categoryId, setCategoryId] = useState(transaction?.categoryId ?? "");
  const [amount, setAmount] = useState(transaction ? String(transaction.amount) : "");
  const [currency, setCurrency] = useState(transaction?.currency ?? household.baseCurrency);
  const [occurredOn, setOccurredOn] = useState(transaction?.occurredOn ?? today());
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(transaction?.paymentMethod ?? "Card");
  const [counterparty, setCounterparty] = useState(transaction?.counterparty ?? "");
  const [note, setNote] = useState(transaction?.note ?? "");

  const options = useMemo(
    () => sortAsTree((categories.data ?? []).filter((c) => c.kind === kind && !c.isArchived)),
    [categories.data, kind],
  );

  const save = useMutation({
    mutationFn: async () => {
      const input: TransactionInput = {
        kind,
        categoryId,
        amount: Number(amount.replace(",", ".")),
        currency: currency.trim().toUpperCase(),
        occurredOn,
        note: note.trim() || null,
        counterparty: counterparty.trim() || null,
        paymentMethod: kind === "Expense" ? paymentMethod : null,
      };
      if (editing) {
        await transactionsApi.update(household.id, transaction.id, input);
        return null;
      }
      if (kind === "Income") {
        await transactionsApi.recordIncome(household.id, input);
        return null;
      }
      return (await transactionsApi.recordExpense(household.id, input)).budgetAlert;
    },
    onSuccess: async (alert) => {
      await queryClient.invalidateQueries({ queryKey: ["household", household.id] });
      toasts.show("success", editing ? "Транзакцію змінено" : kind === "Income" ? "Дохід внесено" : "Витрату внесено");
      if (alert) {
        toasts.show(
          alert.state === "Exceeded" ? "error" : "warning",
          `Бюджет «${alert.categoryName}»: ${budgetStateLabels[alert.state].toLowerCase()}`,
          `Витрачено ${formatMoney(alert.spent, alert.currency)} з ${formatMoney(alert.limit, alert.currency)} (${formatPercent(alert.usedPercent)}), залишок ${formatMoney(alert.remaining, alert.currency)}.`,
        );
      }
      onClose();
    },
  });

  return (
    <Modal title={editing ? "Зміна транзакції" : "Нова транзакція"} onClose={onClose}>
      <form onSubmit={(e: FormEvent) => { e.preventDefault(); save.mutate(); }}>
        {editing ? null : (
          <Segmented
            value={kind}
            options={[{ value: "Expense", label: "Витрата" }, { value: "Income", label: "Дохід" }]}
            onChange={(k) => { setKind(k); setCategoryId(""); }}
          />
        )}

        <Field label="Категорія">
          {(id) => (
            <select id={id} value={categoryId} onChange={(e) => setCategoryId(e.target.value)} required>
              <option value="" disabled>Оберіть категорію</option>
              {options.map(({ category, depth }) => (
                <option key={category.id} value={category.id}>{depth ? `— ${category.name}` : category.name}</option>
              ))}
            </select>
          )}
        </Field>

        <div className="row">
          <Field label="Сума">{(id) => <input id={id} inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} required pattern="\d+([.,]\d{1,2})?" placeholder="0,00" />}</Field>
          <Field label="Валюта">{(id) => <input id={id} value={currency} onChange={(e) => setCurrency(e.target.value)} required minLength={3} maxLength={3} className="narrow" />}</Field>
          <Field label="Дата">{(id) => <input id={id} type="date" value={occurredOn} onChange={(e) => setOccurredOn(e.target.value)} required />}</Field>
        </div>

        {kind === "Expense" ? (
          <div className="row">
            <Field label="Спосіб оплати">
              {(id) => (
                <select id={id} value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}>
                  {(Object.keys(paymentLabels) as PaymentMethod[]).map((m) => <option key={m} value={m}>{paymentLabels[m]}</option>)}
                </select>
              )}
            </Field>
            <Field label="Отримувач">{(id) => <input id={id} value={counterparty} onChange={(e) => setCounterparty(e.target.value)} maxLength={128} />}</Field>
          </div>
        ) : (
          <Field label="Джерело доходу">{(id) => <input id={id} value={counterparty} onChange={(e) => setCounterparty(e.target.value)} maxLength={128} />}</Field>
        )}

        <Field label="Нотатка">{(id) => <textarea id={id} value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} rows={2} />}</Field>

        <ErrorBox error={save.error} />
        <div className="form-actions">
          <button type="button" className="btn btn-ghost" onClick={onClose}>Скасувати</button>
          <button type="submit" className="btn btn-primary" disabled={save.isPending}>{editing ? "Зберегти" : "Внести"}</button>
        </div>
      </form>
    </Modal>
  );
}
