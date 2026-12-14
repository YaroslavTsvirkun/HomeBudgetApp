import { addExpense, createExpenseCategory, expect, test } from "./fixtures";

test("keeps transaction filters in the address and restores them after a reload", async ({ page, home }) => {
  await createExpenseCategory(page, home, "Транспорт");
  await addExpense(page, home, "Транспорт", "42");

  await page.getByLabel("Тип").selectOption({ label: "Витрати" });
  await page.getByLabel("Категорія", { exact: true }).selectOption({ label: "Транспорт" });
  await page.getByRole("button", { name: "Минулий місяць" }).click();
  await expect(page).toHaveURL(/kind=Expense/);
  await expect(page).toHaveURL(/period=lastMonth/);
  await expect(page).toHaveURL(/category=[0-9a-f-]{36}/);
  await expect(page.getByRole("row").filter({ hasText: "Транспорт" })).toHaveCount(0);

  // Посилання з фільтром відкривається в тому самому стані, зокрема після перезавантаження сторінки.
  await page.reload();
  await expect(page.getByRole("button", { name: "Минулий місяць" })).toHaveAttribute("aria-pressed", "true");
  await expect(page.getByLabel("Тип")).toHaveValue("Expense");
  await expect(page.getByLabel("Категорія", { exact: true }).locator("option:checked")).toHaveText("Транспорт");

  await page.getByRole("button", { name: "Цей місяць" }).click();
  await expect(page).not.toHaveURL(/period=/);
  await expect(page.getByRole("row").filter({ hasText: "Транспорт" })).toHaveCount(1);
});
