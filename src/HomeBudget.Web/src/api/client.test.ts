import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiError, buildUrl, http, setUserIdProvider } from "./client";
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
    const fetchMock = vi.fn().mockResolvedValue(json(200, []));
    vi.stubGlobal("fetch", fetchMock);
    setUserIdProvider(() => "user-1");

    await http.get("/households");

    const init = fetchMock.mock.calls[0]?.[1] as RequestInit;
    expect((init.headers as Record<string, string>)["X-User-Id"]).toBe("user-1");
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

    const error = await http.post("/households/1/expenses", {}).catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    const apiError = error as ApiError;
    expect(apiError.status).toBe(400);
    expect(apiError.lines).toEqual([
      "Сума має бути більшою за нуль.",
      "Дата не може бути в майбутньому — для планових платежів використовуйте регулярні платежі.",
    ]);
  });

  it("returns undefined for 204 No Content", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, { status: 204 })));
    await expect(http.delete("/households/1/budgets/2")).resolves.toBeUndefined();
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
    const storage = { getItem: () => "{not json" } as unknown as Storage;
    expect(loadSession(storage)).toEqual({ currentId: null, accounts: [] });
  });
});
