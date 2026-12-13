// Структури контрактів API HomeBudget (src/HomeBudget.Application/Features). Кожна відповідь
// перевіряється цими схемами під час виконання, тож виведені нижче типи гарантовані, а не припущені.
// Дати передаються рядками ISO: DateOnly як "yyyy-MM-dd", DateTimeOffset як повна позначка часу ISO.

import { z } from "zod";

// Переліки повторюють рядкові enum'и API: у коді використовуйте константи, у сигнатурах — типи.
export const CategoryKind = {
  Income: "Income",
  Expense: "Expense",
} as const;
export type CategoryKind = (typeof CategoryKind)[keyof typeof CategoryKind];

export const HouseholdRole = {
  Viewer: "Viewer",
  Member: "Member",
  Owner: "Owner",
} as const;
export type HouseholdRole = (typeof HouseholdRole)[keyof typeof HouseholdRole];

export const PaymentMethod = {
  Cash: "Cash",
  Card: "Card",
  BankTransfer: "BankTransfer",
  Other: "Other",
} as const;
export type PaymentMethod = (typeof PaymentMethod)[keyof typeof PaymentMethod];

export const BudgetState = {
  WithinLimit: "WithinLimit",
  NearLimit: "NearLimit",
  Exceeded: "Exceeded",
} as const;
export type BudgetState = (typeof BudgetState)[keyof typeof BudgetState];

export const RecurrenceFrequency = {
  Daily: "Daily",
  Weekly: "Weekly",
  Monthly: "Monthly",
  Yearly: "Yearly",
} as const;
export type RecurrenceFrequency = (typeof RecurrenceFrequency)[keyof typeof RecurrenceFrequency];

export const TemplateState = {
  Active: "Active",
  Paused: "Paused",
  Completed: "Completed",
} as const;
export type TemplateState = (typeof TemplateState)[keyof typeof TemplateState];

export const AuditAction = {
  Created: "Created",
  Updated: "Updated",
  Deleted: "Deleted",
} as const;
export type AuditAction = (typeof AuditAction)[keyof typeof AuditAction];

/**
 * Сутності, які API записує в журнал аудиту (імена типів CLR). Журнал зберігає `entityType` звичайним
 * рядком, щоб записи сутностей, доданих пізніше, теж завантажувалися; звужуйте його через isEnumValue.
 */
export const AuditEntityType = {
  User: "User",
  Household: "Household",
  HouseholdMember: "HouseholdMember",
  Category: "Category",
  Transaction: "Transaction",
  Income: "Income",
  Expense: "Expense",
  Budget: "Budget",
  RecurringTransaction: "RecurringTransaction",
} as const;
export type AuditEntityType = (typeof AuditEntityType)[keyof typeof AuditEntityType];

/** Тіло відповіді кожного ендпоінта створення: ідентифікатор нової сутності. */
export const idResponseSchema = z.object({
  id: z.string(),
});
export type IdResponse = z.infer<typeof idResponseSchema>;

export const currentUserSchema = z.object({
  id: z.string(),
  displayName: z.string(),
  email: z.string(),
  isActive: z.boolean(),
  createdAtUtc: z.string(),
});
export type CurrentUser = z.infer<typeof currentUserSchema>;

export const householdSchema = z.object({
  id: z.string(),
  name: z.string(),
  baseCurrency: z.string(),
  myRole: z.enum(HouseholdRole),
  memberCount: z.number(),
});
export type Household = z.infer<typeof householdSchema>;

export const memberSchema = z.object({
  userId: z.string(),
  displayName: z.string(),
  email: z.string(),
  role: z.enum(HouseholdRole),
  joinedAtUtc: z.string(),
});
export type Member = z.infer<typeof memberSchema>;

export const categorySchema = z.object({
  id: z.string(),
  name: z.string(),
  kind: z.enum(CategoryKind),
  parentId: z.string().nullable(),
  color: z.string().nullable(),
  icon: z.string().nullable(),
  isArchived: z.boolean(),
});
export type Category = z.infer<typeof categorySchema>;

export const transactionSchema = z.object({
  id: z.string(),
  kind: z.enum(CategoryKind),
  categoryId: z.string(),
  categoryName: z.string(),
  amount: z.number(),
  currency: z.string(),
  occurredOn: z.string(),
  note: z.string().nullable(),
  counterparty: z.string().nullable(),
  paymentMethod: z.enum(PaymentMethod).nullable(),
  recurringTransactionId: z.string().nullable(),
  recordedById: z.string(),
  recordedByName: z.string(),
  createdAtUtc: z.string(),
  modifiedById: z.string().nullable(),
  modifiedAtUtc: z.string().nullable(),
  isDeleted: z.boolean(),
  deletedAtUtc: z.string().nullable(),
});
export type Transaction = z.infer<typeof transactionSchema>;

/** Доходи й витрати за всім фільтром в одній валюті — рахує API, а не клієнт за завантаженими сторінками. */
export const transactionTotalSchema = z.object({
  currency: z.string(),
  incomes: z.number(),
  expenses: z.number(),
  count: z.number(),
});
export type TransactionTotal = z.infer<typeof transactionTotalSchema>;

export const transactionPageSchema = z.object({
  items: z.array(transactionSchema),
  /** Курсор наступної сторінки; null — це остання. */
  nextCursor: z.string().nullable(),
  totals: z.array(transactionTotalSchema),
});
export type TransactionPage = z.infer<typeof transactionPageSchema>;

export const budgetAlertSchema = z.object({
  budgetId: z.string(),
  categoryId: z.string(),
  categoryName: z.string(),
  month: z.string(),
  currency: z.string(),
  limit: z.number(),
  spent: z.number(),
  remaining: z.number(),
  usedPercent: z.number(),
  state: z.enum(BudgetState),
});
export type BudgetAlert = z.infer<typeof budgetAlertSchema>;

export const recordExpenseResponseSchema = z.object({
  id: z.string(),
  budgetAlert: budgetAlertSchema.nullable(),
});
export type RecordExpenseResponse = z.infer<typeof recordExpenseResponseSchema>;

export const budgetItemSchema = z.object({
  budgetId: z.string(),
  categoryId: z.string(),
  categoryName: z.string(),
  currency: z.string(),
  alertThresholdPercent: z.number(),
  limit: z.number(),
  spent: z.number(),
  remaining: z.number(),
  usedPercent: z.number(),
  state: z.enum(BudgetState),
  projectedSpent: z.number(),
  projectedState: z.enum(BudgetState),
});
export type BudgetItem = z.infer<typeof budgetItemSchema>;

export const budgetStatusResponseSchema = z.object({
  month: z.string(),
  elapsedDays: z.number(),
  daysInMonth: z.number(),
  budgets: z.array(budgetItemSchema),
});
export type BudgetStatusResponse = z.infer<typeof budgetStatusResponseSchema>;

export const recurringItemSchema = z.object({
  id: z.string(),
  kind: z.enum(CategoryKind),
  categoryId: z.string(),
  categoryName: z.string(),
  amount: z.number(),
  currency: z.string(),
  frequency: z.enum(RecurrenceFrequency),
  interval: z.number(),
  startsOn: z.string(),
  endsOn: z.string().nullable(),
  nextOccurrenceOn: z.string().nullable(),
  occurrenceCount: z.number(),
  monthlyEquivalent: z.number(),
  note: z.string().nullable(),
  counterparty: z.string().nullable(),
  paymentMethod: z.enum(PaymentMethod).nullable(),
  ownerId: z.string(),
  state: z.enum(TemplateState),
});
export type RecurringItem = z.infer<typeof recurringItemSchema>;

export const monthlyTotalSchema = z.object({
  currency: z.string(),
  incomes: z.number(),
  expenses: z.number(),
  net: z.number(),
});
export type MonthlyTotal = z.infer<typeof monthlyTotalSchema>;

export const recurringListResponseSchema = z.object({
  templates: z.array(recurringItemSchema),
  monthlyTotals: z.array(monthlyTotalSchema),
});
export type RecurringListResponse = z.infer<typeof recurringListResponseSchema>;

export const processResponseSchema = z.object({
  templatesProcessed: z.number(),
  transactionsCreated: z.number(),
  templatesPaused: z.number(),
});
export type ProcessResponse = z.infer<typeof processResponseSchema>;

export const currencyBalanceSchema = z.object({
  currency: z.string(),
  incomes: z.number(),
  expenses: z.number(),
  balance: z.number(),
  savingsRatePercent: z.number().nullable(),
});
export type CurrencyBalance = z.infer<typeof currencyBalanceSchema>;

export const categoryTotalSchema = z.object({
  categoryId: z.string(),
  categoryName: z.string(),
  kind: z.enum(CategoryKind),
  currency: z.string(),
  total: z.number(),
  count: z.number(),
});
export type CategoryTotal = z.infer<typeof categoryTotalSchema>;

export const summaryResponseSchema = z.object({
  from: z.string(),
  to: z.string(),
  balances: z.array(currencyBalanceSchema),
  categories: z.array(categoryTotalSchema),
});
export type SummaryResponse = z.infer<typeof summaryResponseSchema>;

export const trendPointSchema = z.object({
  month: z.string(),
  incomes: z.number(),
  expenses: z.number(),
  balance: z.number(),
  savingsRatePercent: z.number().nullable(),
  cumulativeBalance: z.number(),
});
export type TrendPoint = z.infer<typeof trendPointSchema>;

export const currencyTrendSchema = z.object({
  currency: z.string(),
  months: z.array(trendPointSchema),
  averageMonthlyIncome: z.number(),
  averageMonthlyExpense: z.number(),
});
export type CurrencyTrend = z.infer<typeof currencyTrendSchema>;

export const trendResponseSchema = z.object({
  fromMonth: z.string(),
  toMonth: z.string(),
  currencies: z.array(currencyTrendSchema),
});
export type TrendResponse = z.infer<typeof trendResponseSchema>;

export const categoryShareSchema = z.object({
  categoryId: z.string(),
  categoryName: z.string(),
  parentName: z.string().nullable(),
  amount: z.number(),
  count: z.number(),
  sharePercent: z.number(),
  previousAmount: z.number(),
  changePercent: z.number().nullable(),
});
export type CategoryShare = z.infer<typeof categoryShareSchema>;

export const categoryBreakdownSchema = z.object({
  currency: z.string(),
  total: z.number(),
  previousTotal: z.number(),
  changePercent: z.number().nullable(),
  averagePerDay: z.number(),
  categories: z.array(categoryShareSchema),
});
export type CategoryBreakdown = z.infer<typeof categoryBreakdownSchema>;

export const categoryReportResponseSchema = z.object({
  kind: z.enum(CategoryKind),
  from: z.string(),
  to: z.string(),
  previousFrom: z.string(),
  previousTo: z.string(),
  currencies: z.array(categoryBreakdownSchema),
});
export type CategoryReportResponse = z.infer<typeof categoryReportResponseSchema>;

export const auditEntrySchema = z.object({
  id: z.string(),
  occurredAtUtc: z.string(),
  actorId: z.string().nullable(),
  entityType: z.string(),
  entityId: z.string(),
  action: z.enum(AuditAction),
  changes: z.unknown(),
  signatureAlgorithm: z.string(),
  signatureValid: z.boolean(),
});
export type AuditEntry = z.infer<typeof auditEntrySchema>;

/** Один запис розширення `errors` за RFC 9457, яке API формує для помилок валідації. */
export const problemDetailSchema = z.object({
  code: z.string(),
  message: z.string(),
});
export type ProblemDetail = z.infer<typeof problemDetailSchema>;

export const problemDetailsSchema = z.object({
  title: z.string().optional(),
  detail: z.string().optional(),
  status: z.number().optional(),
  errors: z.array(problemDetailSchema).optional(),
});
export type ProblemDetails = z.infer<typeof problemDetailsSchema>;
