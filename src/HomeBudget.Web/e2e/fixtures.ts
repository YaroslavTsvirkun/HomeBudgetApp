import { expect, test as base, type Page } from "@playwright/test";

/** Новий обліковий запис для одного прогону: тести не залежать від користувачів, створених раніше. */
export function newAccount(label: string) {
  const id = `${label}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;
  return {
    email: `${id}@e2e.homebudget.test`,
    // Пароль лише для цього тестового облікового запису в локальному Keycloak.
    password: `E2e-${crypto.randomUUID()}`,
    firstName: "Тест",
    lastName: label,
  };
}

export type Account = ReturnType<typeof newAccount>;

/** Реєстрація у формі Keycloak; після неї застосунок відкриває список домогосподарств. */
export async function register(page: Page, account: Account) {
  await page.goto("/login");
  await page.getByRole("button", { name: "Створити обліковий запис" }).click();
  await page.locator("#email").waitFor();
  await page.locator("#firstName").fill(account.firstName);
  await page.locator("#lastName").fill(account.lastName);
  await page.locator("#email").fill(account.email);
  const username = page.locator("#username");
  if (await username.isVisible()) {
    await username.fill(account.email);
  }
  await page.locator("#password").fill(account.password);
  await page.locator("#password-confirm").fill(account.password);
  await page.locator("form#kc-register-form [type=submit]").click();
  await expect(page.getByRole("heading", { name: "Домогосподарства", exact: true })).toBeVisible();
}

/**
 * Вхід через уже відкриту сесію Keycloak зі збереженого стану: токени застосунок тримає в sessionStorage,
 * тож кожна нова сторінка входить заново, але без форми пароля.
 */
export async function signIn(page: Page) {
  await page.goto("/households");
  await page.getByRole("button", { name: "Увійти" }).click();
  await expect(page.getByRole("heading", { name: "Домогосподарства", exact: true })).toBeVisible();
}

/** Нове домогосподарство для одного тесту; повертає адресу його сторінок. */
export async function createHousehold(page: Page, name: string): Promise<string> {
  await page.getByRole("textbox", { name: "Назва" }).fill(name);
  await page.getByRole("button", { name: "Створити" }).click();
  await expect(page).toHaveURL(/\/h\/[0-9a-f-]{36}$/);
  await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
  return new URL(page.url()).pathname;
}

export async function createExpenseCategory(page: Page, home: string, name: string) {
  await page.goto(`${home}/categories`);
  const expenses = page.locator(".card").filter({ has: page.getByRole("heading", { name: "Витрати" }) });
  await expenses.getByRole("button", { name: "+ Категорія" }).click();
  const dialog = page.getByRole("dialog", { name: "Нова категорія: витрати" });
  await dialog.getByRole("textbox", { name: "Назва" }).fill(name);
  await dialog.getByRole("button", { name: "Зберегти" }).click();
  await expect(dialog).toBeHidden();
  await expect(expenses.getByText(name)).toBeVisible();
}

export async function addExpense(page: Page, home: string, category: string, amount: string) {
  await page.goto(`${home}/transactions`);
  await page.getByRole("button", { name: "+ Нова транзакція" }).click();
  const dialog = page.getByRole("dialog", { name: "Нова транзакція" });
  await dialog.getByRole("combobox", { name: "Категорія" }).selectOption({ label: category });
  await dialog.getByRole("textbox", { name: "Сума" }).fill(amount);
  await dialog.getByRole("button", { name: "Внести" }).click();
  await expect(dialog).toBeHidden();
}

interface Fixtures {
  /** Сторінки нового домогосподарства, створеного для тесту від імені користувача з auth.setup.ts. */
  home: string;
}

export const test = base.extend<Fixtures>({
  home: async ({ page }, provide, testInfo) => {
    await signIn(page);
    await provide(await createHousehold(page, `E2E ${testInfo.title.slice(0, 40)} ${Date.now()}`));
  },
});

export { expect };
