import { defineConfig, devices } from "@playwright/test";

// Наскрізні тести працюють із застосунком, який запускає Aspire: Vite, API, PostgreSQL і Keycloak.
// Якщо AppHost уже працює (локальна розробка), Playwright використовує його; інакше запускає сам і чекає на клієнт.
const baseURL = process.env.E2E_BASE_URL ?? "http://localhost:5173";

export default defineConfig({
  testDir: "./e2e",
  outputDir: "./test-results/e2e",
  // Сценарії працюють з однією базою, але кожен створює власне домогосподарство, тож їх можна запускати паралельно.
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  workers: process.env.CI ? 2 : undefined,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: process.env.CI ? [["github"], ["html", { open: "never", outputFolder: "playwright-report" }]] : [["list"]],
  use: {
    baseURL,
    locale: "uk-UA",
    timezoneId: "Europe/Kyiv",
    // Aspire запускає Keycloak по HTTPS із сертифікатом розробника .NET, якому браузер у CI не довіряє.
    ignoreHTTPSErrors: true,
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [
    { name: "setup", testMatch: /auth\.setup\.ts/ },
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"], storageState: "e2e/.auth/user.json" },
      dependencies: ["setup"],
    },
  ],
  webServer: {
    command: "dotnet run --project ../HomeBudget.AppHost --launch-profile http",
    url: baseURL,
    reuseExistingServer: !process.env.CI,
    // Перший запуск тягне образи PostgreSQL і Keycloak та застосовує міграції.
    timeout: 10 * 60_000,
    stdout: "pipe",
  },
});
