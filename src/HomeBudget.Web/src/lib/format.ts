import type {
  AuditAction,
  BudgetState,
  CategoryKind,
  HouseholdRole,
  PaymentMethod,
  RecurrenceFrequency,
  TemplateState,
} from "../api/types";

const LOCALE = "uk-UA";

/** Formats an amount with its ISO currency code, e.g. "1 250,50 грн". */
export function formatMoney(amount: number, currency: string): string {
  try {
    return new Intl.NumberFormat(LOCALE, { style: "currency", currency, minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount);
  } catch {
    return `${formatNumber(amount)} ${currency}`;
  }
}

export function formatNumber(value: number, fractionDigits = 2): string {
  return new Intl.NumberFormat(LOCALE, { minimumFractionDigits: fractionDigits, maximumFractionDigits: fractionDigits }).format(value);
}

export function formatPercent(value: number | null | undefined): string {
  return value === null || value === undefined ? "—" : `${formatNumber(value, 1)} %`;
}

/** "2026-12-05" → "05.12.2026" without time-zone shifts. */
export function formatDate(isoDate: string | null | undefined): string {
  if (!isoDate) {
    return "—";
  }
  const [year, month, day] = isoDate.slice(0, 10).split("-");
  return `${day}.${month}.${year}`;
}

export function formatDateTime(iso: string): string {
  return new Intl.DateTimeFormat(LOCALE, { dateStyle: "short", timeStyle: "short" }).format(new Date(iso));
}

const monthNames = ["січ", "лют", "бер", "кві", "тра", "чер", "лип", "сер", "вер", "жов", "лис", "гру"];
const monthNamesFull = [
  "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
  "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень",
];

/** "2026-12" → "гру 2026" (short) or "Грудень 2026" (long). */
export function formatMonth(month: string, long = false): string {
  const [year, number] = month.split("-");
  const index = Number(number) - 1;
  const names = long ? monthNamesFull : monthNames;
  return `${names[index] ?? number} ${year}`;
}

export const kindLabels: Record<CategoryKind, string> = { Income: "Дохід", Expense: "Витрата" };
export const kindPluralLabels: Record<CategoryKind, string> = { Income: "Доходи", Expense: "Витрати" };

export const roleLabels: Record<HouseholdRole, string> = { Owner: "Власник", Member: "Учасник", Viewer: "Спостерігач" };

export const paymentLabels: Record<PaymentMethod, string> = {
  Cash: "Готівка",
  Card: "Картка",
  BankTransfer: "Переказ",
  Other: "Інше",
};

export const budgetStateLabels: Record<BudgetState, string> = {
  WithinLimit: "У межах",
  NearLimit: "Біля ліміту",
  Exceeded: "Перевищено",
};

export const templateStateLabels: Record<TemplateState, string> = {
  Active: "Активний",
  Paused: "Призупинено",
  Completed: "Завершено",
};

export const auditActionLabels: Record<AuditAction, string> = {
  Created: "Створено",
  Updated: "Змінено",
  Deleted: "Видалено",
};

const frequencyUnits: Record<RecurrenceFrequency, [string, string, string]> = {
  Daily: ["день", "дні", "днів"],
  Weekly: ["тиждень", "тижні", "тижнів"],
  Monthly: ["місяць", "місяці", "місяців"],
  Yearly: ["рік", "роки", "років"],
};

const frequencySingle: Record<RecurrenceFrequency, string> = {
  Daily: "Щодня",
  Weekly: "Щотижня",
  Monthly: "Щомісяця",
  Yearly: "Щороку",
};

/** Ukrainian plural form: 1 місяць, 2 місяці, 5 місяців. */
export function plural(count: number, forms: [string, string, string]): string {
  const mod10 = count % 10;
  const mod100 = count % 100;
  if (mod10 === 1 && mod100 !== 11) {
    return forms[0];
  }
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) {
    return forms[1];
  }
  return forms[2];
}

/** "Щомісяця" for interval 1, "Кожні 3 місяці" otherwise. */
export function formatSchedule(frequency: RecurrenceFrequency, interval: number): string {
  if (interval === 1) {
    return frequencySingle[frequency];
  }
  return `Кожні ${interval} ${plural(interval, frequencyUnits[frequency])}`;
}
