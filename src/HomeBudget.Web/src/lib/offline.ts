import { useSyncExternalStore } from "react";

/** Кеш відповідей API у service worker (public/sw.js): містить фінансові дані поточного користувача. */
const apiCacheName = "homebudget-api-v1";
const ownerKey = "homebudget:offline-owner";

/** Реєструє service worker лише у збірці для розгортання: у режимі розробки кеш заважав би бачити зміни. */
export function registerServiceWorker(): void {
  if (!import.meta.env.PROD || !("serviceWorker" in navigator)) {
    return;
  }
  window.addEventListener("load", () => {
    navigator.serviceWorker.register("/sw.js").catch((error: unknown) => console.error("Service worker не зареєстровано", error));
  });
}

/** Видаляє збережені відповіді API, щоб після виходу дані не лишилися доступними в браузері. */
export async function clearOfflineData(): Promise<void> {
  localStorage.removeItem(ownerKey);
  if ("caches" in window) {
    await caches.delete(apiCacheName);
  }
}

/** Якщо в цьому браузері раніше працював інший користувач, його збережені дані видаляються. */
export async function claimOfflineData(userId: string): Promise<void> {
  const previous = localStorage.getItem(ownerKey);
  if (previous !== null && previous !== userId && "caches" in window) {
    await caches.delete(apiCacheName);
  }
  localStorage.setItem(ownerKey, userId);
}

function subscribe(listener: () => void): () => void {
  window.addEventListener("online", listener);
  window.addEventListener("offline", listener);
  return () => {
    window.removeEventListener("online", listener);
    window.removeEventListener("offline", listener);
  };
}

export function useOnline(): boolean {
  return useSyncExternalStore(subscribe, () => navigator.onLine);
}
