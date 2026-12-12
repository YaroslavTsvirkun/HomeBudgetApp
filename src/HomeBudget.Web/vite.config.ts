import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

// Aspire передає адресу API через змінні service discovery;
// окремий `npm run dev` бере адресу з профілю запуску API.
const apiTarget =
  process.env.services__api__https__0 ??
  process.env.services__api__http__0 ??
  "http://localhost:5000";

export default defineConfig({
  plugins: [react()],
  server: {
    port: Number(process.env.PORT ?? 5173),
    strictPort: process.env.PORT !== undefined,
    proxy: {
      "/api": { target: apiTarget, changeOrigin: true, secure: false },
    },
  },
  test: {
    environment: "jsdom",
    setupFiles: ["./src/test/setup.ts"],
  },
});
