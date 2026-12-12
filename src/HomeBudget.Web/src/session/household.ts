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

const byName = (a: Category, b: Category) => a.name.localeCompare(b.name, "uk");

/** Категорії, впорядковані деревом: за кожною батьківською йдуть її дочірні. */
export function sortAsTree(categories: Category[]): CategoryNode[] {
  const roots = categories.filter((c) => !c.parentId || !categories.some((p) => p.id === c.parentId)).toSorted(byName);
  return roots.flatMap((root) => {
    const children = categories.filter((c) => c.parentId === root.id).toSorted(byName);
    return [root, ...children].map((category, index): CategoryNode => ({ category, depth: index === 0 ? 0 : 1 }));
  });
}
