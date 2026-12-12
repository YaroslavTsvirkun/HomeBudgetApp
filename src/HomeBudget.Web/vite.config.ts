import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

// Aspire passes the API address through service discovery variables;
// a standalone `npm run dev` falls back to the API's launch profile.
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
  },
});
