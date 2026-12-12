import {
  AuditAction,
  BudgetState,
  CategoryKind,
  HouseholdRole,
  PaymentMethod,
  RecurrenceFrequency,
  TemplateState,
} from "../api/types";

const LOCALE = "uk-UA";

/** Форматує суму з кодом валюти ISO, наприклад «1 250,50 грн». */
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

/** "2026-12-05" → "05.12.2026" без зсуву через часовий пояс. */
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

/** "2026-12" → "гру 2026" (коротко) або "Грудень 2026" (повністю). */
export function formatMonth(month: string, long = false): string {
  const [year, number] = month.split("-");
  const index = Number(number) - 1;
  const names = long ? monthNamesFull : monthNames;
  return `${names[index] ?? number} ${year}`;
}

export const kindLabels: Record<CategoryKind, string> = { [CategoryKind.Income]: "Дохід", [CategoryKind.Expense]: "Витрата" };
export const kindPluralLabels: Record<CategoryKind, string> = { [CategoryKind.Income]: "Доходи", [CategoryKind.Expense]: "Витрати" };

export const roleLabels: Record<HouseholdRole, string> = { [HouseholdRole.Owner]: "Власник", [HouseholdRole.Member]: "Учасник", [HouseholdRole.Viewer]: "Спостерігач" };

export const paymentLabels: Record<PaymentMethod, string> = {
  [PaymentMethod.Cash]: "Готівка",
  [PaymentMethod.Card]: "Картка",
  [PaymentMethod.BankTransfer]: "Переказ",
  [PaymentMethod.Other]: "Інше",
};

export const budgetStateLabels: Record<BudgetState, string> = {
  [BudgetState.WithinLimit]: "У межах",
  [BudgetState.NearLimit]: "Біля ліміту",
  [BudgetState.Exceeded]: "Перевищено",
};

export const templateStateLabels: Record<TemplateState, string> = {
  [TemplateState.Active]: "Активний",
  [TemplateState.Paused]: "Призупинено",
  [TemplateState.Completed]: "Завершено",
};

export const auditActionLabels: Record<AuditAction, string> = {
  [AuditAction.Created]: "Створено",
  [AuditAction.Updated]: "Змінено",
  [AuditAction.Deleted]: "Видалено",
};

/** Назви одиниць для полів «кожні N …». */
export const frequencyUnitLabels: Record<RecurrenceFrequency, string> = {
  [RecurrenceFrequency.Daily]: "Дні",
  [RecurrenceFrequency.Weekly]: "Тижні",
  [RecurrenceFrequency.Monthly]: "Місяці",
  [RecurrenceFrequency.Yearly]: "Роки",
};

const frequencyUnits: Record<RecurrenceFrequency, [string, string, string]> = {
  [RecurrenceFrequency.Daily]: ["день", "дні", "днів"],
  [RecurrenceFrequency.Weekly]: ["тиждень", "тижні", "тижнів"],
  [RecurrenceFrequency.Monthly]: ["місяць", "місяці", "місяців"],
  [RecurrenceFrequency.Yearly]: ["рік", "роки", "років"],
};

const frequencySingle: Record<RecurrenceFrequency, string> = {
  [RecurrenceFrequency.Daily]: "Щодня",
  [RecurrenceFrequency.Weekly]: "Щотижня",
  [RecurrenceFrequency.Monthly]: "Щомісяця",
  [RecurrenceFrequency.Yearly]: "Щороку",
};

/** Українська форма множини: 1 місяць, 2 місяці, 5 місяців. */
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

/** «Щомісяця» для інтервалу 1, інакше «Кожні 3 місяці». */
export function formatSchedule(frequency: RecurrenceFrequency, interval: number): string {
  if (interval === 1) {
    return frequencySingle[frequency];
  }
  return `Кожні ${interval} ${plural(interval, frequencyUnits[frequency])}`;
}
