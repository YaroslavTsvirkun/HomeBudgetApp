import { screen, within } from "@testing-library/react";
import { http } from "msw";
import { describe, expect, it } from "vitest";
import { HouseholdRole } from "../api/types";
import { closest } from "../test/dom";
import { renderApp } from "../test/render";
import { db, household, partner, problem, server, user } from "../test/server";

const page = `/h/${household.id}/members`;
const membersPath = `/api/households/${household.id}/members`;

describe("MembersPage", () => {
  it("changes the role of a member", async () => {
    const app = renderApp(page);

    const role = await screen.findByRole("combobox", { name: `Роль ${partner.displayName}` });
    expect(role).toHaveDisplayValue("Учасник");
    await app.user.selectOptions(role, "Спостерігач");

    expect(await screen.findByText("Роль змінено")).toBeInTheDocument();
    expect(db.requests).toEqual([{ method: "PUT", path: `${membersPath}/${partner.userId}`, body: { role: HouseholdRole.Viewer } }]);
    expect(await screen.findByRole("combobox", { name: `Роль ${partner.displayName}` })).toHaveDisplayValue("Спостерігач");
  });

  it("explains why the last owner cannot give up the role", async () => {
    server.use(http.put("*/api/households/:householdId/members/:userId", () => problem(409, "household.owner.required")));
    const app = renderApp(page);

    const own = await screen.findByRole("combobox", { name: `Роль ${user.displayName}` });
    await app.user.selectOptions(own, "Учасник");

    const toast = closest(await screen.findByText("Не вдалося виконати дію"), ".toast");
    expect(toast).toHaveTextContent("У домогосподарстві має залишатися хоча б один власник.");
    expect(await screen.findByRole("combobox", { name: `Роль ${user.displayName}` })).toHaveDisplayValue("Власник");
  });

  it("leaves the household after confirmation and returns to the list", async () => {
    const app = renderApp(page);

    await app.user.click(await screen.findByRole("button", { name: "Вийти з домогосподарства" }));
    expect(db.requests).toEqual([]);
    await app.user.click(screen.getByRole("button", { name: "Точно вийти?" }));

    expect(await screen.findByText("Ви вийшли з домогосподарства")).toBeInTheDocument();
    expect(await screen.findByRole("heading", { name: "Домогосподарства" })).toBeInTheDocument();
    expect(screen.getByText(/Ви ще не берете участі в жодному домогосподарстві/)).toBeInTheDocument();
    expect(db.requests).toEqual([{ method: "POST", path: `/api/households/${household.id}/leave`, body: undefined }]);
  });

  it("prefills the household name and renames it only after a change", async () => {
    const app = renderApp(page);

    const renameCard = within(closest(await screen.findByRole("heading", { name: "Назва домогосподарства" }), ".card"));
    const name = renameCard.getByRole("textbox", { name: "Назва" });
    const rename = renameCard.getByRole("button", { name: "Перейменувати" });
    expect(name).toHaveValue(household.name);
    expect(rename).toBeDisabled();

    await app.user.clear(name);
    await app.user.type(name, "Родина Коваленків");
    await app.user.click(rename);

    expect(await screen.findByText("Назву змінено")).toBeInTheDocument();
    expect(db.requests).toEqual([{ method: "PUT", path: `/api/households/${household.id}`, body: { name: "Родина Коваленків" } }]);
    expect(await screen.findByRole("option", { name: "Родина Коваленків" })).toBeInTheDocument();
  });

  it("shows the API's reason when a member cannot be added", async () => {
    server.use(http.post("*/api/households/:householdId/members", () => problem(404, "user.not_found")));
    const app = renderApp(page);

    const addCard = within(closest(await screen.findByRole("heading", { name: "Додати учасника" }), ".card"));
    await app.user.type(addCard.getByRole("textbox", { name: "E-mail зареєстрованого користувача" }), "nobody@example.test");
    await app.user.click(addCard.getByRole("button", { name: "Додати" }));

    expect(await addCard.findByRole("alert")).toHaveTextContent("Користувача з таким e-mail не знайдено.");
  });
});
