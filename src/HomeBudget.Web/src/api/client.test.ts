import { afterEach, describe, expect, it, vi } from "vitest";
import { z } from "zod";
import { ApiError, buildUrl, contractViolationCode, http, noContent, setTokenSource } from "./client";
import { householdSchema } from "./types";

const json = (status: number, body: unknown) =>
  new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });

afterEach(() => {
  vi.unstubAllGlobals();
  setTokenSource(null);
});

describe("buildUrl", () => {
  it("prefixes /api and skips empty query values", () => {
    expect(buildUrl("/households/1/transactions", { from: "2026-01-01", kind: undefined, categoryId: "", deleted: false }))
      .toBe("/api/households/1/transactions?from=2026-01-01&deleted=false");
  });
});

describe("http", () => {
  it("sends the access token as a bearer token", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(json(200, []));
    vi.stubGlobal("fetch", fetchMock);
    setTokenSource({ accessToken: () => "token-1", renew: () => Promise.resolve(false) });

    await http.get("/households", z.array(householdSchema));

    expect(new Headers(fetchMock.mock.calls[0]?.[1]?.headers).get("Authorization")).toBe("Bearer token-1");
  });

  it("renews the token after 401 and repeats the request with the new one", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValueOnce(json(401, undefined)).mockResolvedValueOnce(json(200, []));
    vi.stubGlobal("fetch", fetchMock);
    let token = "old";
    setTokenSource({ accessToken: () => token, renew: () => { token = "new"; return Promise.resolve(true); } });

    await expect(http.get("/households", z.array(householdSchema))).resolves.toEqual([]);

    expect(fetchMock.mock.calls.map((call) => new Headers(call[1]?.headers).get("Authorization"))).toEqual(["Bearer old", "Bearer new"]);
  });

  it("reports 401 when the session cannot be renewed", async () => {
    vi.stubGlobal("fetch", vi.fn<typeof fetch>().mockResolvedValue(json(401, undefined)));
    setTokenSource({ accessToken: () => "old", renew: () => Promise.resolve(false) });

    const error = await http.get("/households", z.array(householdSchema)).catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).message).toBe("Потрібно увійти в систему.");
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
