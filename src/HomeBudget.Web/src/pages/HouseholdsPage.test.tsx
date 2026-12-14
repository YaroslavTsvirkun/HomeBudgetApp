import { screen } from "@testing-library/react";
import { http } from "msw";
import { describe, expect, it } from "vitest";
import { renderApp } from "../test/render";
import { db, problem, server } from "../test/server";

describe("HouseholdsPage", () => {
  it("creates a household and opens it", async () => {
    const app = renderApp("/households");

    await app.user.type(await screen.findByRole("textbox", { name: "Назва" }), "  Дача ");
    const currency = screen.getByRole("textbox", { name: "Базова валюта" });
    await app.user.clear(currency);
    await app.user.type(currency, "eur");
    await app.user.click(screen.getByRole("button", { name: "Створити" }));

    expect(await screen.findByRole("combobox", { name: "Домогосподарство" })).toHaveDisplayValue("Дача");
    expect(db.requests).toEqual([{ method: "POST", path: "/api/households", body: { name: "Дача", baseCurrency: "EUR" } }]);
  });

  it("keeps the form filled and shows why the household was not created", async () => {
    server.use(http.post("*/api/households", () => problem(400, "currency.invalid")));
    const app = renderApp("/households");

    const name = await screen.findByRole("textbox", { name: "Назва" });
    await app.user.type(name, "Дача");
    await app.user.click(screen.getByRole("button", { name: "Створити" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Валюта — тризначний код ISO 4217, наприклад UAH.");
    expect(name).toHaveValue("Дача");
  });
});
