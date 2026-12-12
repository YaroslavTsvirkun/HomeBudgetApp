// Shapes of the HomeBudget API contracts (src/HomeBudget.Application/Features).
// Dates travel as ISO strings: DateOnly as "yyyy-MM-dd", DateTimeOffset as full ISO timestamps.

export type CategoryKind = "Income" | "Expense";
export type HouseholdRole = "Viewer" | "Member" | "Owner";
export type PaymentMethod = "Cash" | "Card" | "BankTransfer" | "Other";
export type BudgetState = "WithinLimit" | "NearLimit" | "Exceeded";
export type RecurrenceFrequency = "Daily" | "Weekly" | "Monthly" | "Yearly";
export type TemplateState = "Active" | "Paused" | "Completed";
export type AuditAction = "Created" | "Updated" | "Deleted";

export interface CurrentUser {
  id: string;
  displayName: string;
  email: string;
  isActive: boolean;
  createdAtUtc: string;
}

export interface Household {
  id: string;
  name: string;
  baseCurrency: string;
  myRole: HouseholdRole;
  memberCount: number;
}

export interface Member {
  userId: string;
  displayName: string;
  email: string;
  role: HouseholdRole;
  joinedAtUtc: string;
}

export interface Category {
  id: string;
  name: string;
  kind: CategoryKind;
  parentId: string | null;
  color: string | null;
  icon: string | null;
  isArchived: boolean;
}

export interface Transaction {
  id: string;
  kind: CategoryKind;
  categoryId: string;
  categoryName: string;
  amount: number;
  currency: string;
  occurredOn: string;
  note: string | null;
  counterparty: string | null;
  paymentMethod: PaymentMethod | null;
  recurringTransactionId: string | null;
  recordedById: string;
  recordedByName: string;
  createdAtUtc: string;
  modifiedById: string | null;
  modifiedAtUtc: string | null;
  isDeleted: boolean;
  deletedAtUtc: string | null;
}

export interface BudgetAlert {
  budgetId: string;
  categoryId: string;
  categoryName: string;
  month: string;
  currency: string;
  limit: number;
  spent: number;
  remaining: number;
  usedPercent: number;
  state: BudgetState;
}

export interface RecordExpenseResponse {
  id: string;
  budgetAlert: BudgetAlert | null;
}

export interface BudgetItem {
  budgetId: string;
  categoryId: string;
  categoryName: string;
  currency: string;
  alertThresholdPercent: number;
  limit: number;
  spent: number;
  remaining: number;
  usedPercent: number;
  state: BudgetState;
  projectedSpent: number;
  projectedState: BudgetState;
}

export interface BudgetStatusResponse {
  month: string;
  elapsedDays: number;
  daysInMonth: number;
  budgets: BudgetItem[];
}

export interface RecurringItem {
  id: string;
  kind: CategoryKind;
  categoryId: string;
  categoryName: string;
  amount: number;
  currency: string;
  frequency: RecurrenceFrequency;
  interval: number;
  startsOn: string;
  endsOn: string | null;
  nextOccurrenceOn: string | null;
  occurrenceCount: number;
  monthlyEquivalent: number;
  note: string | null;
  counterparty: string | null;
  paymentMethod: PaymentMethod | null;
  ownerId: string;
  state: TemplateState;
}

export interface MonthlyTotal {
  currency: string;
  incomes: number;
  expenses: number;
  net: number;
}

export interface RecurringListResponse {
  templates: RecurringItem[];
  monthlyTotals: MonthlyTotal[];
}

export interface ProcessResponse {
  templatesProcessed: number;
  transactionsCreated: number;
  templatesPaused: number;
}

export interface CurrencyBalance {
  currency: string;
  incomes: number;
  expenses: number;
  balance: number;
  savingsRatePercent: number | null;
}

export interface CategoryTotal {
  categoryId: string;
  categoryName: string;
  kind: CategoryKind;
  currency: string;
  total: number;
  count: number;
}

export interface SummaryResponse {
  from: string;
  to: string;
  balances: CurrencyBalance[];
  categories: CategoryTotal[];
}

export interface TrendPoint {
  month: string;
  incomes: number;
  expenses: number;
  balance: number;
  savingsRatePercent: number | null;
  cumulativeBalance: number;
}

export interface CurrencyTrend {
  currency: string;
  months: TrendPoint[];
  averageMonthlyIncome: number;
  averageMonthlyExpense: number;
}

export interface TrendResponse {
  fromMonth: string;
  toMonth: string;
  currencies: CurrencyTrend[];
}

export interface CategoryShare {
  categoryId: string;
  categoryName: string;
  parentName: string | null;
  amount: number;
  count: number;
  sharePercent: number;
  previousAmount: number;
  changePercent: number | null;
}

export interface CategoryBreakdown {
  currency: string;
  total: number;
  previousTotal: number;
  changePercent: number | null;
  averagePerDay: number;
  categories: CategoryShare[];
}

export interface CategoryReportResponse {
  kind: CategoryKind;
  from: string;
  to: string;
  previousFrom: string;
  previousTo: string;
  currencies: CategoryBreakdown[];
}

export interface AuditEntry {
  id: string;
  occurredAtUtc: string;
  actorId: string | null;
  entityType: string;
  entityId: string;
  action: AuditAction;
  changes: unknown;
  signatureAlgorithm: string;
  signatureValid: boolean;
}

/** One entry of RFC 9457 `errors` extension produced by the API for validation failures. */
export interface ProblemDetail {
  code: string;
  message: string;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: ProblemDetail[];
}
