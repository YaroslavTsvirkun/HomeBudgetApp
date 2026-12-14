import "@testing-library/jest-dom/vitest";
import { cleanup, configure } from "@testing-library/react";
import { afterAll, afterEach, beforeAll, beforeEach } from "vitest";
import { resetDb, server } from "./server";

// Сторінки з графіками jsdom малює повільно, а лінива сторінка ще й підвантажується: секунди за замовчуванням буває замало.
configure({ asyncUtilTimeout: 5000 });

// jsdom не реалізує модальний <dialog>: імітуємо лише відкриття й закриття, решту перевіряє браузер.
HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) {
  this.setAttribute("open", "");
};
HTMLDialogElement.prototype.close = function close(this: HTMLDialogElement) {
  this.removeAttribute("open");
};

// Запит, для якого немає обробника, — помилка тесту, а не тихий збій мережі.
beforeAll(() => server.listen({ onUnhandledFrame: "error" }));
beforeEach(() => resetDb());
afterEach(() => {
  cleanup();
  server.resetHandlers();
  localStorage.clear();
  sessionStorage.clear();
  delete document.documentElement.dataset.theme;
});
afterAll(() => server.close());
