import { addExpense, createExpenseCategory, expect, test } from "./fixtures";

test("warns when an expense exceeds the monthly limit", async ({ page, home }) => {
  await createExpenseCategory(page, home, "Кава");

  await page.goto(`${home}/budgets`);
  await page.getByRole("button", { name: "+ Новий ліміт" }).click();
  const dialog = page.getByRole("dialog", { name: "Новий ліміт" });
  await dialog.getByRole("combobox", { name: "Категорія витрат" }).selectOption({ label: "Кава" });
  await dialog.getByRole("textbox", { name: "Ліміт на місяць" }).fill("100");
  await dialog.getByRole("button", { name: "Зберегти" }).click();
  await expect(page.getByText("Ліміт встановлено")).toBeVisible();

  await addExpense(page, home, "Кава", "150");
  await expect(page.getByRole("alert").filter({ hasText: "Бюджет «Кава»: перевищено" })).toBeVisible();

  await page.goto(`${home}/budgets`);
  const card = page.locator(".budget-card").filter({ has: page.getByRole("heading", { name: "Кава" }) });
  await expect(card.locator(".badge").first()).toHaveText("Перевищено");
  await expect(card.getByText("Використано").locator("..")).toContainText("150");
});
