import { useParams } from "react-router";
import { useHouseholds } from "../api/queries";
import { HouseholdRole, type Category, type Household } from "../api/types";

const rank: Record<HouseholdRole, number> = { [HouseholdRole.Viewer]: 0, [HouseholdRole.Member]: 1, [HouseholdRole.Owner]: 2 };

/** Відповідає HouseholdAccessLevel на сервері: Read = Viewer, Write = Member, Manage = Owner. */
export function hasRole(role: HouseholdRole, required: HouseholdRole): boolean {
  return rank[role] >= rank[required];
}

export interface HouseholdContext {
  household: Household;
  canWrite: boolean;
  canManage: boolean;
}

/** Домогосподарство з маршруту; сторінки під /h/:householdId рендеряться лише після його завантаження. */
export function useHousehold(): HouseholdContext {
  const { householdId } = useParams();
  const { data } = useHouseholds();
  const household = data?.find((x) => x.id === householdId);
  if (!household) {
    throw new Error("Household is not loaded.");
  }
  return {
    household,
    canWrite: hasRole(household.myRole, HouseholdRole.Member),
    canManage: hasRole(household.myRole, HouseholdRole.Owner),
  };
}

export interface CategoryNode {
  category: Category;
  depth: number;
}

/** Категорії, впорядковані деревом: за кожною батьківською йдуть її дочірні. */
export function sortAsTree(categories: Category[]): CategoryNode[] {
  const byName = (a: Category, b: Category) => a.name.localeCompare(b.name, "uk");
  const roots = categories.filter((c) => !c.parentId || !categories.some((p) => p.id === c.parentId)).sort(byName);
  return roots.flatMap((root) => [
    { category: root, depth: 0 },
    ...categories.filter((c) => c.parentId === root.id).sort(byName).map((child) => ({ category: child, depth: 1 })),
  ]);
}
