import { useCallback, useSyncExternalStore } from "react";

/** «Як у системі» стежить за prefers-color-scheme; світла й темна перевизначають її. */
export type ThemeChoice = "system" | "light" | "dark";

export const themeLabels: Record<ThemeChoice, string> = { system: "Як у системі", light: "Світла", dark: "Темна" };
export const themeChoices: readonly ThemeChoice[] = ["system", "light", "dark"];

const storageKey = "homebudget:theme";
const listeners = new Set<() => void>();

function isThemeChoice(value: string | null): value is ThemeChoice {
  return themeChoices.some((choice) => choice === value);
}

export function readTheme(storage: Storage = localStorage): ThemeChoice {
  const stored = storage.getItem(storageKey);
  return isThemeChoice(stored) ? stored : "system";
}

/** Атрибут data-theme на <html> перемикає змінні CSS; без нього діє медіазапит prefers-color-scheme. */
export function applyTheme(choice: ThemeChoice, root: HTMLElement = document.documentElement): void {
  if (choice === "system") {
    delete root.dataset.theme;
  } else {
    root.dataset.theme = choice;
  }
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => void listeners.delete(listener);
}

export function useTheme(): [ThemeChoice, (choice: ThemeChoice) => void] {
  const theme = useSyncExternalStore(subscribe, () => readTheme());
  const setTheme = useCallback((choice: ThemeChoice) => {
    if (choice === "system") {
      localStorage.removeItem(storageKey);
    } else {
      localStorage.setItem(storageKey, choice);
    }
    applyTheme(choice);
    for (const listener of listeners) {
      listener();
    }
  }, []);
  return [theme, setTheme];
}
