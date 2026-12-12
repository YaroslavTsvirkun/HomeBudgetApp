import { http } from "./client";
import type {
  AuditEntry,
  BudgetStatusResponse,
  Category,
  CategoryKind,
  CategoryReportResponse,
  CurrentUser,
  Household,
  HouseholdRole,
  Member,
  PaymentMethod,
  ProcessResponse,
  RecordExpenseResponse,
  RecurrenceFrequency,
  RecurringListResponse,
  SummaryResponse,
  Transaction,
  TrendResponse,
} from "./types";

const h = (householdId: string) => `/households/${householdId}`;

export const usersApi = {
  register: (displayName: string, email: string) => http.post<{ id: string }>("/users", { displayName, email }),
  me: (userId?: string) => http.get<CurrentUser>("/users/me", undefined, userId),
};

export const householdsApi = {
  list: () => http.get<Household[]>("/households"),
  create: (name: string, baseCurrency: string) => http.post<{ id: string }>("/households", { name, baseCurrency }),
  rename: (householdId: string, name: string) => http.put<void>(h(householdId), { name }),
  leave: (householdId: string) => http.post<void>(`${h(householdId)}/leave`),
  members: (householdId: string) => http.get<Member[]>(`${h(householdId)}/members`),
  addMember: (householdId: string, email: string, role: HouseholdRole) => http.post<void>(`${h(householdId)}/members`, { email, role }),
  changeRole: (householdId: string, userId: string, role: HouseholdRole) => http.put<void>(`${h(householdId)}/members/${userId}`, { role }),
  removeMember: (householdId: string, userId: string) => http.delete<void>(`${h(householdId)}/members/${userId}`),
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
    http.get<Category[]>(`${h(householdId)}/categories`, { includeArchived }),
  create: (householdId: string, input: CategoryInput) => http.post<{ id: string }>(`${h(householdId)}/categories`, input),
  update: (householdId: string, categoryId: string, input: { name: string; color: string | null; icon: string | null }) =>
    http.put<void>(`${h(householdId)}/categories/${categoryId}`, input),
  archive: (householdId: string, categoryId: string) => http.delete<void>(`${h(householdId)}/categories/${categoryId}`),
  restore: (householdId: string, categoryId: string) => http.post<void>(`${h(householdId)}/categories/${categoryId}/restore`),
};

export interface TransactionFilter {
  from?: string;
  to?: string;
  kind?: CategoryKind;
  categoryId?: string;
  deleted?: boolean;
  take?: number;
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
  list: (householdId: string, filter: TransactionFilter) =>
    http.get<Transaction[]>(`${h(householdId)}/transactions`, { ...filter }),
  recordIncome: (householdId: string, t: TransactionInput) =>
    http.post<{ id: string }>(`${h(householdId)}/incomes`, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn, note: t.note, source: t.counterparty,
    }),
  recordExpense: (householdId: string, t: TransactionInput) =>
    http.post<RecordExpenseResponse>(`${h(householdId)}/expenses`, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn,
      paymentMethod: t.paymentMethod ?? "Card", note: t.note, payee: t.counterparty,
    }),
  update: (householdId: string, transactionId: string, t: TransactionInput) =>
    http.put<void>(`${h(householdId)}/transactions/${transactionId}`, {
      categoryId: t.categoryId, amount: t.amount, currency: t.currency, occurredOn: t.occurredOn,
      note: t.note, counterparty: t.counterparty, paymentMethod: t.kind === "Expense" ? t.paymentMethod : null,
    }),
  remove: (householdId: string, transactionId: string) => http.delete<void>(`${h(householdId)}/transactions/${transactionId}`),
  restore: (householdId: string, transactionId: string) => http.post<void>(`${h(householdId)}/transactions/${transactionId}/restore`),
};

export const budgetsApi = {
  status: (householdId: string, month: string) => {
    const [year, number] = month.split("-").map(Number);
    return http.get<BudgetStatusResponse>(`${h(householdId)}/budgets`, { year, month: number });
  },
  create: (householdId: string, input: { categoryId: string; limit: number; currency: string; alertThresholdPercent: number }) =>
    http.post<{ id: string }>(`${h(householdId)}/budgets`, input),
  update: (householdId: string, budgetId: string, input: { limit: number; currency: string; alertThresholdPercent: number }) =>
    http.put<void>(`${h(householdId)}/budgets/${budgetId}`, input),
  remove: (householdId: string, budgetId: string) => http.delete<void>(`${h(householdId)}/budgets/${budgetId}`),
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
  list: (householdId: string) => http.get<RecurringListResponse>(`${h(householdId)}/recurring-transactions`),
  create: (householdId: string, input: RecurringInput) => http.post<{ id: string }>(`${h(householdId)}/recurring-transactions`, input),
  update: (householdId: string, id: string, input: Omit<RecurringInput, "frequency" | "interval" | "startsOn" | "endsOn">) =>
    http.put<void>(`${h(householdId)}/recurring-transactions/${id}`, input),
  pause: (householdId: string, id: string) => http.post<void>(`${h(householdId)}/recurring-transactions/${id}/pause`),
  resume: (householdId: string, id: string) => http.post<void>(`${h(householdId)}/recurring-transactions/${id}/resume`),
  remove: (householdId: string, id: string) => http.delete<void>(`${h(householdId)}/recurring-transactions/${id}`),
  process: (householdId: string) => http.post<ProcessResponse>(`${h(householdId)}/recurring-transactions/process`),
};

export const reportsApi = {
  summary: (householdId: string, from: string, to: string) =>
    http.get<SummaryResponse>(`${h(householdId)}/reports/summary`, { from, to }),
  trend: (householdId: string, from?: string, to?: string) =>
    http.get<TrendResponse>(`${h(householdId)}/reports/trend`, { from, to }),
  categories: (householdId: string, from: string, to: string, kind: CategoryKind) =>
    http.get<CategoryReportResponse>(`${h(householdId)}/reports/categories`, { from, to, kind }),
  audit: (householdId: string, take = 100) => http.get<AuditEntry[]>(`${h(householdId)}/audit`, { take }),
};
