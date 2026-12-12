import { screen, waitFor, within } from "@testing-library/react";
import { http, HttpResponse } from "msw";
import { describe, expect, it } from "vitest";
import { BudgetState } from "../api/types";
import { today } from "../lib/period";
import { renderApp } from "../test/render";
import { db, groceries, household, server } from "../test/server";

const page = `/h/${household.id}/transactions`;

async function openNewTransaction() {
  const app = renderApp(page);
  await app.user.click(await screen.findByRole("button", { name: "+ Нова транзакція" }));
  const dialog = screen.getByRole("dialog", { name: "Нова транзакція" });
  return { ...app, dialog: within(dialog), dialogElement: dialog };
}

describe("TransactionsPage", () => {
  it("shows transactions loaded from the API", async () => {
    renderApp(page);

    const row = (await screen.findByText("Сільпо")).closest("tr");
    expect(row).not.toBeNull();
    expect(within(row as HTMLElement).getByText("Продукти")).toBeInTheDocument();
    expect(within(row as HTMLElement).getByText(/250,50/)).toBeInTheDocument();
  });

  it("marks invalid fields and sends nothing until they are fixed", async () => {
    const { user, dialog } = await openNewTransaction();

    await user.click(dialog.getByRole("button", { name: "Внести" }));

    const category = dialog.getByRole("combobox", { name: "Категорія" });
    const amount = dialog.getByRole("textbox", { name: "Сума" });
    expect(category).toHaveAttribute("aria-invalid", "true");
    expect(category).toHaveAccessibleDescription("Оберіть категорію");
    expect(amount).toHaveAccessibleDescription("Вкажіть суму");
    await waitFor(() => expect(category).toHaveFocus());
    expect(db.requests).toEqual([]);

    // Помилка зникає, щойно поле виправлено, не чекаючи наступного надсилання.
    await user.type(amount, "12");
    expect(amount).not.toHaveAttribute("aria-invalid");
  });

  it("records an expense with converted values and refreshes the list", async () => {
    const { user, dialog } = await openNewTransaction();

    await user.selectOptions(dialog.getByRole("combobox", { name: "Категорія" }), groceries.name);
    await user.type(dialog.getByRole("textbox", { name: "Сума" }), "1 250,5");
    await user.type(dialog.getByRole("textbox", { name: "Отримувач" }), "  АТБ ");
    await user.click(dialog.getByRole("button", { name: "Внести" }));

    expect(await screen.findByText("Витрату внесено")).toBeInTheDocument();
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(db.requests).toEqual([
      {
        method: "POST",
        path: `/api/households/${household.id}/expenses`,
        body: { categoryId: groceries.id, amount: 1250.5, currency: "UAH", occurredOn: today(), paymentMethod: "Card", note: null, payee: "АТБ" },
      },
    ]);
    expect(await screen.findByText("АТБ")).toBeInTheDocument();
  });

  it("warns when the expense pushes a budget over its limit", async () => {
    db.nextBudgetAlert = {
      budgetId: "9a1b2c3d-0000-4000-8000-000000000001",
      categoryId: groceries.id,
      categoryName: groceries.name,
      month: "2026-12",
      currency: "UAH",
      limit: 1000,
      spent: 1100,
      remaining: -100,
      usedPercent: 110,
      state: BudgetState.Exceeded,
    };
    const { user, dialog } = await openNewTransaction();

    await user.selectOptions(dialog.getByRole("combobox", { name: "Категорія" }), groceries.name);
    await user.type(dialog.getByRole("textbox", { name: "Сума" }), "100");
    await user.click(dialog.getByRole("button", { name: "Внести" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Бюджет «Продукти»: перевищено");
  });

  it("keeps the form open and shows the server's reason when it rejects the expense", async () => {
    server.use(
      http.post("*/api/households/:householdId/expenses", () =>
        HttpResponse.json({ title: "category.archived", status: 409 }, { status: 409 })),
    );
    const { user, dialog, dialogElement } = await openNewTransaction();

    await user.selectOptions(dialog.getByRole("combobox", { name: "Категорія" }), groceries.name);
    await user.type(dialog.getByRole("textbox", { name: "Сума" }), "100");
    await user.click(dialog.getByRole("button", { name: "Внести" }));

    expect(await dialog.findByRole("alert")).toHaveTextContent("Категорію архівовано.");
    expect(dialogElement).toBeInTheDocument();
  });

  it("closes the dialog on Cancel and returns focus to the button that opened it", async () => {
    const { user, dialog } = await openNewTransaction();

    await user.click(dialog.getByRole("button", { name: "Скасувати" }));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "+ Нова транзакція" })).toHaveFocus();
  });
});
