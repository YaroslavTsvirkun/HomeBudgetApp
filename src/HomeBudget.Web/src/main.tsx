import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ApiError } from "./api/client";
import { App } from "./App";
import { createOidcClient } from "./auth/authClient";
import { registerServiceWorker } from "./lib/offline";
import { applyTheme, readTheme } from "./lib/theme";
import { ToastProvider } from "./components/Toasts";
import { SessionProvider } from "./session/SessionContext";
import "./styles.css";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: false,
      // Помилки клієнта (валідація, доступ) не зникнуть від повторної спроби.
      retry: (count, error) => !(error instanceof ApiError && error.status < 500) && count < 2,
    },
  },
});

// Тема до першого рендеру, щоб сторінка не блимала світлою, коли обрано темну.
applyTheme(readTheme());
registerServiceWorker();

const authClient = createOidcClient(import.meta.env.VITE_OIDC_AUTHORITY, import.meta.env.VITE_OIDC_CLIENT_ID);

const root = document.getElementById("root");
if (!root) {
  throw new Error("Root element is missing.");
}

createRoot(root).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <ToastProvider>
          <SessionProvider client={authClient}>
            <App />
          </SessionProvider>
        </ToastProvider>
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
);
