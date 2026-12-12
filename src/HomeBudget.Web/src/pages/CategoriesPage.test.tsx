import { screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { renderApp } from "../test/render";
import { db, groceries, household } from "../test/server";

const page = `/h/${household.id}/categories`;

describe("CategoriesPage", () => {
  it("creates a subcategory under the chosen parent", async () => {
    const { user } = renderApp(page);
    const groceriesRow = (await screen.findByText(groceries.name)).closest("li") as HTMLElement;

    await user.click(within(groceriesRow).getByRole("button", { name: "+ Під" }));
    const dialog = within(screen.getByRole("dialog", { name: "Нова категорія: витрати" }));
    expect(dialog.getByRole("combobox", { name: "Батьківська категорія" })).toHaveDisplayValue(groceries.name);
    await user.type(dialog.getByRole("textbox", { name: "Назва" }), "  Овочі  ");
    await user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(await screen.findByText("Категорію створено")).toBeInTheDocument();
    expect(db.requests).toEqual([
      {
        method: "POST",
        path: `/api/households/${household.id}/categories`,
        body: { name: "Овочі", kind: "Expense", parentId: groceries.id, color: "#2f6f5e", icon: null },
      },
    ]);
    expect(await screen.findByText("Овочі")).toBeInTheDocument();
  });

  it("rejects a blank name without calling the API", async () => {
    const { user } = renderApp(page);
    const expenses = (await screen.findByRole("heading", { name: "Витрати" })).closest(".card") as HTMLElement;

    await user.click(within(expenses).getByRole("button", { name: "+ Категорія" }));
    const dialog = within(screen.getByRole("dialog"));
    await user.type(dialog.getByRole("textbox", { name: "Назва" }), "   ");
    await user.click(dialog.getByRole("button", { name: "Зберегти" }));

    expect(dialog.getByRole("textbox", { name: "Назва" })).toHaveAccessibleDescription("Вкажіть назву");
    expect(db.requests).toEqual([]);
  });

  it("archives a category only after the second click", async () => {
    const { user } = renderApp(page);
    const groceriesRow = (await screen.findByText(groceries.name)).closest("li") as HTMLElement;

    await user.click(within(groceriesRow).getByRole("button", { name: "Архівувати" }));
    expect(db.requests).toEqual([]);
    await user.click(within(groceriesRow).getByRole("button", { name: "В архів?" }));

    expect(await screen.findByText("Категорію архівовано")).toBeInTheDocument();
    expect(db.requests).toEqual([{ method: "DELETE", path: `/api/households/${household.id}/categories/${groceries.id}`, body: undefined }]);
    expect(screen.queryByText(groceries.name)).not.toBeInTheDocument();
  });
});
