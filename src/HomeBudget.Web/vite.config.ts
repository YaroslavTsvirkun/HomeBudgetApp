import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

// Aspire передає адресу API через змінні service discovery;
// окремий `npm run dev` бере адресу з профілю запуску API.
const apiTarget =
  process.env.services__api__https__0 ??
  process.env.services__api__http__0 ??
  "http://localhost:5000";

// Keycloak: адреса реалму й публічний клієнт із realm-файлу AppHost. Під Aspire адресу дає service discovery;
// Aspire запускає Keycloak по HTTPS із сертифікатом розробника .NET.
const keycloak = process.env.services__keycloak__https__0 ?? process.env.services__keycloak__http__0 ?? "https://localhost:8080";
const oidcAuthority = process.env.VITE_OIDC_AUTHORITY ?? `${keycloak.replace(/\/$/, "")}/realms/homebudget`;
const oidcClientId = process.env.VITE_OIDC_CLIENT_ID ?? "homebudget-web";

export default defineConfig({
  plugins: [react()],
  define: {
    "import.meta.env.VITE_OIDC_AUTHORITY": JSON.stringify(oidcAuthority),
    "import.meta.env.VITE_OIDC_CLIENT_ID": JSON.stringify(oidcClientId),
  },
  server: {
    port: Number(process.env.PORT ?? 5173),
    strictPort: process.env.PORT !== undefined,
    proxy: {
      "/api": { target: apiTarget, changeOrigin: true, secure: false },
    },
  },
  // `npm run preview` віддає збірку для розгортання: лише в ній працює service worker (PWA, перегляд без мережі).
  preview: {
    proxy: {
      "/api": { target: apiTarget, changeOrigin: true, secure: false },
    },
  },
  test: {
    environment: "jsdom",
    setupFiles: ["./src/test/setup.ts"],
    testTimeout: 15_000,
    // Наскрізні тести Playwright (e2e/) запускаються окремо, проти застосунку під Aspire.
    include: ["src/**/*.test.{ts,tsx}"],
  },
});
