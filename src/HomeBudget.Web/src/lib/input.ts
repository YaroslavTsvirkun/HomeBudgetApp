// Перетворення значень полів форм на значення для API.

/** Введене користувачем "1 250,5" → 1250.5. */
export function parseAmount(value: string): number {
  return Number(value.replace(/\s/g, "").replace(",", "."));
}

/** Код ISO 4217 у вигляді, якого очікує API: " uah" → "UAH". */
export function normalizeCurrency(value: string): string {
  return value.trim().toUpperCase();
}

/** Необов'язковий довільний текст: порожнє поле надсилається як null. */
export function optionalText(value: string): string | null {
  return value.trim() || null;
}
