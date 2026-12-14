import { screen, waitFor, within } from "@testing-library/react";
import { http } from "msw";
import { describe, expect, it } from "vitest";
import { CategoryKind } from "../api/types";
import { addMonths, monthOf, monthPeriod, today } from "../lib/period";
import { closest } from "../test/dom";
import { renderApp } from "../test/render";
import { db, household, problem, salary, server } from "../test/server";

const page = `/h/${household.id}/reports`;

function lastQuery(report: string) {
  return db.reportQueries.findLast((q) => q.report === report)?.params;
}

function card(title: string) {
  return within(closest(screen.getByRole("heading", { name: title }), ".card"));
}

describe("ReportsPage", () => {
  it("explains that there is nothing to show for a period without operations", async () => {
    renderApp(page);

    expect(await screen.findByText("За цей період операцій немає.")).toBeInTheDocument();
    expect(await screen.findByText("За період операцій немає.")).toBeInTheDocument();
    expect(await screen.findByText("За період немає витрат.")).toBeInTheDocument();
    expect(screen.queryByRole("table")).not.toBeInTheDocument();
  });

  it("asks for the chosen period and type and keeps them in the address", async () => {
    const thisMonth = monthPeriod(monthOf(today()));
    const lastMonth = monthPeriod(addMonths(monthOf(today()), -1));
    const app = renderApp(page);
    await screen.findByText("За період немає витрат.");
    expect(lastQuery("summary")).toEqual(thisMonth);
    expect(lastQuery("categories")).toEqual({ ...thisMonth, kind: CategoryKind.Expense });

    await app.user.click(screen.getByRole("button", { name: "Минулий місяць" }));
    await waitFor(() => expect(lastQuery("summary")).toEqual(lastMonth));
    expect(screen.getByRole("button", { name: "Минулий місяць" })).toHaveAttribute("aria-pressed", "true");

    db.reports.breakdown = {
      ...db.reports.breakdown,
      kind: CategoryKind.Income,
      currencies: [
        {
          currency: "UAH",
          total: 42000,
          previousTotal: 40000,
          changePercent: 5,
          averagePerDay: 1354.84,
          categories: [{ categoryId: salary.id, categoryName: salary.name, parentName: null, amount: 42000, count: 2, sharePercent: 100, previousAmount: 40000, changePercent: 5 }],
        },
      ],
    };
    await app.user.click(card("Структура за категоріями").getByRole("button", { name: "Доходи" }));

    await waitFor(() => expect(lastQuery("categories")).toEqual({ ...lastMonth, kind: CategoryKind.Income }));
    const row = closest(await screen.findByText(salary.name, { selector: "td" }), "tr");
    expect(row).toHaveTextContent(/42\s000,00.*100.*%/);
    // Зростання доходів — добра новина, тож зміна позначена як позитивна.
    expect(within(row).getAllByRole("cell").at(-1)).toHaveClass("positive");

    await app.user.click(screen.getByRole("button", { name: "6 міс." }));
    await waitFor(() => expect(lastQuery("trend")).toEqual({ from: monthPeriod(addMonths(monthOf(today()), -5)).from, to: thisMonth.to }));
  });

  it("shows the reason when a report cannot be loaded", async () => {
    server.use(http.get("*/api/households/:householdId/reports/summary", () => problem(400, "report.period.too_long")));
    renderApp(page);

    expect(await screen.findByText("Період звіту задовгий.")).toBeInTheDocument();
    // Інші звіти від цієї помилки не залежать.
    expect(await screen.findByText("За період немає витрат.")).toBeInTheDocument();
  });
});
