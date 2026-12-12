// Схеми форм: поля зберігаються рядками, як їх вводить користувач, а схема перевіряє їх і перетворює на значення для API.
// Правила повторюють перевірки сервера, щоб очевидні помилки показувалися біля поля одразу; остаточно перевіряє сервер.

import { z } from "zod";
import { CategoryKind, PaymentMethod, RecurrenceFrequency } from "../api/types";
import type { CategoryInput, RecurringInput, TransactionInput } from "../api/endpoints";
import { normalizeCurrency, optionalText, parseAmount } from "./input";
import { addMonths, monthOf, monthPeriod, toIsoDate } from "./period";

/** Помилки форми за назвами полів: для кожного поля лише перша. */
export type FieldErrors = Readonly<Partial<Record<string, string>>>;

export function fieldErrors(error: z.ZodError): FieldErrors {
  const errors: Partial<Record<string, string>> = {};
  for (const issue of error.issues) {
    const field = issue.path[0];
    if (typeof field === "string" && errors[field] === undefined) {
      errors[field] = issue.message;
    }
  }
  return errors;
}

// ---------- поля ----------

const amountPattern = /^\d+([.,]\d{1,2})?$/;

/** Додатна сума з не більш ніж двома знаками після коми; пробіли між розрядами дозволені. */
export function amountField(emptyMessage = "Вкажіть суму") {
  return z.string().transform((raw, ctx) => {
    const value = raw.replace(/\s/g, "");
    if (value === "") {
      ctx.addIssue({ code: "custom", message: emptyMessage });
      return z.NEVER;
    }
    if (!amountPattern.test(value)) {
      ctx.addIssue({ code: "custom", message: "Введіть число з не більш ніж двома знаками після коми, наприклад 1250,50" });
      return z.NEVER;
    }
    const amount = parseAmount(value);
    if (amount <= 0) {
      ctx.addIssue({ code: "custom", message: "Сума має бути більшою за нуль" });
      return z.NEVER;
    }
    return amount;
  });
}

/** Трилітерний код ISO 4217; регістр і пробіли не мають значення. */
export const currencyField = z
  .string()
  .transform(normalizeCurrency)
  .refine((value) => /^[A-Z]{3}$/.test(value), "Код валюти — три латинські літери, наприклад UAH");

/** Обов'язковий вибір зі списку: порожній рядок означає, що нічого не обрано. */
export function choiceField(message: string) {
  return z.string().min(1, message);
}

/** Необов'язковий текст: порожнє поле стає null. */
export function textField(maxLength: number) {
  return z.string().max(maxLength, `Не більше ${maxLength} символів`).transform(optionalText);
}

/** Дата "yyyy-MM-dd" з поля type="date". */
export function dateField(message = "Вкажіть дату") {
  return z.string().refine((value) => z.iso.date().safeParse(value).success, message);
}

const intervalField = z
  .string()
  .refine((value) => /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 99, "Ціле число від 1 до 99");

/** Дата, на задану кількість місяців раніша; день обрізається до кінця коротшого місяця, як AddMonths на сервері. */
export function monthsBefore(isoDate: string, months: number): string {
  const month = addMonths(monthOf(isoDate), -months);
  const lastDay = monthPeriod(month).to;
  const sameDay = `${month}-${isoDate.slice(8, 10)}`;
  return sameDay > lastDay ? lastDay : sameDay;
}

function nextDay(isoDate: string): string {
  const [year = 0, month = 1, day = 1] = isoDate.split("-").map(Number);
  return toIsoDate(new Date(year, month - 1, day + 1));
}

// ---------- форми ----------

/** Найраніша дата операції на сервері (захищає від описок на кшталт 0202 року). */
const earliestTransactionDate = "2000-01-01";

export interface TransactionFormValues {
  kind: CategoryKind;
  categoryId: string;
  amount: string;
  currency: string;
  occurredOn: string;
  counterparty: string;
  note: string;
  paymentMethod: PaymentMethod;
}

/** Транзакція фіксує факт, тож її дата не може бути в майбутньому (з запасом в один день на часові пояси). */
export function transactionFormSchema(today: string): z.ZodType<TransactionInput, TransactionFormValues> {
  return z
    .object({
      kind: z.enum(CategoryKind),
      categoryId: choiceField("Оберіть категорію"),
      amount: amountField(),
      currency: currencyField,
      occurredOn: dateField()
        .refine((value) => value >= earliestTransactionDate, "Дата не може бути раніше 01.01.2000")
        .refine((value) => value <= nextDay(today), "Дата не може бути в майбутньому; для запланованих платежів створіть регулярний платіж"),
      counterparty: textField(128),
      note: textField(500),
      paymentMethod: z.enum(PaymentMethod),
    })
    .transform((v) => ({ ...v, paymentMethod: v.kind === CategoryKind.Expense ? v.paymentMethod : null }));
}

export interface RecurringFormValues {
  kind: CategoryKind;
  categoryId: string;
  amount: string;
  currency: string;
  frequency: RecurrenceFrequency;
  every: string;
  startsOn: string;
  endsOn: string;
  counterparty: string;
  note: string;
  paymentMethod: PaymentMethod;
}

/** Найдальша дата в минулому, з якої сервер дозволяє почати шаблон. */
const maxBackfillMonths = 12;

/** Розклад перевіряється лише для нового шаблону: розклад наявного не змінюється. */
export function recurringFormSchema(today: string, withSchedule: boolean): z.ZodType<RecurringInput, RecurringFormValues> {
  const earliestStart = monthsBefore(today, maxBackfillMonths);
  return z
    .object({
      kind: z.enum(CategoryKind),
      categoryId: choiceField("Оберіть категорію"),
      amount: amountField(),
      currency: currencyField,
      frequency: z.enum(RecurrenceFrequency),
      every: withSchedule ? intervalField : z.string(),
      startsOn: withSchedule
        ? dateField("Вкажіть дату початку").refine((value) => value >= earliestStart, "Початок не може бути раніше ніж 12 місяців тому")
        : z.string(),
      endsOn: withSchedule ? z.string().refine((value) => value === "" || z.iso.date().safeParse(value).success, "Вкажіть коректну дату") : z.string(),
      counterparty: textField(128),
      note: textField(500),
      paymentMethod: z.enum(PaymentMethod),
    })
    .refine((v) => !withSchedule || v.endsOn === "" || v.endsOn >= v.startsOn, {
      message: "Завершення не може бути раніше початку",
      path: ["endsOn"],
      // Порівнюємо дати, щойно обидві коректні, не чекаючи на решту полів форми.
      when: (payload) => payload.issues.every((issue) => issue.path?.[0] !== "startsOn" && issue.path?.[0] !== "endsOn"),
    })
    .transform((v) => ({
      categoryId: v.categoryId,
      amount: v.amount,
      currency: v.currency,
      frequency: v.frequency,
      interval: Number(v.every),
      startsOn: v.startsOn,
      endsOn: v.endsOn || null,
      note: v.note,
      counterparty: v.counterparty,
      paymentMethod: v.kind === CategoryKind.Expense ? v.paymentMethod : null,
    }));
}

export interface BudgetFormValues {
  categoryId: string;
  limit: string;
  currency: string;
  threshold: string;
}

export interface BudgetInput {
  categoryId: string;
  limit: number;
  currency: string;
  alertThresholdPercent: number;
}

/** Категорію обирають лише для нового ліміту. */
export function budgetFormSchema(withCategory: boolean): z.ZodType<BudgetInput, BudgetFormValues> {
  return z
    .object({
      categoryId: withCategory ? choiceField("Оберіть категорію витрат") : z.string(),
      limit: amountField("Вкажіть ліміт"),
      currency: currencyField,
      threshold: z.string().refine((value) => /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 100, "Поріг — від 1 до 100 %"),
    })
    .transform((v) => ({ categoryId: v.categoryId, limit: v.limit, currency: v.currency, alertThresholdPercent: Number(v.threshold) }));
}

export interface CategoryFormValues {
  name: string;
  parent: string;
  color: string;
  icon: string;
}

export function categoryFormSchema(kind: CategoryKind): z.ZodType<CategoryInput, CategoryFormValues> {
  return z
    .object({
      name: z.string().trim().min(1, "Вкажіть назву").max(64, "Не більше 64 символів"),
      parent: z.string(),
      color: z.string(),
      icon: textField(32),
    })
    .transform((v) => ({ name: v.name, kind, parentId: v.parent || null, color: v.color, icon: v.icon }));
}
