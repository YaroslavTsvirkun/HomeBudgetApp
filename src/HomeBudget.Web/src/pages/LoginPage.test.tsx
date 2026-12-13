import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { renderApp } from "../test/render";
import { testToken } from "../test/auth";
import { household, user } from "../test/server";

describe("sign-in", () => {
  it("sends a visitor without a session to the login page and back after signing in", async () => {
    const app = renderApp(`/h/${household.id}/transactions?kind=Expense`, { signedIn: false });

    await app.user.click(await screen.findByRole("button", { name: "Увійти" }));

    expect(app.auth.signIn).toHaveBeenCalledWith({ returnTo: `/h/${household.id}/transactions?kind=Expense`, register: false });
  });

  it("opens the provider's registration form", async () => {
    const app = renderApp("/login", { signedIn: false });

    await app.user.click(await screen.findByRole("button", { name: "Створити обліковий запис" }));

    expect(app.auth.signIn).toHaveBeenCalledWith({ returnTo: "/", register: true });
  });

  it("opens the only household of a signed-in user", async () => {
    renderApp("/login");

    expect(await screen.findByRole("combobox", { name: "Домогосподарство" })).toHaveDisplayValue(household.name);
    expect(screen.getByText(user.email)).toBeInTheDocument();
  });

  it("renews an expired token once and repeats the request", async () => {
    const app = renderApp("/households", { token: "expired" });
    app.auth.renew.mockResolvedValueOnce({ accessToken: testToken });

    // Після попереднього тесту jsdom ще дорендерює графіки дашборда, тож перша відповідь приходить пізніше за звичайну секунду.
    expect(await screen.findByText(`Ви увійшли як ${user.displayName} (${user.email})`, {}, { timeout: 5000 })).toBeInTheDocument();
    expect(app.auth.renew).toHaveBeenCalledTimes(1);
  });

  it("returns to the login page when the session cannot be renewed", async () => {
    const app = renderApp("/", { token: "expired" });

    expect(await screen.findByRole("button", { name: "Увійти" })).toBeInTheDocument();
    expect(app.auth.renew).toHaveBeenCalledTimes(1);
  });

  it("signs out in the provider and forgets cached data", async () => {
    const app = renderApp("/");

    await app.user.click(await screen.findByRole("button", { name: "Вийти" }));

    await waitFor(() => expect(app.auth.signOut).toHaveBeenCalledTimes(1));
    expect(await screen.findByRole("button", { name: "Увійти" })).toBeInTheDocument();
  });

  it("shows the unknown-household message for a household the user cannot open", async () => {
    renderApp("/h/00000000-0000-4000-8000-000000000000");

    expect(await screen.findByText("Домогосподарство не знайдено або у вас немає до нього доступу.")).toBeInTheDocument();
  });
});
