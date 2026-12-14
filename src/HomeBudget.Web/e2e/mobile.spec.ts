import { addExpense, createExpenseCategory, expect, test } from "./fixtures";

// Найвужчий поширений телефон: без горизонтальної прокрутки сторінки, меню висувне, таблиця операцій — картки.
test.use({ viewport: { width: 375, height: 812 }, hasTouch: true });

test("fits a 375 px phone screen", async ({ page, home }) => {
  await createExpenseCategory(page, home, "Продукти");
  await addExpense(page, home, "Продукти", "99,90");

  const menu = page.getByRole("button", { name: "Меню" });
  const navigation = page.getByRole("complementary", { name: "Навігація" });
  await expect(navigation).toBeHidden();
  await menu.click();
  await expect(navigation).toBeVisible();
  await navigation.getByRole("link", { name: /Транзакції/ }).click();
  await expect(navigation).toBeHidden();

  const row = page.getByRole("row").filter({ hasText: "Продукти" });
  await expect(row).toHaveCSS("display", "block");
  await expect(row.locator("td[data-label='Сума']")).toContainText("99,90");

  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(overflow).toBeLessThanOrEqual(0);

  // Цілі дотику не менші за 44 px; для прапорця ціллю є весь підпис разом із ним.
  const targets = ".content :is(.btn, select, input:not([type=checkbox]), label.checkbox):visible";
  const heights = await page.locator(targets).evaluateAll((elements) =>
    elements.map((element) => element.getBoundingClientRect().height));
  expect(heights.length).toBeGreaterThan(0);
  expect(Math.min(...heights)).toBeGreaterThanOrEqual(44);

  await page.getByRole("button", { name: "+ Нова транзакція" }).click();
  const dialog = page.getByRole("dialog", { name: "Нова транзакція" });
  await expect(dialog).toBeVisible();
  expect((await dialog.boundingBox())?.width).toBe(375);
  await expect(dialog.getByRole("textbox", { name: "Сума" })).toHaveAttribute("inputmode", "decimal");
});
