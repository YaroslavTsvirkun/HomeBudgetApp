import { createExpenseCategory, expect, test } from "./fixtures";

/** Перше число минулого місяця за київським часом: щомісячний шаблон з цієї дати має вже дві операції. */
function lastMonthStart(): string {
  const [year, month] = new Intl.DateTimeFormat("en-CA", { timeZone: "Europe/Kyiv", year: "numeric", month: "2-digit" })
    .format(new Date())
    .split("-")
    .map(Number);
  const date = new Date(Date.UTC(year ?? 0, (month ?? 1) - 2, 1));
  return date.toISOString().slice(0, 10);
}

test("creates a monthly payment and records the dates already passed", async ({ page, home }) => {
  await createExpenseCategory(page, home, "Оренда");

  await page.goto(`${home}/recurring`);
  await page.getByRole("button", { name: "+ Новий шаблон" }).click();
  const dialog = page.getByRole("dialog", { name: "Новий регулярний платіж" });
  await dialog.getByRole("combobox", { name: "Категорія" }).selectOption({ label: "Оренда" });
  await dialog.getByRole("textbox", { name: "Сума" }).fill("12000");
  await dialog.getByRole("textbox", { name: "Отримувач" }).fill("Орендодавець");
  await dialog.getByLabel("Початок").fill(lastMonthStart());
  await dialog.getByRole("button", { name: "Зберегти" }).click();

  await expect(page.getByText("Шаблон створено")).toBeVisible();
  await expect(page.getByText("Внесено операцій за минулі дати: 2")).toBeVisible();
  const row = page.getByRole("row").filter({ hasText: "Орендодавець" });
  await expect(row).toContainText("Активний");
  await expect(row).toContainText("виконано: 2");

  await page.goto(`${home}/transactions?period=last3Months`);
  await expect(page.getByRole("row").filter({ hasText: "Орендодавець" })).toHaveCount(2);
  await expect(page.getByRole("row").filter({ hasText: "регулярний" })).toHaveCount(2);

  await page.goto(`${home}/recurring`);
  await page.getByRole("row").filter({ hasText: "Орендодавець" }).getByRole("button", { name: "Пауза" }).click();
  await expect(page.getByRole("row").filter({ hasText: "Орендодавець" })).toContainText("Призупинено");
});
