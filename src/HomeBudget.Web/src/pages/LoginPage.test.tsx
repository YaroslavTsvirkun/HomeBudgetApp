import { screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { renderApp } from "../test/render";
import { db, household, user } from "../test/server";

describe("sign-in", () => {
  it("sends a visitor without an account to the login page", async () => {
    renderApp(`/h/${household.id}/transactions`, { signedIn: false });

    expect(await screen.findByRole("heading", { name: "Домашній бюджет" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Зареєструватися" })).toBeInTheDocument();
  });

  it("registers, signs in and opens the only household", async () => {
    const app = renderApp("/login", { signedIn: false });

    await app.user.type(screen.getByRole("textbox", { name: "Ім’я" }), ` ${user.displayName} `);
    await app.user.type(screen.getByRole("textbox", { name: "E-mail" }), user.email);
    await app.user.click(screen.getByRole("button", { name: "Зареєструватися" }));

    // Єдине домогосподарство відкривається одразу; GET /users/me з X-User-Id вдався, інакше входу не було б.
    expect(await screen.findByRole("combobox", { name: "Домогосподарство" })).toHaveDisplayValue(household.name);
    expect(screen.getByText(user.email)).toBeInTheDocument();
    expect(db.requests).toEqual([{ method: "POST", path: "/api/users", body: { displayName: user.displayName, email: user.email } }]);
  });

  it("shows the unknown-household message for a household the user cannot open", async () => {
    renderApp("/h/00000000-0000-4000-8000-000000000000");

    expect(await screen.findByText("Домогосподарство не знайдено або у вас немає до нього доступу.")).toBeInTheDocument();
  });
});
