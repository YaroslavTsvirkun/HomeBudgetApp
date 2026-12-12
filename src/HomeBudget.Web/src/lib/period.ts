// Календарні функції для дат ISO ("yyyy-MM-dd") у місцевому часі, як DateOnly на сервері.

export interface Period {
  from: string;
  to: string;
}

const pad = (value: number) => String(value).padStart(2, "0");

export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function today(): string {
  return toIsoDate(new Date());
}

/** "2026-12" із заданої дати ISO. */
export function monthOf(isoDate: string): string {
  return isoDate.slice(0, 7);
}

export function monthPeriod(month: string): Period {
  const [year = 0, number = 1] = month.split("-").map(Number);
  const last = new Date(year, number, 0).getDate();
  return { from: `${month}-01`, to: `${month}-${pad(last)}` };
}

export function addMonths(month: string, delta: number): string {
  const [year = 0, number = 1] = month.split("-").map(Number);
  const date = new Date(year, number - 1 + delta, 1);
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}`;
}

export const presetKeys = ["thisMonth", "lastMonth", "last3Months", "thisYear"] as const;
export type PresetKey = (typeof presetKeys)[number];

export const presetLabels: Record<PresetKey, string> = {
  thisMonth: "Цей місяць",
  lastMonth: "Минулий місяць",
  last3Months: "Останні 3 місяці",
  thisYear: "Цей рік",
};

/** Пресет, обраний під час відкриття сторінки з фільтром періоду. */
export const defaultPreset: PresetKey = "thisMonth";

export function isPresetKey(value: string): value is PresetKey {
  return presetKeys.some((key) => key === value);
}

/**
 * Вибір у фільтрі періоду: назва пресету або власний діапазон. Пресет зберігається назвою, а не датами,
 * тож «Минулий місяць» і через місяць означає минулий місяць.
 */
export type PeriodChoice = PresetKey | Period;

export function resolvePeriod(choice: PeriodChoice, now: string = today()): Period {
  return typeof choice === "string" ? presetPeriod(choice, now) : choice;
}

export function presetPeriod(key: PresetKey, now: string = today()): Period {
  const month = monthOf(now);
  switch (key) {
    case "thisMonth":
      return monthPeriod(month);
    case "lastMonth":
      return monthPeriod(addMonths(month, -1));
    case "last3Months":
      return { from: monthPeriod(addMonths(month, -2)).from, to: monthPeriod(month).to };
    case "thisYear":
      return { from: `${now.slice(0, 4)}-01-01`, to: `${now.slice(0, 4)}-12-31` };
  }
}
