export interface CurrencyTotals<S> {
  currency: string;
  totals: S;
}

/**
 * Aggregates amounts per currency in the order currencies first appear: amounts in different currencies are never added up.
 * zero creates the empty totals of a currency, add folds one item into them.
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
