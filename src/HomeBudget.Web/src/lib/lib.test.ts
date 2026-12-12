import { describe, expect, it } from "vitest";
import { formatDate, formatMonth, formatPercent, formatSchedule, plural } from "./format";
import { addMonths, defaultPreset, monthPeriod, presetPeriod, resolvePeriod } from "./period";
import { flagParam, mergeParams, periodChoiceParams, readEnum, readFlag, readId, readMonth, readPeriodChoice } from "./searchParams";
import { messageFor } from "./errors";
import { normalizeCurrency, optionalText, parseAmount } from "./input";
import { totalsByCurrency } from "./totals";
import { CategoryKind, RecurrenceFrequency } from "../api/types";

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

describe("search params", () => {
  const read = (query: string) => readPeriodChoice(new URLSearchParams(query));

  it("reads a preset or a custom range of the period filter", () => {
    expect(read("")).toBe(defaultPreset);
    expect(read("period=lastMonth")).toBe("lastMonth");
    expect(read("from=2026-01-05&to=2026-02-10&period=lastMonth")).toEqual({ from: "2026-01-05", to: "2026-02-10" });
  });

  it("falls back to the default preset for broken values", () => {
    expect(read("period=nextCentury")).toBe(defaultPreset);
    expect(read("from=2026-02-30&to=2026-03-01")).toBe(defaultPreset);
    expect(read("from=2026-03-10&to=2026-03-01")).toBe(defaultPreset);
    expect(read("from=2026-03-10")).toBe(defaultPreset);
  });

  it("writes the period choice back and keeps the default preset out of the URL", () => {
    const params = new URLSearchParams("kind=Income&from=2026-01-01&to=2026-01-31");
    expect(mergeParams(params, periodChoiceParams("thisYear")).toString()).toBe("kind=Income&period=thisYear");
    expect(mergeParams(params, periodChoiceParams(defaultPreset)).toString()).toBe("kind=Income");
    expect(read(mergeParams(params, periodChoiceParams({ from: "2026-05-01", to: "2026-05-15" })).toString()))
      .toEqual({ from: "2026-05-01", to: "2026-05-15" });
  });

  it("reads months, enumerations, identifiers and flags", () => {
    const params = new URLSearchParams("month=2026-13&kind=Expense&mode=Other&category=0198a6b1-2c3d-7e4f-8a9b-0c1d2e3f4a5b&bad=x&deleted=1");
    expect(readMonth(params, "2026-12")).toBe("2026-12");
    expect(readMonth(new URLSearchParams("month=2025-07"), "2026-12")).toBe("2025-07");
    expect(readEnum(params, "kind", CategoryKind)).toBe(CategoryKind.Expense);
    expect(readEnum(params, "mode", CategoryKind)).toBeUndefined();
    expect(readId(params, "category")).toBe("0198a6b1-2c3d-7e4f-8a9b-0c1d2e3f4a5b");
    expect(readId(params, "bad")).toBe("");
    expect(readFlag(params, "deleted")).toBe(true);
    expect(mergeParams(params, { deleted: flagParam(false), bad: undefined, month: "" }).has("deleted")).toBe(false);
  });

  it("resolves presets relative to today and keeps custom ranges", () => {
    expect(resolvePeriod("lastMonth", "2026-03-15")).toEqual({ from: "2026-02-01", to: "2026-02-28" });
    expect(resolvePeriod({ from: "2026-01-01", to: "2026-01-02" })).toEqual({ from: "2026-01-01", to: "2026-01-02" });
  });
});
