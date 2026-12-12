import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { App } from "../App";
import { ToastProvider } from "../components/Toasts";
import { saveSession, signIn } from "../session/session";
import { SessionProvider } from "../session/SessionContext";
import { user } from "./server";

/**
 * Рендерить увесь застосунок за адресою path, як у браузері, але з роутером у пам'яті
 * й окремим кешем запитів для кожного тесту. За замовчуванням користувач уже ввійшов.
 */
export function renderApp(path: string, { signedIn = true }: { signedIn?: boolean } = {}) {
  if (signedIn) {
    saveSession(signIn({ currentId: null, accounts: [] }, user));
  }
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });
  const events = userEvent.setup();
  const result = render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[path]}>
        <ToastProvider>
          <SessionProvider>
            <App />
          </SessionProvider>
        </ToastProvider>
      </MemoryRouter>
    </QueryClientProvider>,
  );
  return { ...result, user: events };
}
