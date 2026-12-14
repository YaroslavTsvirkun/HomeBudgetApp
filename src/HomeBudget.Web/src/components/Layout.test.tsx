import { screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { renderApp } from "../test/render";
import { household } from "../test/server";

describe("HouseholdLayout navigation menu", () => {
  it("opens the menu from the top bar and closes it on Escape or after choosing a section", async () => {
    const app = renderApp(`/h/${household.id}/categories`);

    const menu = await screen.findByRole("button", { name: "Меню" });
    const sidebar = screen.getByRole("complementary", { name: "Навігація" });
    expect(menu).toHaveAttribute("aria-expanded", "false");
    expect(menu).toHaveAttribute("aria-controls", sidebar.id);
    expect(within(screen.getByRole("banner")).getByText("Категорії")).toBeInTheDocument();

    await app.user.click(menu);
    expect(menu).toHaveAttribute("aria-expanded", "true");
    expect(sidebar).toHaveClass("open");
    // Фокус переходить у меню, щоб ним можна було керувати з клавіатури.
    expect(within(sidebar).getAllByRole("link")[0]).toHaveFocus();

    await app.user.keyboard("{Escape}");
    expect(menu).toHaveAttribute("aria-expanded", "false");
    expect(menu).toHaveFocus();

    // Розділ, який уже відкрито: адреса не змінюється, але меню однаково закривається.
    await app.user.click(menu);
    await app.user.click(within(sidebar).getByRole("link", { name: /Категорії/ }));
    expect(menu).toHaveAttribute("aria-expanded", "false");

    await app.user.click(menu);
    await app.user.click(within(sidebar).getByRole("link", { name: /Бюджети/ }));
    expect(await screen.findByRole("heading", { name: "Бюджети", level: 1 })).toBeInTheDocument();
    expect(menu).toHaveAttribute("aria-expanded", "false");
    expect(sidebar).not.toHaveClass("open");
  });
});
