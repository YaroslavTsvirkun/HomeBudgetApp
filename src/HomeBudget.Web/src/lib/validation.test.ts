import { describe, expect, it } from "vitest";
import { CategoryKind, PaymentMethod, RecurrenceFrequency } from "../api/types";
import {
  budgetFormSchema,
  categoryFormSchema,
  fieldErrors,
  monthsBefore,
  recurringFormSchema,
  transactionFormSchema,
  type FieldErrors,
  type RecurringFormValues,
  type TransactionFormValues,
} from "./validation";

const today = "2026-12-12";

const transaction: TransactionFormValues = {
  kind: CategoryKind.Expense,
  categoryId: "0198a6b1-2c3d-7e4f-8a9b-0c1d2e3f4a5b",
  amount: "1 250,5",
  currency: " uah ",
  occurredOn: "2026-12-10",
  counterparty: "  ",
  note: " кава ",
  paymentMethod: PaymentMethod.Cash,
};

function errorsOf(result: { success: true } | { success: false; error: Parameters<typeof fieldErrors>[0] }): FieldErrors {
  return result.success ? {} : fieldErrors(result.error);
}

describe("transaction form", () => {
  const schema = transactionFormSchema(today);

  it("converts typed values to the API input", () => {
    expect(schema.parse(transaction)).toEqual({
      ...transaction,
      amount: 1250.5,
      currency: "UAH",
      counterparty: null,
      note: "кава",
    });
  });

  it("drops the payment method of an income", () => {
    expect(schema.parse({ ...transaction, kind: CategoryKind.Income }).paymentMethod).toBeNull();
  });

  it("reports one message per field", () => {
    const errors = errorsOf(schema.safeParse({ ...transaction, categoryId: "", amount: "", currency: "UA", occurredOn: "" }));
    expect(errors).toEqual({
      categoryId: "Оберіть категорію",
      amount: "Вкажіть суму",
      currency: "Код валюти — три латинські літери, наприклад UAH",
      occurredOn: "Вкажіть дату",
    });
  });

  it("rejects malformed and non-positive amounts", () => {
    expect(errorsOf(schema.safeParse({ ...transaction, amount: "12,345" })).amount).toMatch(/двома знаками/);
    expect(errorsOf(schema.safeParse({ ...transaction, amount: "abc" })).amount).toMatch(/двома знаками/);
    expect(errorsOf(schema.safeParse({ ...transaction, amount: "0" })).amount).toBe("Сума має бути більшою за нуль");
  });

  it("accepts tomorrow for time zones ahead of UTC, but not later dates", () => {
    expect(schema.safeParse({ ...transaction, occurredOn: "2026-12-13" }).success).toBe(true);
    expect(errorsOf(schema.safeParse({ ...transaction, occurredOn: "2026-12-14" })).occurredOn).toMatch(/майбутньому/);
    expect(errorsOf(schema.safeParse({ ...transaction, occurredOn: "1999-12-31" })).occurredOn).toMatch(/2000/);
  });

  it("limits the note length", () => {
    expect(errorsOf(schema.safeParse({ ...transaction, note: "x".repeat(501) })).note).toBe("Не більше 500 символів");
  });
});

describe("recurring form", () => {
  const values: RecurringFormValues = {
    kind: CategoryKind.Income,
    categoryId: "0198a6b1-2c3d-7e4f-8a9b-0c1d2e3f4a5b",
    amount: "30000",
    currency: "UAH",
    frequency: RecurrenceFrequency.Monthly,
    every: "1",
    startsOn: "2026-01-05",
    endsOn: "",
    counterparty: "Роботодавець",
    note: "",
    paymentMethod: PaymentMethod.Card,
  };

  it("builds the schedule of a new template", () => {
    expect(recurringFormSchema(today, true).parse(values)).toMatchObject({ interval: 1, endsOn: null, paymentMethod: null, amount: 30000 });
  });

  it("checks the interval, the start and the end of a new template", () => {
    const errors = errorsOf(recurringFormSchema(today, true).safeParse({ ...values, every: "0", startsOn: "2025-12-11" }));
    expect(errors.every).toBe("Ціле число від 1 до 99");
    expect(errors.startsOn).toMatch(/12 місяців/);
    expect(errorsOf(recurringFormSchema(today, true).safeParse({ ...values, endsOn: "2026-01-04" })).endsOn).toBe("Завершення не може бути раніше початку");
    // Порядок дат перевіряється, навіть коли інші поля ще не заповнені.
    expect(errorsOf(recurringFormSchema(today, true).safeParse({ ...values, amount: "", endsOn: "2026-01-04" })).endsOn).toBe("Завершення не може бути раніше початку");
  });

  it("leaves the schedule of an existing template alone", () => {
    expect(recurringFormSchema(today, false).safeParse({ ...values, startsOn: "2020-01-01", every: "5" }).success).toBe(true);
  });

  it("goes back whole months, clamping to the shorter month like the server", () => {
    expect(monthsBefore("2026-12-12", 12)).toBe("2025-12-12");
    expect(monthsBefore("2026-03-31", 1)).toBe("2026-02-28");
  });
});

describe("budget and category forms", () => {
  it("requires a category only for a new budget", () => {
    const values = { categoryId: "", limit: "5000", currency: "UAH", threshold: "80" };
    expect(errorsOf(budgetFormSchema(true).safeParse(values)).categoryId).toBe("Оберіть категорію витрат");
    expect(budgetFormSchema(false).parse(values)).toEqual({ categoryId: "", limit: 5000, currency: "UAH", alertThresholdPercent: 80 });
  });

  it("trims the category name and turns empty choices into null", () => {
    expect(categoryFormSchema(CategoryKind.Expense).parse({ name: "  Продукти ", parent: "", color: "#2f6f5e", icon: "" }))
      .toEqual({ name: "Продукти", kind: CategoryKind.Expense, parentId: null, color: "#2f6f5e", icon: null });
    expect(errorsOf(categoryFormSchema(CategoryKind.Expense).safeParse({ name: "   ", parent: "", color: "#000000", icon: "" })).name).toBe("Вкажіть назву");
  });
});
