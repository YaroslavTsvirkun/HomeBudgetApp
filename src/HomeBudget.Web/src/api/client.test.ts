import { afterEach, describe, expect, it, vi } from "vitest";
import { z } from "zod";
import { ApiError, buildUrl, contractViolationCode, http, noContent, setUserIdProvider } from "./client";
import { householdSchema } from "./types";
import { forget, loadSession, signIn, signOut } from "../session/session";

const json = (status: number, body: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });

afterEach(() => {
  vi.unstubAllGlobals();
  setUserIdProvider(() => null);
});

describe("buildUrl", () => {
  it("prefixes /api and skips empty query values", () => {
    expect(buildUrl("/households/1/transactions", { from: "2026-01-01", kind: undefined, categoryId: "", deleted: false }))
      .toBe("/api/households/1/transactions?from=2026-01-01&deleted=false");
  });
});

describe("http", () => {
  it("sends the signed-in user in X-User-Id", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(json(200, []));
    vi.stubGlobal("fetch", fetchMock);
    setUserIdProvider(() => "user-1");

    await http.get("/households", z.array(householdSchema));

    expect(new Headers(fetchMock.mock.calls[0]?.[1]?.headers).get("X-User-Id")).toBe("user-1");
  });

  it("turns validation problem details into a translated ApiError", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(json(400, {
      title: "validation.failed",
      status: 400,
      errors: [
        { code: "money.amount.invalid", message: "Amount must be greater than zero." },
        { code: "transaction.date.future", message: "Date must not be in the future." },
      ],
    })));

    const error = await http.post("/households/1/expenses", noContent, {}).catch((e: unknown) => e);

    if (!(error instanceof ApiError)) {
      throw new Error("Expected ApiError");
    }
    expect(error.status).toBe(400);
    expect(error.lines).toEqual([
      "Сума має бути більшою за нуль.",
      "Дата не може бути в майбутньому — для планових платежів використовуйте регулярні платежі.",
    ]);
  });

  it("returns undefined for 204 No Content", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, { status: 204 })));
    await expect(http.delete("/households/1/budgets/2")).resolves.toBeUndefined();
  });

  it("rejects a response that breaks the contract", async () => {
    vi.stubGlobal("fetch", vi.fn<typeof fetch>().mockResolvedValue(json(200, [{ id: "h1", name: "Дім", myRole: "Admin" }])));

    const error = await http.get("/households", z.array(householdSchema)).catch((e: unknown) => e);

    if (!(error instanceof ApiError)) {
      throw new Error("Expected ApiError");
    }
    expect(error.code).toBe(contractViolationCode);
    expect(error.message).toBe("Сервер повернув дані в неочікуваному форматі. Оновіть сторінку; якщо не допоможе — оновіть застосунок.");
  });

  it("returns the validated body", async () => {
    const household = { id: "h1", name: "Дім", baseCurrency: "UAH", myRole: "Owner", memberCount: 2 };
    vi.stubGlobal("fetch", vi.fn<typeof fetch>().mockResolvedValue(json(200, [household])));

    await expect(http.get("/households", z.array(householdSchema))).resolves.toEqual([household]);
  });
});

describe("session", () => {
  const anna = { id: "a", displayName: "Анна", email: "anna@example.com" };
  const petro = { id: "p", displayName: "Петро", email: "petro@example.com" };

  it("keeps the most recent account first and current", () => {
    const session = signIn(signIn({ currentId: null, accounts: [] }, anna), petro);
    expect(session.currentId).toBe("p");
    expect(session.accounts.map((a) => a.id)).toEqual(["p", "a"]);
    expect(signIn(session, anna).accounts.map((a) => a.id)).toEqual(["a", "p"]);
  });

  it("signs out without forgetting and forgets the current account", () => {
    const session = signIn({ currentId: null, accounts: [] }, anna);
    expect(signOut(session)).toEqual({ currentId: null, accounts: [anna] });
    expect(forget(session, "a")).toEqual({ currentId: null, accounts: [] });
  });

  it("ignores corrupted storage", () => {
    expect(loadSession(storageWith("{not json"))).toEqual({ currentId: null, accounts: [] });
  });

  it("drops damaged accounts and a current id that points nowhere", () => {
    const raw = JSON.stringify({ currentId: "x", accounts: [anna, { id: 1, displayName: "Зламаний" }, "rubbish"] });
    expect(loadSession(storageWith(raw))).toEqual({ currentId: null, accounts: [anna] });
  });
});

function storageWith(value: string): Storage {
  return { length: 1, clear: () => undefined, getItem: () => value, key: () => null, removeItem: () => undefined, setItem: () => undefined };
}
