import { screen, waitFor, within } from "@testing-library/react";
import { http, HttpResponse } from "msw";
import { describe, expect, it, vi } from "vitest";
import { BudgetState, CategoryKind } from "../api/types";
import { monthOf, monthPeriod, today } from "../lib/period";
import { closest } from "../test/dom";
import { renderApp } from "../test/render";
import { db, groceries, household, salary, server, transaction } from "../test/server";
import { pageSize } from "./TransactionsPage";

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

    const row = closest(await screen.findByText("Сільпо"), "tr");
    expect(within(row).getByText("Продукти")).toBeInTheDocument();
    expect(within(row).getByText(/250,50/)).toBeInTheDocument();
  });

  it("loads the next page on demand and shows totals of the whole filter", async () => {
    db.transactions = [
      ...Array.from({ length: pageSize + 5 }, (_, i) =>
        transaction({ amount: 10, counterparty: `Магазин ${i + 1}`, createdAtUtc: `2026-12-01T10:${String(59 - i).padStart(2, "0")}:00Z` })),
      transaction({ kind: CategoryKind.Income, categoryId: salary.id, categoryName: salary.name, amount: 5000, occurredOn: "2026-11-30" }),
    ];
    const app = renderApp(page);

    expect(await screen.findByText(`Показано ${pageSize} з ${pageSize + 6}`)).toBeInTheDocument();
    // Підсумки рахує API за всім фільтром, а не за першою сторінкою.
    expect(screen.getByText(/доходи/).parentElement).toHaveTextContent(/доходи 5\s000,00.*витрати 550,00/);
    expect(screen.queryByText("Магазин 51")).not.toBeInTheDocument();

    await app.user.click(screen.getByRole("button", { name: "Показати ще" }));

    expect(await screen.findByText("Магазин 51")).toBeInTheDocument();
    expect(screen.getByText(`Показано ${pageSize + 6} з ${pageSize + 6}`)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Показати ще" })).not.toBeInTheDocument();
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

  it("exports every transaction of the current filter, not only the loaded page", async () => {
    db.transactions = Array.from({ length: 205 }, (_, i) => transaction({ amount: i + 1, counterparty: `Магазин ${i + 1}` }));
    const files: Blob[] = [];
    const names: string[] = [];
    URL.createObjectURL = vi.fn<(blob: Blob) => string>((blob) => {
      files.push(blob);
      return "blob:export";
    });
    URL.revokeObjectURL = vi.fn<(url: string) => void>();
    const click = vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function record(this: HTMLAnchorElement) {
      names.push(this.download);
    });
    const app = renderApp(page);

    await app.user.click(await screen.findByRole("button", { name: "Експорт CSV" }));

    expect(await screen.findByText("Операцій у файлі: 205.")).toBeInTheDocument();
    const period = monthPeriod(monthOf(today()));
    expect(names).toEqual([`transactions-${period.from}-${period.to}.csv`]);
    const text = await files[0]?.text();
    // Заголовок і 205 рядків: експорт пройшов обидві сторінки API по 200 операцій.
    expect(text?.trimEnd().split("\r\n")).toHaveLength(206);
    expect(text).toContain(";Магазин 205;");
    click.mockRestore();
  });

  it("tells the user when the export fails", async () => {
    server.use(http.get("*/api/households/:householdId/transactions", ({ request }) =>
      new URL(request.url).searchParams.get("take") === "200"
        ? HttpResponse.json({ title: "http.500", status: 500 }, { status: 500 })
        : undefined));
    const app = renderApp(page);

    await app.user.click(await screen.findByRole("button", { name: "Експорт CSV" }));

    expect(await screen.findByText("Не вдалося експортувати")).toBeInTheDocument();
  });
});
