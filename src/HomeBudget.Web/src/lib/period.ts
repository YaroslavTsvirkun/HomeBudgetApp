// Calendar helpers working on ISO dates ("yyyy-MM-dd") in local time, matching DateOnly on the server.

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

/** "2026-12" of the given ISO date. */
export function monthOf(isoDate: string): string {
  return isoDate.slice(0, 7);
}

export function monthPeriod(month: string): Period {
  const [year, number] = month.split("-").map(Number) as [number, number];
  const last = new Date(year, number, 0).getDate();
  return { from: `${month}-01`, to: `${month}-${pad(last)}` };
}

export function addMonths(month: string, delta: number): string {
  const [year, number] = month.split("-").map(Number) as [number, number];
  const date = new Date(year, number - 1 + delta, 1);
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}`;
}

export type PresetKey = "thisMonth" | "lastMonth" | "last3Months" | "thisYear";

export const presetLabels: Record<PresetKey, string> = {
  thisMonth: "Цей місяць",
  lastMonth: "Минулий місяць",
  last3Months: "Останні 3 місяці",
  thisYear: "Цей рік",
};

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
