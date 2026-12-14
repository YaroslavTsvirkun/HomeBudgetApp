import { test as setup } from "@playwright/test";
import { newAccount, register } from "./fixtures";

// Один користувач на прогін: сесія Keycloak (кукі) зберігається й підхоплюється рештою тестів.
setup("register the user for the scenarios", async ({ page }) => {
  await register(page, newAccount("main"));
  await page.context().storageState({ path: "e2e/.auth/user.json" });
});
