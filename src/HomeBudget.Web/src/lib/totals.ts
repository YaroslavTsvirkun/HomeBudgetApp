export interface CurrencyTotals<S> {
  currency: string;
  totals: S;
}

/**
 * Підсумовує суми окремо за валютами в порядку їхньої першої появи: суми в різних валютах ніколи не додаються.
 * zero створює порожні підсумки валюти, add додає до них один елемент.
 */
export function totalsByCurrency<T extends { currency: string }, S>(items: readonly T[], zero: () => S, add: (totals: S, item: T) => void): CurrencyTotals<S>[] {
  const byCurrency = new Map<string, S>();
  for (const item of items) {
    const totals = byCurrency.get(item.currency) ?? zero();
    add(totals, item);
    byCurrency.set(item.currency, totals);
  }
  return [...byCurrency].map(([currency, totals]) => ({ currency, totals }));
}
