import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { applyTheme, readTheme } from "../lib/theme";
import { ThemeSwitch } from "./ThemeSwitch";

describe("ThemeSwitch", () => {
  it("follows the system until the user chooses a theme and remembers the choice", async () => {
    const user = userEvent.setup();
    render(<ThemeSwitch />);
    const select = screen.getByRole("combobox", { name: "Тема" });
    expect(select).toHaveDisplayValue("Як у системі");
    expect(document.documentElement).not.toHaveAttribute("data-theme");

    await user.selectOptions(select, "Темна");
    expect(document.documentElement).toHaveAttribute("data-theme", "dark");
    expect(readTheme()).toBe("dark");

    await user.selectOptions(select, "Як у системі");
    expect(document.documentElement).not.toHaveAttribute("data-theme");
    expect(localStorage.length).toBe(0);
  });

  it("ignores an unknown stored value", () => {
    localStorage.setItem("homebudget:theme", "sepia");
    expect(readTheme()).toBe("system");
    applyTheme(readTheme());
    expect(document.documentElement).not.toHaveAttribute("data-theme");
  });
});
