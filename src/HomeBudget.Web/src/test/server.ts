// Підроблений API для тестів компонентів: MSW перехоплює fetch, а дані живуть у пам'яті
// й повертаються до початкового стану перед кожним тестом (див. setup.ts).

import { http, HttpResponse } from "msw";
import { setupServer } from "msw/node";
import { CategoryKind, HouseholdRole, PaymentMethod, type BudgetAlert, type Category, type CurrentUser, type Household, type Transaction, type TransactionTotal } from "../api/types";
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

interface Db {
  households: Household[];
  categories: Category[];
  transactions: Transaction[];
  /** Попередження про бюджет, яке поверне наступне внесення витрати. */
  nextBudgetAlert: BudgetAlert | null;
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
  return (body ?? {}) as Record<string, unknown>;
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
    return new HttpResponse(null, { status: 204 });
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
