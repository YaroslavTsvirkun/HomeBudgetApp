import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { isChunkLoadError } from "../lib/chunkReload";
import { renderApp } from "../test/render";
import { household } from "../test/server";
import { ErrorBoundary } from "./ErrorBoundary";

// Сторінка звітів падає під час рендеру — так, як упала б через непередбачені дані.
vi.mock("../pages/ReportsPage", () => ({
  ReportsPage: () => {
    throw new Error("Cannot read properties of undefined (reading 'map')");
  },
}));

const chunkError = new TypeError("Failed to fetch dynamically imported module: https://example.test/assets/BudgetsPage-1a2b3c.js");

function Broken({ error }: { error: Error }): never {
  throw error;
}

describe("ErrorBoundary", () => {
  beforeEach(() => {
    // React і межа помилок пишуть перехоплену помилку в консоль; у тестах це очікуваний шум.
    vi.spyOn(console, "error").mockImplementation(() => undefined);
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("keeps the navigation when a page fails to render and recovers on the next section", async () => {
    const { user } = renderApp(`/h/${household.id}/reports`);

    expect(await screen.findByRole("heading", { name: "Сторінку не вдалося показати" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Оновити сторінку" })).toBeInTheDocument();

    await user.click(screen.getByRole("link", { name: /Транзакції/ }));

    expect(await screen.findByRole("heading", { name: "Транзакції", level: 1 })).toBeInTheDocument();
    expect(screen.queryByText("Сторінку не вдалося показати")).not.toBeInTheDocument();
  });

  it("reloads once when a lazy page chunk is gone after a deployment", () => {
    const reload = vi.fn<() => void>();

    render(<ErrorBoundary reload={reload}><Broken error={chunkError} /></ErrorBoundary>);

    expect(reload).toHaveBeenCalledOnce();
    expect(screen.getByText("Завантажуємо нову версію застосунку…")).toBeInTheDocument();
  });

  it("does not reload in a loop when the chunk still fails right after the reload", async () => {
    const reload = vi.fn<() => void>();
    render(<ErrorBoundary reload={reload}><Broken error={chunkError} /></ErrorBoundary>);
    reload.mockClear();

    // Сторінка після перезавантаження: та сама вкладка, той самий sessionStorage, фрагмент знову недоступний.
    render(<ErrorBoundary reload={reload}><Broken error={chunkError} /></ErrorBoundary>);

    expect(reload).not.toHaveBeenCalled();
    expect(screen.getByRole("heading", { name: "Не вдалося завантажити сторінку" })).toBeInTheDocument();
    await userEvent.setup().click(screen.getByRole("button", { name: "Оновити сторінку" }));
    expect(reload).toHaveBeenCalledOnce();
  });

  it("recognises chunk errors of different browsers and nothing else", () => {
    expect(isChunkLoadError(chunkError)).toBe(true);
    expect(isChunkLoadError(new TypeError("error loading dynamically imported module: /assets/x.js"))).toBe(true);
    expect(isChunkLoadError(new TypeError("Importing a module script failed."))).toBe(true);
    expect(isChunkLoadError(new Error("Network request failed"))).toBe(false);
    expect(isChunkLoadError("Failed to fetch dynamically imported module")).toBe(false);
  });
});
