import { fireEvent, screen, within } from "@testing-library/react";
import { http } from "msw";
import { describe, expect, it } from "vitest";
import { PaymentMethod, RecurrenceFrequency, TemplateState } from "../api/types";
import { addMonths, monthOf, today } from "../lib/period";
import { closest } from "../test/dom";
import { renderApp } from "../test/render";
import { db, groceries, household, problem, server, template } from "../test/server";

const page = `/h/${household.id}/recurring`;
const recurringPath = `/api/households/${household.id}/recurring-transactions`;

/** Перше число минулого місяця: дата в минулому, за яку шаблон має одразу внести операцію. */
const lastMonthStart = `${addMonths(monthOf(today()), -1)}-01`;

async function openNewTemplate() {
  const app = renderApp(page);
  await app.user.click(await screen.findByRole("button", { name: "+ Новий шаблон" }));
  const dialog = within(screen.getByRole("dialog", { name: "Новий регулярний платіж" }));
  await app.user.selectOptions(dialog.getByRole("combobox", { name: "Категорія" }), groceries.name);
  await app.user.type(dialog.getByRole("textbox", { name: "Сума" }), "450");
  await app.user.type(dialog.getByRole("textbox", { name: "Отримувач" }), "Спортзал");
  return { ...app, dialog };
}

async function templateRow(counterparty: string) {
  return within(closest(await screen.findByText(counterparty), "tr"));
}

describe("RecurringPage", () => {
  it("creates a template and at once records the payments for dates already passed", async () => {
    db.nextProcess = { templatesProcessed: 1, transactionsCreated: 2, templatesPaused: 0 };
    const { user, dialog } = await openNewTemplate();
    fireEvent.change(dialog.getByLabelText("Початок"), { target: { value: lastMonthStart } });
    await user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Шаблон створено")).toBeInTheDocument();
    expect(await screen.findByText("Внесено операцій за минулі дати: 2")).toBeInTheDocument();
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(db.requests).toEqual([
      {
        method: "POST",
        path: recurringPath,
        body: {
          categoryId: groceries.id,
          amount: 450,
          currency: "UAH",
          frequency: RecurrenceFrequency.Monthly,
          interval: 1,
          startsOn: lastMonthStart,
          endsOn: null,
          note: null,
          counterparty: "Спортзал",
          paymentMethod: PaymentMethod.Card,
        },
      },
      { method: "POST", path: `${recurringPath}/process`, body: undefined },
    ]);
  });

  it("does not process anything for a template that starts in the future", async () => {
    const { user, dialog } = await openNewTemplate();
    fireEvent.change(dialog.getByLabelText("Початок"), { target: { value: `${addMonths(monthOf(today()), 1)}-01` } });
    await user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Шаблон створено")).toBeInTheDocument();
    expect(db.requests.map((r) => r.path)).toEqual([recurringPath]);
  });

  it("keeps the saved template and warns when the catch-up fails", async () => {
    server.use(http.post("*/api/households/:householdId/recurring-transactions/process", () => problem(503, "http.503")));
    const { user, dialog } = await openNewTemplate();
    fireEvent.change(dialog.getByLabelText("Початок"), { target: { value: lastMonthStart } });
    await user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Не вдалося внести операції за минулі дати")).toBeInTheDocument();
    expect(screen.getByText(/Натисніть «Згенерувати належні», щоб повторити\./)).toBeInTheDocument();
    // Форма закрита, тож повторне натискання «Зберегти» не створить другий шаблон.
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(db.requests.filter((r) => r.path === recurringPath)).toHaveLength(1);
    expect(await screen.findByText("Спортзал")).toBeInTheDocument();
  });

  it("pauses and resumes a template", async () => {
    const existing = template();
    db.templates = [existing];
    const app = renderApp(page);

    let row = await templateRow("Інтернет-провайдер");
    expect(row.getByText("Активний")).toBeInTheDocument();
    await app.user.click(row.getByRole("button", { name: "Пауза" }));

    expect(await screen.findByText("Шаблон призупинено")).toBeInTheDocument();
    row = await templateRow("Інтернет-провайдер");
    expect(await row.findByText("Призупинено")).toBeInTheDocument();
    await app.user.click(row.getByRole("button", { name: "Відновити" }));

    expect(await screen.findByText("Шаблон відновлено")).toBeInTheDocument();
    expect(await (await templateRow("Інтернет-провайдер")).findByText("Активний")).toBeInTheDocument();
    expect(db.requests.map((r) => r.path)).toEqual([`${recurringPath}/${existing.id}/pause`, `${recurringPath}/${existing.id}/resume`]);
  });

  it("shows why a template action failed", async () => {
    db.templates = [template()];
    server.use(http.post("*/api/households/:householdId/recurring-transactions/:id/pause", () => problem(404, "recurring.not_found")));
    const app = renderApp(page);

    await app.user.click((await templateRow("Інтернет-провайдер")).getByRole("button", { name: "Пауза" }));

    const toast = closest(await screen.findByText("Не вдалося виконати дію"), ".toast");
    expect(toast).toHaveTextContent("Шаблон не знайдено.");
    expect((await templateRow("Інтернет-провайдер")).getByText("Активний")).toBeInTheDocument();
  });

  it("opens a template prefilled and keeps its schedule", async () => {
    const existing = template({ state: TemplateState.Active, note: "Тариф 500 Мбіт" });
    db.templates = [existing];
    const app = renderApp(page);

    await app.user.click((await templateRow("Інтернет-провайдер")).getByRole("button", { name: "Змінити" }));
    const dialog = within(screen.getByRole("dialog", { name: "Зміна шаблону" }));
    expect(dialog.getByRole("combobox", { name: "Категорія" })).toHaveDisplayValue(groceries.name);
    const amount = dialog.getByRole("textbox", { name: "Сума" });
    expect(amount).toHaveValue("1200");
    expect(dialog.getByRole("textbox", { name: "Отримувач" })).toHaveValue("Інтернет-провайдер");
    expect(dialog.getByRole("textbox", { name: "Нотатка" })).toHaveValue("Тариф 500 Мбіт");
    // Розклад не редагується: поля дат і періодичності відсутні, натомість пояснення.
    expect(dialog.queryByLabelText("Початок")).not.toBeInTheDocument();
    expect(dialog.getByText(/Щоб змінити розклад, створіть новий шаблон/)).toBeInTheDocument();

    await app.user.clear(amount);
    await app.user.type(amount, "1350");
    await app.user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Шаблон змінено")).toBeInTheDocument();
    expect(db.requests).toEqual([
      {
        method: "PUT",
        path: `${recurringPath}/${existing.id}`,
        body: { categoryId: groceries.id, amount: 1350, currency: "UAH", note: "Тариф 500 Мбіт", counterparty: "Інтернет-провайдер", paymentMethod: PaymentMethod.Card },
      },
    ]);
  });
});
