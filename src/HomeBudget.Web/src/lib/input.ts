// Conversions from form inputs to API values.

/** "1 250,5" typed by the user → 1250.5. */
export function parseAmount(value: string): number {
  return Number(value.replace(/\s/g, "").replace(",", "."));
}

/** ISO 4217 code as the API expects it: " uah" → "UAH". */
export function normalizeCurrency(value: string): string {
  return value.trim().toUpperCase();
}

/** Optional free text: blank input is sent as null. */
export function optionalText(value: string): string | null {
  return value.trim() || null;
}
