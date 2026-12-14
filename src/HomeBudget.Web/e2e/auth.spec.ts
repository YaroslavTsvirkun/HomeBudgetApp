import { test, expect } from "@playwright/test";
import { newAccount, register } from "./fixtures";

// Без збереженої сесії: сценарій сам реєструє користувача, виходить і входить знову паролем.
test.use({ storageState: { cookies: [], origins: [] } });

test("registers, signs out and signs in again with the password", async ({ page }) => {
  const account = newAccount("auth");
  await register(page, account);
  await expect(page.getByText(`Ви увійшли як ${account.firstName} ${account.lastName}`, { exact: false })).toBeVisible();

  await page.getByRole("button", { name: "Вийти" }).click();
  await expect(page.getByRole("button", { name: "Увійти" })).toBeVisible();

  await page.getByRole("button", { name: "Увійти" }).click();
  await page.locator("#username").fill(account.email);
  await page.locator("#password").fill(account.password);
  await page.locator("#kc-login").click();
  await expect(page.getByRole("heading", { name: "Домогосподарства", exact: true })).toBeVisible();
  await expect(page.getByText(account.email, { exact: false })).toBeVisible();
});
