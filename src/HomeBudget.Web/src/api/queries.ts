import { useMemo } from "react";
import { useInfiniteQuery, useQuery, useQueryClient } from "@tanstack/react-query";
import { budgetsApi, categoriesApi, householdsApi, recurringApi, reportsApi, transactionsApi, type TransactionFilter } from "./endpoints";
import type { CategoryKind } from "./types";
import type { Period } from "../lib/period";

// Усі закешовані відповіді домогосподарства лежать під ключем ["household", id], тож одна інвалідація оновлює їх усі.
export const queryKeys = {
  households: ["households"] as const,
  household: (householdId: string) => ["household", householdId] as const,
  categories: (householdId: string, includeArchived: boolean) => ["household", householdId, "categories", includeArchived] as const,
  members: (householdId: string) => ["household", householdId, "members"] as const,
  transactions: (householdId: string, filter: TransactionFilter) => ["household", householdId, "transactions", filter] as const,
  transactionPages: (householdId: string, filter: TransactionFilter) => ["household", householdId, "transactions", "pages", filter] as const,
  budgets: (householdId: string, month: string) => ["household", householdId, "budgets", month] as const,
  recurring: (householdId: string) => ["household", householdId, "recurring"] as const,
  summary: (householdId: string, period: Period) => ["household", householdId, "summary", period.from, period.to] as const,
  trend: (householdId: string, period: Period | undefined) => ["household", householdId, "trend", period?.from ?? null, period?.to ?? null] as const,
  categoryReport: (householdId: string, period: Period, kind: CategoryKind) =>
    ["household", householdId, "categories-report", period.from, period.to, kind] as const,
  audit: (householdId: string, take: number) => ["household", householdId, "audit", take] as const,
};

export function useHouseholds() {
  return useQuery({ queryKey: queryKeys.households, queryFn: householdsApi.list });
}

export function useCategories(householdId: string, includeArchived = false) {
  return useQuery({
    queryKey: queryKeys.categories(householdId, includeArchived),
    queryFn: () => categoriesApi.list(householdId, includeArchived),
  });
}

export function useMembers(householdId: string) {
  return useQuery({ queryKey: queryKeys.members(householdId), queryFn: () => householdsApi.members(householdId) });
}

/** Одна сторінка: для коротких списків на зразок «Останні операції». */
export function useTransactions(householdId: string, filter: TransactionFilter) {
  return useQuery({
    queryKey: queryKeys.transactions(householdId, filter),
    queryFn: () => transactionsApi.list(householdId, filter),
    select: (page) => page.items,
  });
}

/**
 * Сторінки транзакцій за курсором: наступна підвантажується через fetchNextPage («Показати ще»).
 * Після інвалідації TanStack Query перезавантажує всі вже відкриті сторінки по черзі, тож список не скидається.
 */
export function useTransactionPages(householdId: string, filter: TransactionFilter) {
  return useInfiniteQuery({
    queryKey: queryKeys.transactionPages(householdId, filter),
    queryFn: ({ pageParam }) => transactionsApi.list(householdId, { ...filter, cursor: pageParam }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (last) => last.nextCursor ?? undefined,
  });
}

export function useBudgetStatus(householdId: string, month: string) {
  return useQuery({ queryKey: queryKeys.budgets(householdId, month), queryFn: () => budgetsApi.status(householdId, month) });
}

export function useRecurring(householdId: string) {
  return useQuery({ queryKey: queryKeys.recurring(householdId), queryFn: () => recurringApi.list(householdId) });
}

export function useSummary(householdId: string, period: Period) {
  return useQuery({ queryKey: queryKeys.summary(householdId, period), queryFn: () => reportsApi.summary(householdId, period.from, period.to) });
}

/** Помісячна динаміка за період, а без нього — за типовий діапазон сервера (останні 12 місяців). */
export function useTrend(householdId: string, period?: Period) {
  return useQuery({ queryKey: queryKeys.trend(householdId, period), queryFn: () => reportsApi.trend(householdId, period?.from, period?.to) });
}

export function useCategoryReport(householdId: string, period: Period, kind: CategoryKind) {
  return useQuery({
    queryKey: queryKeys.categoryReport(householdId, period, kind),
    queryFn: () => reportsApi.categories(householdId, period.from, period.to, kind),
  });
}

export function useAudit(householdId: string, take: number) {
  return useQuery({ queryKey: queryKeys.audit(householdId, take), queryFn: () => reportsApi.audit(householdId, take) });
}

/** Оновлює кешовані дані після зміни: усе, що стосується одного домогосподарства, або список домогосподарств. */
export function useInvalidate() {
  const queryClient = useQueryClient();
  return useMemo(
    () => ({
      household: (householdId: string) => queryClient.invalidateQueries({ queryKey: queryKeys.household(householdId) }),
      households: () => queryClient.invalidateQueries({ queryKey: queryKeys.households }),
    }),
    [queryClient],
  );
}
