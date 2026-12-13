import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { App } from "../App";
import { ToastProvider } from "../components/Toasts";
import { SessionProvider } from "../session/SessionContext";
import { fakeAuthClient, testToken } from "./auth";

interface RenderOptions {
  /** Чи є збережений вхід; за замовчуванням користувач уже ввійшов. */
  signedIn?: boolean;
  /** Токен доступу збереженого входу; інший, ніж testToken, API відхилить із 401. */
  token?: string;
}

/**
 * Рендерить увесь застосунок за адресою path, як у браузері, але з роутером у пам'яті,
 * окремим кешем запитів і підробленим провайдером входу для кожного тесту.
 */
export function renderApp(path: string, { signedIn = true, token = testToken }: RenderOptions = {}) {
  const auth = fakeAuthClient(signedIn ? { accessToken: token } : null);
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });
  const events = userEvent.setup();
  const result = render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[path]}>
        <ToastProvider>
          <SessionProvider client={auth}>
            <App />
          </SessionProvider>
        </ToastProvider>
      </MemoryRouter>
    </QueryClientProvider>,
  );
  return { ...result, user: events, auth };
}
