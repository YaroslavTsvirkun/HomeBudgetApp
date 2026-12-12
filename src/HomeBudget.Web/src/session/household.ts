import { useQuery } from "@tanstack/react-query";
import { useParams } from "react-router";
import { categoriesApi, householdsApi } from "../api/endpoints";
import type { Category, Household, HouseholdRole } from "../api/types";

const rank: Record<HouseholdRole, number> = { Viewer: 0, Member: 1, Owner: 2 };

/** Mirrors HouseholdAccessLevel on the server: Read = Viewer, Write = Member, Manage = Owner. */
export function hasRole(role: HouseholdRole, required: HouseholdRole): boolean {
  return rank[role] >= rank[required];
}

export const queryKeys = {
  households: ["households"] as const,
  household: (id: string) => ["household", id] as const,
  categories: (id: string, archived: boolean) => ["household", id, "categories", archived] as const,
};

export function useHouseholds() {
  return useQuery({ queryKey: queryKeys.households, queryFn: householdsApi.list });
}

export interface HouseholdContext {
  household: Household;
  canWrite: boolean;
  canManage: boolean;
}

/** The household from the route; pages under /h/:householdId render only after it is loaded. */
export function useHousehold(): HouseholdContext {
  const { householdId } = useParams();
  const { data } = useHouseholds();
  const household = data?.find((x) => x.id === householdId);
  if (!household) {
    throw new Error("Household is not loaded.");
  }
  return {
    household,
    canWrite: hasRole(household.myRole, "Member"),
    canManage: hasRole(household.myRole, "Owner"),
  };
}

export function useCategories(householdId: string, includeArchived = false) {
  return useQuery({
    queryKey: queryKeys.categories(householdId, includeArchived),
    queryFn: () => categoriesApi.list(householdId, includeArchived),
  });
}

/** Categories ordered as a tree: every parent followed by its children. */
export function sortAsTree(categories: Category[]): { category: Category; depth: number }[] {
  const byName = (a: Category, b: Category) => a.name.localeCompare(b.name, "uk");
  const roots = categories.filter((c) => !c.parentId || !categories.some((p) => p.id === c.parentId)).sort(byName);
  return roots.flatMap((root) => [
    { category: root, depth: 0 },
    ...categories.filter((c) => c.parentId === root.id).sort(byName).map((child) => ({ category: child, depth: 1 })),
  ]);
}
