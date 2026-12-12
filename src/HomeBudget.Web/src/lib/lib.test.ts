import { describe, expect, it } from "vitest";
import { formatDate, formatMonth, formatPercent, formatSchedule, plural } from "./format";
import { addMonths, monthPeriod, presetPeriod } from "./period";
import { messageFor } from "./errors";
import { normalizeCurrency, optionalText, parseAmount } from "./input";
import { totalsByCurrency } from "./totals";
import { RecurrenceFrequency } from "../api/types";

describe("format", () => {
  it("formats ISO dates without time-zone shifts", () => {
    expect(formatDate("2026-01-05")).toBe("05.01.2026");
    expect(formatDate(null)).toBe("—");
  });

  it("formats months in Ukrainian", () => {
    expect(formatMonth("2026-12")).toBe("гру 2026");
    expect(formatMonth("2026-03", true)).toBe("Березень 2026");
  });

  it("shows a dash for undefined percentages", () => {
    expect(formatPercent(null)).toBe("—");
    expect(formatPercent(12.345)).toMatch(/^12,3\s%$/);
  });

  it.each([
    [1, "місяць"], [2, "місяці"], [4, "місяці"], [5, "місяців"],
    [11, "місяців"], [12, "місяців"], [21, "місяць"], [22, "місяці"],
  ])("uses the Ukrainian plural form for %i", (count, expected) => {
    expect(plural(count, ["місяць", "місяці", "місяців"])).toBe(expected);
  });

  it("describes schedules", () => {
    expect(formatSchedule(RecurrenceFrequency.Monthly, 1)).toBe("Щомісяця");
    expect(formatSchedule(RecurrenceFrequency.Weekly, 2)).toBe("Кожні 2 тижні");
    expect(formatSchedule(RecurrenceFrequency.Monthly, 3)).toBe("Кожні 3 місяці");
  });
});

describe("period", () => {
  it("knows month boundaries including leap years", () => {
    expect(monthPeriod("2028-02")).toEqual({ from: "2028-02-01", to: "2028-02-29" });
    expect(monthPeriod("2026-12")).toEqual({ from: "2026-12-01", to: "2026-12-31" });
  });

  it("moves across year boundaries", () => {
    expect(addMonths("2026-01", -1)).toBe("2025-12");
    expect(addMonths("2026-11", 3)).toBe("2027-02");
  });

  it("builds preset periods relative to a date", () => {
    expect(presetPeriod("lastMonth", "2026-03-15")).toEqual({ from: "2026-02-01", to: "2026-02-28" });
    expect(presetPeriod("last3Months", "2026-01-10")).toEqual({ from: "2025-11-01", to: "2026-01-31" });
    expect(presetPeriod("thisYear", "2026-07-01")).toEqual({ from: "2026-01-01", to: "2026-12-31" });
  });
});

describe("errors", () => {
  it("translates known failure codes", () => {
    expect(messageFor("budget.duplicate", "server text")).toContain("ліміт");
  });

  it("falls back to the server message for unknown codes", () => {
    expect(messageFor("something.new", "Server says no")).toBe("Server says no");
  });

  it("uses HTTP status texts when there is no problem body", () => {
    expect(messageFor("http.403")).toBe("Недостатньо прав для цієї дії.");
  });
});

describe("input", () => {
  it("parses amounts typed with a comma or spaces", () => {
    expect(parseAmount("1 250,5")).toBe(1250.5);
    expect(parseAmount("12.30")).toBe(12.3);
  });

  it("normalizes currency codes and blank text", () => {
    expect(normalizeCurrency(" uah ")).toBe("UAH");
    expect(optionalText("   ")).toBeNull();
    expect(optionalText(" кава ")).toBe("кава");
  });
});

describe("totals", () => {
  it("adds up amounts per currency in the order currencies appear", () => {
    const items = [
      { currency: "UAH", amount: 100 },
      { currency: "EUR", amount: 5 },
      { currency: "UAH", amount: 50 },
    ];
    const totals = totalsByCurrency(items, () => ({ sum: 0 }), (t, item) => {
      t.sum += item.amount;
    });
    expect(totals).toEqual([{ currency: "UAH", totals: { sum: 150 } }, { currency: "EUR", totals: { sum: 5 } }]);
  });
});
