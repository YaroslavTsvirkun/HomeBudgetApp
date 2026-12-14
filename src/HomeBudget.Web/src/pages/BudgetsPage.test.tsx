import { screen, within } from "@testing-library/react";
import { http } from "msw";
import { describe, expect, it } from "vitest";
import { BudgetState } from "../api/types";
import { closest } from "../test/dom";
import { renderApp } from "../test/render";
import { budget, db, groceries, household, problem, server } from "../test/server";

const page = `/h/${household.id}/budgets`;

async function budgetCard(name: string) {
  return within(closest(await screen.findByRole("heading", { name }), ".budget-card"));
}

describe("BudgetsPage", () => {
  it("shows the state of every limit and the forecast for the end of the month", async () => {
    db.budgets = [
      budget({ categoryName: "Продукти" }),
      budget({
        categoryName: "Транспорт",
        limit: 1000,
        spent: 850,
        remaining: 150,
        usedPercent: 85,
        state: BudgetState.NearLimit,
        projectedSpent: 1800,
        projectedState: BudgetState.Exceeded,
      }),
      budget({ categoryName: "Кафе", limit: 500, spent: 640, remaining: -140, usedPercent: 128, state: BudgetState.Exceeded, projectedSpent: 1300, projectedState: BudgetState.Exceeded }),
    ];
    renderApp(page);

    const groceriesCard = await budgetCard("Продукти");
    expect(groceriesCard.getByText("У межах")).toBeInTheDocument();
    expect(groceriesCard.getByText("Прогноз на кінець місяця").nextElementSibling).toHaveTextContent(/^4\s000,00/);

    // Прогноз гірший за поточний стан: біля прогнозу окрема позначка, що ліміт буде перевищено.
    const transport = await budgetCard("Транспорт");
    expect(transport.getByText("Біля ліміту")).toBeInTheDocument();
    expect(transport.getByText("Прогноз на кінець місяця").nextElementSibling).toHaveTextContent(/1\s800,00.*Перевищено/);
    expect(transport.getByText("Поріг попередження").nextElementSibling).toHaveTextContent("80 %");

    const cafe = await budgetCard("Кафе");
    expect(cafe.getAllByText("Перевищено")).toHaveLength(1);
    expect(cafe.getByText("Залишок").nextElementSibling).toHaveTextContent(/[−-]140,00/);
    expect(screen.getByText("Минуло 14 з 31 днів")).toBeInTheDocument();
  });

  it("sets a new limit for a category", async () => {
    const app = renderApp(page);
    expect(await screen.findByText(/Лімітів ще немає/)).toBeInTheDocument();

    await app.user.click(screen.getByRole("button", { name: "+ Новий ліміт" }));
    const dialog = within(screen.getByRole("dialog", { name: "Новий ліміт" }));
    await app.user.selectOptions(dialog.getByRole("combobox", { name: "Категорія витрат" }), groceries.name);
    await app.user.type(dialog.getByRole("textbox", { name: "Ліміт на місяць" }), "3 000");
    await app.user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Ліміт встановлено")).toBeInTheDocument();
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(db.requests).toEqual([
      { method: "POST", path: `/api/households/${household.id}/budgets`, body: { categoryId: groceries.id, limit: 3000, currency: "UAH", alertThresholdPercent: 80 } },
    ]);
    expect(await screen.findByRole("heading", { name: groceries.name })).toBeInTheDocument();
  });

  it("opens an existing limit prefilled and saves only what can change", async () => {
    const existing = budget({ limit: 5000, alertThresholdPercent: 90 });
    db.budgets = [existing];
    const app = renderApp(page);

    await app.user.click((await budgetCard("Продукти")).getByRole("button", { name: "Змінити" }));
    const dialog = within(screen.getByRole("dialog", { name: "Ліміт «Продукти»" }));
    // Категорію ліміту не змінюють: для іншої категорії створюють новий ліміт.
    expect(dialog.queryByRole("combobox", { name: "Категорія витрат" })).not.toBeInTheDocument();
    const limit = dialog.getByRole("textbox", { name: "Ліміт на місяць" });
    expect(limit).toHaveValue("5000");
    expect(dialog.getByRole("textbox", { name: "Валюта" })).toHaveValue("UAH");
    expect(dialog.getByRole("slider", { name: "Поріг попередження: 90 %" })).toHaveValue("90");

    await app.user.clear(limit);
    await app.user.type(limit, "6500");
    await app.user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Ліміт змінено")).toBeInTheDocument();
    expect(db.requests).toEqual([
      { method: "PUT", path: `/api/households/${household.id}/budgets/${existing.budgetId}`, body: { limit: 6500, currency: "UAH", alertThresholdPercent: 90 } },
    ]);
  });

  it("keeps the form open with the API's reason when the limit cannot be saved", async () => {
    server.use(http.post("*/api/households/:householdId/budgets", () => problem(409, "budget.duplicate")));
    const app = renderApp(page);

    await app.user.click(await screen.findByRole("button", { name: "+ Новий ліміт" }));
    const dialog = within(screen.getByRole("dialog", { name: "Новий ліміт" }));
    await app.user.selectOptions(dialog.getByRole("combobox", { name: "Категорія витрат" }), groceries.name);
    await app.user.type(dialog.getByRole("textbox", { name: "Ліміт на місяць" }), "100");
    await app.user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await dialog.findByRole("alert")).toHaveTextContent("Для цієї категорії вже є ліміт — змініть його.");
    expect(screen.getByRole("dialog", { name: "Новий ліміт" })).toBeInTheDocument();
  });

  it("shows an error when the limits cannot be loaded", async () => {
    server.use(http.get("*/api/households/:householdId/budgets", () => problem(500, "http.500")));
    renderApp(page);

    expect(await screen.findByRole("alert")).toBeInTheDocument();
    expect(screen.queryByText(/Лімітів ще немає/)).not.toBeInTheDocument();
  });
});
