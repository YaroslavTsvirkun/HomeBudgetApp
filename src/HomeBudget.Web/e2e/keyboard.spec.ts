import type { Locator } from "@playwright/test";
import { createExpenseCategory, expect, test } from "./fixtures";

/**
 * Натискає Tab потрібну кількість разів і щоразу перевіряє, що фокус не потрапив на сторінку під модальним діалогом.
 * Після останнього поля браузер може передати фокус власному інтерфейсу (тоді activeElement — body), це не вихід із діалогу.
 */
async function tabWithin(container: Locator, presses: number): Promise<void> {
  expect(await container.evaluate((dialog) => document.activeElement === document.body || dialog.contains(document.activeElement))).toBe(true);
  if (presses > 0) {
    await container.page().keyboard.press("Tab");
    await tabWithin(container, presses - 1);
  }
}

test("works with the transaction dialog from the keyboard alone", async ({ page, home }) => {
  await createExpenseCategory(page, home, "Аптека");
  await page.goto(`${home}/transactions`);

  const open = page.getByRole("button", { name: "+ Нова транзакція" });
  await open.focus();
  await page.keyboard.press("Enter");
  const dialog = page.getByRole("dialog", { name: "Нова транзакція" });
  await expect(dialog).toBeVisible();
  // Фокус переходить у діалог і не виходить на сторінку під ним.
  await expect(dialog.locator(":focus")).toHaveCount(1);
  await tabWithin(dialog, 15);

  await page.keyboard.press("Escape");
  await expect(dialog).toBeHidden();
  await expect(open).toBeFocused();

  await page.keyboard.press("Enter");
  await expect(dialog).toBeVisible();
  // Надсилання без обов'язкових полів переводить фокус на перше поле з помилкою.
  await dialog.getByRole("button", { name: "Внести" }).press("Enter");
  const category = dialog.getByRole("combobox", { name: "Категорія" });
  await expect(category).toBeFocused();
  await expect(category).toHaveAttribute("aria-invalid", "true");

  await category.selectOption({ label: "Аптека" });
  await page.keyboard.press("Tab");
  await page.keyboard.type("75,5");
  await page.keyboard.press("Enter");

  await expect(dialog).toBeHidden();
  await expect(page.getByText("Витрату внесено")).toBeVisible();
  await expect(page.getByRole("row").filter({ hasText: "Аптека" })).toContainText("75,50");
});
