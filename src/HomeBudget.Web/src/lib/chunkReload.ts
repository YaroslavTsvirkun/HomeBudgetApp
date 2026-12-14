// Збій завантаження фрагмента лінивої сторінки після нового розгортання: старих файлів на сервері вже немає,
// а вкладка ще посилається на них. Одне перезавантаження підтягує нову версію; повторне в межах хвилини означає,
// що проблема не у версії, і тоді показуємо помилку замість нескінченного циклу перезавантажень.

const storageKey = "homebudget:chunk-reload";
const loopWindowMs = 60_000;

const chunkMessages = [
  "Failed to fetch dynamically imported module", // Chromium
  "error loading dynamically imported module", // Firefox
  "Importing a module script failed", // Safari
  "Unable to preload CSS", // Vite
];

export function isChunkLoadError(error: unknown): boolean {
  if (!(error instanceof Error)) {
    return false;
  }
  return error.name === "ChunkLoadError" || chunkMessages.some((text) => error.message.includes(text));
}

/**
 * Перезавантажує сторінку, якщо цього ще не робили щойно. Повертає true, якщо перезавантаження почалося.
 * Мітка в sessionStorage живе лише в цій вкладці й переживає перезавантаження.
 */
export function reloadOnce(reload: () => void, storage: Storage = sessionStorage, now: number = Date.now()): boolean {
  const previous = Number(storage.getItem(storageKey) ?? 0);
  if (now - previous < loopWindowMs) {
    return false;
  }
  storage.setItem(storageKey, String(now));
  reload();
  return true;
}

export function reloadPage(): void {
  window.location.reload();
}
