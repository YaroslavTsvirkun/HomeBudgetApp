// Підроблений API для тестів компонентів: MSW перехоплює fetch, а дані живуть у пам'яті
// й повертаються до початкового стану перед кожним тестом (див. setup.ts).

import { http, HttpResponse } from "msw";
import { setupServer } from "msw/node";
import {
  BudgetState,
  CategoryKind,
  HouseholdRole,
  PaymentMethod,
  RecurrenceFrequency,
  TemplateState,
  type BudgetAlert,
  type BudgetItem,
  type Category,
  type CategoryReportResponse,
  type CurrentUser,
  type Household,
  type Member,
  type ProcessResponse,
  type RecurringItem,
  type SummaryResponse,
  type Transaction,
  type TransactionTotal,
  type TrendResponse,
} from "../api/types";
import { testToken } from "./auth";

export const user: CurrentUser = {
  id: "0f8fad5b-d9cb-469f-a165-70867728950e",
  displayName: "Олена",
  email: "olena@example.test",
  isActive: true,
  createdAtUtc: "2026-01-01T09:00:00Z",
};

export const household: Household = {
  id: "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  name: "Сім'я",
  baseCurrency: "UAH",
  myRole: HouseholdRole.Owner,
  memberCount: 2,
};

export const groceries: Category = {
  id: "3f2504e0-4f89-41d3-9a0c-0305e82c3301",
  name: "Продукти",
  kind: CategoryKind.Expense,
  parentId: null,
  color: "#2f6f5e",
  icon: null,
  isArchived: false,
};

export const salary: Category = {
  id: "6ba7b810-9dad-41d1-80b4-00c04fd430c8",
  name: "Зарплата",
  kind: CategoryKind.Income,
  parentId: null,
  color: null,
  icon: null,
  isArchived: false,
};

export function transaction(overrides: Partial<Transaction> = {}): Transaction {
  return {
    id: crypto.randomUUID(),
    kind: CategoryKind.Expense,
    categoryId: groceries.id,
    categoryName: groceries.name,
    amount: 100,
    currency: "UAH",
    occurredOn: "2026-12-01",
    note: null,
    counterparty: null,
    paymentMethod: PaymentMethod.Card,
    recurringTransactionId: null,
    recordedById: user.id,
    recordedByName: user.displayName,
    createdAtUtc: "2026-12-01T10:00:00Z",
    modifiedById: null,
    modifiedAtUtc: null,
    isDeleted: false,
    deletedAtUtc: null,
    ...overrides,
  };
}

export const partner: Member = {
  userId: "a8098c1a-f86e-41ba-8b7e-0a1b2c3d4e5f",
  displayName: "Андрій",
  email: "andrii@example.test",
  role: HouseholdRole.Member,
  joinedAtUtc: "2026-02-01T09:00:00Z",
};

export function budget(overrides: Partial<BudgetItem> = {}): BudgetItem {
  return {
    budgetId: crypto.randomUUID(),
    categoryId: groceries.id,
    categoryName: groceries.name,
    currency: "UAH",
    alertThresholdPercent: 80,
    limit: 5000,
    spent: 2000,
    remaining: 3000,
    usedPercent: 40,
    state: BudgetState.WithinLimit,
    projectedSpent: 4000,
    projectedState: BudgetState.WithinLimit,
    ...overrides,
  };
}

export function template(overrides: Partial<RecurringItem> = {}): RecurringItem {
  return {
    id: crypto.randomUUID(),
    kind: CategoryKind.Expense,
    categoryId: groceries.id,
    categoryName: groceries.name,
    amount: 1200,
    currency: "UAH",
    frequency: RecurrenceFrequency.Monthly,
    interval: 1,
    startsOn: "2026-01-05",
    endsOn: null,
    nextOccurrenceOn: "2027-01-05",
    occurrenceCount: 11,
    monthlyEquivalent: 1200,
    note: null,
    counterparty: "Інтернет-провайдер",
    paymentMethod: PaymentMethod.Card,
    ownerId: user.id,
    state: TemplateState.Active,
    ...overrides,
  };
}

/** Звіти без жодної операції: так відповідає API для порожнього періоду. */
function emptyReports() {
  const trend: TrendResponse = { fromMonth: "2026-01", toMonth: "2026-12", currencies: [] };
  const summary: SummaryResponse = { from: "2026-12-01", to: "2026-12-31", balances: [], categories: [] };
  const breakdown: CategoryReportResponse = {
    kind: CategoryKind.Expense,
    from: "2026-12-01",
    to: "2026-12-31",
    previousFrom: "2026-11-01",
    previousTo: "2026-11-30",
    currencies: [],
  };
  return { trend, summary, breakdown };
}

interface Db {
  households: Household[];
  categories: Category[];
  transactions: Transaction[];
  /** Попередження про бюджет, яке поверне наступне внесення витрати. */
  nextBudgetAlert: BudgetAlert | null;
  budgets: BudgetItem[];
  templates: RecurringItem[];
  /** Що поверне наступна обробка регулярних платежів. */
  nextProcess: ProcessResponse;
  members: Member[];
  reports: ReturnType<typeof emptyReports>;
  /** Параметри запитів звітів, щоб перевіряти, за який період і тип їх запитано. */
  reportQueries: { report: string; params: Record<string, string> }[];
  /** Тіла POST/PUT-запитів у порядку надходження, щоб перевіряти, що саме надіслав клієнт. */
  requests: { method: string; path: string; body: unknown }[];
}

export const db: Db = createDb();

function createDb(): Db {
  return {
    households: [household],
    categories: [groceries, salary],
    transactions: [transaction({ amount: 250.5, counterparty: "Сільпо" })],
    nextBudgetAlert: null,
    budgets: [],
    templates: [],
    nextProcess: { templatesProcessed: 0, transactionsCreated: 0, templatesPaused: 0 },
    members: [{ userId: user.id, displayName: user.displayName, email: user.email, role: HouseholdRole.Owner, joinedAtUtc: "2026-01-01T09:00:00Z" }, partner],
    reports: emptyReports(),
    reportQueries: [],
    requests: [],
  };
}

export function resetDb(): void {
  Object.assign(db, createDb());
}

const api = (path: string) => `*/api${path}`;

async function record(request: Request): Promise<Record<string, unknown>> {
  const text = await request.text();
  const body: unknown = text ? JSON.parse(text) : undefined;
  db.requests.push({ method: request.method, path: new URL(request.url).pathname, body });
  return isRecord(body) ? body : {};
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

/** Відповідь з помилкою у форматі problem details, як її повертає API. */
export function problem(status: number, code: string) {
  return HttpResponse.json({ title: code, status }, { status });
}

const noContent = () => new HttpResponse(null, { status: 204 });

function reportQuery(report: string, request: Request) {
  db.reportQueries.push({ report, params: Object.fromEntries(new URL(request.url).searchParams) });
}

function updateTemplate(id: unknown, change: Partial<RecurringItem>) {
  db.templates = db.templates.map((t) => (t.id === id ? { ...t, ...change } : t));
}

/** Сторінка за курсором у тому самому порядку, що й на сервері: від найновіших; курсор тут — просто зсув. */
function transactionPage(url: URL) {
  const take = Number(url.searchParams.get("take") ?? 100);
  const offset = Number(url.searchParams.get("cursor") ?? 0);
  const visible = db.transactions
    .filter((t) => !t.isDeleted)
    .toSorted((a, b) => b.occurredOn.localeCompare(a.occurredOn) || b.createdAtUtc.localeCompare(a.createdAtUtc) || b.id.localeCompare(a.id));
  const totals = new Map<string, TransactionTotal>();
  for (const t of visible) {
    const total = totals.get(t.currency) ?? { currency: t.currency, incomes: 0, expenses: 0, count: 0 };
    total[t.kind === CategoryKind.Income ? "incomes" : "expenses"] += t.amount;
    total.count += 1;
    totals.set(t.currency, total);
  }
  const items = visible.slice(offset, offset + take);
  return { items, nextCursor: offset + take < visible.length ? String(offset + take) : null, totals: [...totals.values()] };
}

export const handlers = [
  // Як справжній API: без чинного токена доступу будь-який запит отримує 401, і обробники нижче не виконуються.
  http.all(api("/*"), ({ request }) =>
    request.headers.get("Authorization") === `Bearer ${testToken}`
      ? undefined
      : HttpResponse.json({ title: "http.401", status: 401 }, { status: 401 })),
  http.get(api("/users/me"), () => HttpResponse.json(user)),
  http.get(api("/households"), () => HttpResponse.json(db.households)),
  http.post(api("/households"), async ({ request }) => {
    const body = await record(request);
    const created: Household = { id: crypto.randomUUID(), name: String(body.name), baseCurrency: String(body.baseCurrency), myRole: HouseholdRole.Owner, memberCount: 1 };
    db.households.push(created);
    return HttpResponse.json({ id: created.id }, { status: 201 });
  }),
  http.put(api("/households/:householdId"), async ({ request, params }) => {
    const body = await record(request);
    db.households = db.households.map((h) => (h.id === params.householdId ? { ...h, name: String(body.name) } : h));
    return noContent();
  }),
  http.post(api("/households/:householdId/leave"), async ({ request, params }) => {
    await record(request);
    db.households = db.households.filter((h) => h.id !== params.householdId);
    return noContent();
  }),
  http.get(api("/households/:householdId/members"), () => HttpResponse.json(db.members)),
  http.put(api("/households/:householdId/members/:userId"), async ({ request, params }) => {
    const body = await record(request);
    const role = Object.values(HouseholdRole).find((r) => r === body.role) ?? HouseholdRole.Member;
    db.members = db.members.map((m) => (m.userId === params.userId ? { ...m, role } : m));
    return noContent();
  }),

  http.get(api("/households/:householdId/budgets"), ({ request }) => {
    const url = new URL(request.url);
    const month = `${url.searchParams.get("year")}-${String(url.searchParams.get("month")).padStart(2, "0")}`;
    return HttpResponse.json({ month, elapsedDays: 14, daysInMonth: 31, budgets: db.budgets });
  }),
  http.post(api("/households/:householdId/budgets"), async ({ request }) => {
    const body = await record(request);
    const created = budget({ categoryId: String(body.categoryId), limit: Number(body.limit), alertThresholdPercent: Number(body.alertThresholdPercent), spent: 0, remaining: Number(body.limit), usedPercent: 0, projectedSpent: 0 });
    db.budgets.push(created);
    return HttpResponse.json({ id: created.budgetId }, { status: 201 });
  }),
  http.put(api("/households/:householdId/budgets/:budgetId"), async ({ request, params }) => {
    const body = await record(request);
    db.budgets = db.budgets.map((b) => (b.budgetId === params.budgetId ? { ...b, limit: Number(body.limit), alertThresholdPercent: Number(body.alertThresholdPercent) } : b));
    return noContent();
  }),

  http.get(api("/households/:householdId/recurring-transactions"), () => HttpResponse.json({ templates: db.templates, monthlyTotals: [] })),
  http.post(api("/households/:householdId/recurring-transactions/process"), async ({ request }) => {
    await record(request);
    return HttpResponse.json(db.nextProcess);
  }),
  http.post(api("/households/:householdId/recurring-transactions"), async ({ request }) => {
    const body = await record(request);
    const created = template({
      categoryId: String(body.categoryId),
      amount: Number(body.amount),
      startsOn: String(body.startsOn),
      counterparty: typeof body.counterparty === "string" ? body.counterparty : null,
      occurrenceCount: 0,
    });
    db.templates.push(created);
    return HttpResponse.json({ id: created.id }, { status: 201 });
  }),
  http.put(api("/households/:householdId/recurring-transactions/:id"), async ({ request, params }) => {
    const body = await record(request);
    updateTemplate(params.id, { amount: Number(body.amount), counterparty: typeof body.counterparty === "string" ? body.counterparty : null });
    return noContent();
  }),
  http.post(api("/households/:householdId/recurring-transactions/:id/pause"), async ({ request, params }) => {
    await record(request);
    updateTemplate(params.id, { state: TemplateState.Paused, nextOccurrenceOn: null });
    return noContent();
  }),
  http.post(api("/households/:householdId/recurring-transactions/:id/resume"), async ({ request, params }) => {
    await record(request);
    updateTemplate(params.id, { state: TemplateState.Active });
    return noContent();
  }),

  http.get(api("/households/:householdId/reports/trend"), ({ request }) => {
    reportQuery("trend", request);
    return HttpResponse.json(db.reports.trend);
  }),
  http.get(api("/households/:householdId/reports/summary"), ({ request }) => {
    reportQuery("summary", request);
    return HttpResponse.json(db.reports.summary);
  }),
  http.get(api("/households/:householdId/reports/categories"), ({ request }) => {
    reportQuery("categories", request);
    return HttpResponse.json(db.reports.breakdown);
  }),

  http.get(api("/households/:householdId/categories"), ({ request }) => {
    const includeArchived = new URL(request.url).searchParams.get("includeArchived") === "true";
    return HttpResponse.json(db.categories.filter((c) => includeArchived || !c.isArchived));
  }),
  http.post(api("/households/:householdId/categories"), async ({ request }) => {
    const body = await record(request);
    const category: Category = {
      id: crypto.randomUUID(),
      name: String(body.name),
      kind: body.kind === CategoryKind.Income ? CategoryKind.Income : CategoryKind.Expense,
      parentId: typeof body.parentId === "string" ? body.parentId : null,
      color: typeof body.color === "string" ? body.color : null,
      icon: typeof body.icon === "string" ? body.icon : null,
      isArchived: false,
    };
    db.categories.push(category);
    return HttpResponse.json({ id: category.id }, { status: 201 });
  }),
  http.delete(api("/households/:householdId/categories/:categoryId"), async ({ request, params }) => {
    await record(request);
    db.categories = db.categories.map((c) => (c.id === params.categoryId || c.parentId === params.categoryId ? { ...c, isArchived: true } : c));
    return noContent();
  }),

  http.get(api("/households/:householdId/transactions"), ({ request }) => HttpResponse.json(transactionPage(new URL(request.url)))),
  http.post(api("/households/:householdId/expenses"), async ({ request }) => {
    const body = await record(request);
    const created = transaction({
      categoryId: String(body.categoryId),
      categoryName: db.categories.find((c) => c.id === body.categoryId)?.name ?? "",
      amount: Number(body.amount),
      occurredOn: String(body.occurredOn),
      counterparty: typeof body.payee === "string" ? body.payee : null,
      note: typeof body.note === "string" ? body.note : null,
    });
    db.transactions.push(created);
    return HttpResponse.json({ id: created.id, budgetAlert: db.nextBudgetAlert }, { status: 201 });
  }),
];

export const server = setupServer(...handlers);
