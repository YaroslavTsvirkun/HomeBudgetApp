import { z } from "zod";
import { http, noContent } from "./client";
import {
  CategoryKind,
  PaymentMethod,
  auditEntrySchema,
  budgetStatusResponseSchema,
  categoryReportResponseSchema,
  categorySchema,
  currentUserSchema,
  householdSchema,
  idResponseSchema,
  memberSchema,
  processResponseSchema,
  recordExpenseResponseSchema,
  recurringListResponseSchema,
  summaryResponseSchema,
  transactionPageSchema,
  trendResponseSchema,
  type HouseholdRole,
  type RecurrenceFrequency,
} from "./types";

const h = (householdId: string) => `/households/${householdId}`;

export const usersApi = {
  me: () => http.get("/users/me", currentUserSchema),
};

export const householdsApi = {
  list: () => http.get("/households", z.array(householdSchema)),
  create: (name: string, baseCurrency: string) => http.post("/households", idResponseSchema, { name, baseCurrency }),
  rename: (householdId: string, name: string) => http.put(h(householdId), { name }),
  leave: (householdId: string) => http.post(`${h(householdId)}/leave`, noContent),
  members: (householdId: string) => http.get(`${h(householdId)}/members`, z.array(memberSchema)),
  addMember: (householdId: string, email: string, role: HouseholdRole) => http.post(`${h(householdId)}/members`, noContent, { email, role }),
  changeRole: (householdId: string, userId: string, role: HouseholdRole) => http.put(`${h(householdId)}/members/${userId}`, { role }),
  removeMember: (householdId: string, userId: string) => http.delete(`${h(householdId)}/members/${userId}`),
};

export interface CategoryInput {
  name: string;
  kind: CategoryKind;
  parentId: string | null;
  color: string | null;
  icon: string | null;
}

export const categoriesApi = {
  list: (householdId: string, includeArchived = false) =>
    http.get(`${h(householdId)}/categories`, z.array(categorySchema), { includeArchived }),
  create: (householdId: string, input: CategoryInput) => http.post(`${h(householdId)}/categories`, idResponseSchema, input),
  update: (householdId: string, categoryId: string, input: { name: string; color: string | null; icon: string | null }) =>
    http.put(`${h(householdId)}/categories/${categoryId}`, input),
  archive: (householdId: string, categoryId: string) => http.delete(`${h(householdId)}/categories/${categoryId}`),
  restore: (householdId: string, categoryId: string) => http.post(`${h(householdId)}/categories/${categoryId}/restore`, noContent),
};

export interface TransactionFilter {
  from?: string;
  to?: string;
  kind?: CategoryKind;
  categoryId?: string;
  deleted?: boolean;
  take?: number;
}

/** Фільтр і позиція: cursor — значення nextCursor попередньої сторінки. */
export interface TransactionPageRequest extends TransactionFilter {
  cursor?: string;
}

export interface TransactionInput {
  kind: CategoryKind;
  categoryId: string;
  amount: number;
  currency: string;
  occurredOn: string;
  note: string | null;
  counterparty: string | null;
  paymentMethod: PaymentMethod | null;
}

export const transactionsApi = {
  list: (householdId: string, request: TransactionPageRequest) =>
    http.get(`${h(householdId)}/transactions`, transactionPageSchema, { ...request }),
  recordIncome: (householdId: string, t: TransactionInput) =>
    http.post(`${h(householdId)}/incomes`, idResponseSchema, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn, note: t.note, source: t.counterparty,
    }),
  recordExpense: (householdId: string, t: TransactionInput) =>
    http.post(`${h(householdId)}/expenses`, recordExpenseResponseSchema, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn,
      paymentMethod: t.paymentMethod ?? PaymentMethod.Card, note: t.note, payee: t.counterparty,
    }),
  update: (householdId: string, transactionId: string, t: TransactionInput) =>
    http.put(`${h(householdId)}/transactions/${transactionId}`, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn,
      note: t.note, counterparty: t.counterparty, paymentMethod: t.kind === CategoryKind.Expense ? t.paymentMethod : null,
    }),
  remove: (householdId: string, transactionId: string) => http.delete(`${h(householdId)}/transactions/${transactionId}`),
  restore: (householdId: string, transactionId: string) => http.post(`${h(householdId)}/transactions/${transactionId}/restore`, noContent),
};

export const budgetsApi = {
  status: (householdId: string, month: string) => {
    const [year, number] = month.split("-").map(Number);
    return http.get(`${h(householdId)}/budgets`, budgetStatusResponseSchema, { year, month: number });
  },
  create: (householdId: string, input: { categoryId: string; limit: number; currency: string; alertThresholdPercent: number }) =>
    http.post(`${h(householdId)}/budgets`, idResponseSchema, input),
  update: (householdId: string, budgetId: string, input: { limit: number; currency: string; alertThresholdPercent: number }) =>
    http.put(`${h(householdId)}/budgets/${budgetId}`, input),
  remove: (householdId: string, budgetId: string) => http.delete(`${h(householdId)}/budgets/${budgetId}`),
};

export interface RecurringInput {
  categoryId: string;
  amount: number;
  currency: string;
  frequency: RecurrenceFrequency;
  interval: number;
  startsOn: string;
  endsOn: string | null;
  note: string | null;
  counterparty: string | null;
  paymentMethod: PaymentMethod | null;
}

export const recurringApi = {
  list: (householdId: string) => http.get(`${h(householdId)}/recurring-transactions`, recurringListResponseSchema),
  create: (householdId: string, input: RecurringInput) => http.post(`${h(householdId)}/recurring-transactions`, idResponseSchema, input),
  update: (householdId: string, id: string, input: Omit<RecurringInput, "frequency" | "interval" | "startsOn" | "endsOn">) =>
    http.put(`${h(householdId)}/recurring-transactions/${id}`, input),
  pause: (householdId: string, id: string) => http.post(`${h(householdId)}/recurring-transactions/${id}/pause`, noContent),
  resume: (householdId: string, id: string) => http.post(`${h(householdId)}/recurring-transactions/${id}/resume`, noContent),
  remove: (householdId: string, id: string) => http.delete(`${h(householdId)}/recurring-transactions/${id}`),
  process: (householdId: string) => http.post(`${h(householdId)}/recurring-transactions/process`, processResponseSchema),
};

export const reportsApi = {
  summary: (householdId: string, from: string, to: string) =>
    http.get(`${h(householdId)}/reports/summary`, summaryResponseSchema, { from, to }),
  trend: (householdId: string, from?: string, to?: string) =>
    http.get(`${h(householdId)}/reports/trend`, trendResponseSchema, { from, to }),
  categories: (householdId: string, from: string, to: string, kind: CategoryKind) =>
    http.get(`${h(householdId)}/reports/categories`, categoryReportResponseSchema, { from, to, kind }),
  audit: (householdId: string, take = 100) => http.get(`${h(householdId)}/audit`, z.array(auditEntrySchema), { take }),
};
