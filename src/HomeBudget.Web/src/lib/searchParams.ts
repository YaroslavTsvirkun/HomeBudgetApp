// Фільтри сторінок зберігаються в рядку запиту URL, тож переживають оновлення сторінки, повернення
// з іншої сторінки й можуть бути збережені в закладках. Значення з URL перевіряються: некоректні замінюються типовими.

import { useCallback } from "react";
import { useSearchParams } from "react-router";
import { z } from "zod";
import { isEnumValue } from "./enums";
import { defaultPreset, isPresetKey, monthOf, today, type PeriodChoice } from "./period";

/** Нові значення параметрів; порожній рядок чи undefined прибирає параметр з URL. */
export type ParamValues = Record<string, string | undefined>;

const isoDate = z.iso.date();
const isoMonth = z.string().regex(/^\d{4}-(0[1-9]|1[0-2])$/);
const identifier = z.guid();

/** Власний діапазон (from, to) має перевагу над пресетом (period); без жодного з них — типовий пресет. */
export function readPeriodChoice(params: URLSearchParams): PeriodChoice {
  const from = isoDate.safeParse(params.get("from"));
  const to = isoDate.safeParse(params.get("to"));
  if (from.success && to.success && from.data <= to.data) {
    return { from: from.data, to: to.data };
  }
  const preset = params.get("period");
  return preset !== null && isPresetKey(preset) ? preset : defaultPreset;
}

/** Параметри URL для вибору періоду; типовий пресет не записується, щоб адреса лишалася короткою. */
export function periodChoiceParams(choice: PeriodChoice): ParamValues {
  return typeof choice === "string"
    ? { period: choice === defaultPreset ? undefined : choice, from: undefined, to: undefined }
    : { period: undefined, from: choice.from, to: choice.to };
}

/** Місяць "yyyy-MM" з параметра month, інакше поточний. */
export function readMonth(params: URLSearchParams, fallback: string = monthOf(today())): string {
  const month = isoMonth.safeParse(params.get("month"));
  return month.success ? month.data : fallback;
}

/** Значення переліку з параметра або undefined, якщо параметра немає чи значення невідоме. */
export function readEnum<T extends string>(params: URLSearchParams, key: string, enumeration: Readonly<Record<string, T>>): T | undefined {
  const value = params.get(key);
  return value !== null && isEnumValue(enumeration, value) ? value : undefined;
}

/** Ідентифікатор сутності з параметра або порожній рядок. */
export function readId(params: URLSearchParams, key: string): string {
  const id = identifier.safeParse(params.get(key));
  return id.success ? id.data : "";
}

/** Прапорець: увімкнений, коли параметр дорівнює "1". */
export function readFlag(params: URLSearchParams, key: string): boolean {
  return params.get(key) === "1";
}

export function flagParam(value: boolean): string | undefined {
  return value ? "1" : undefined;
}

/** Копія параметрів зі зміненими значеннями; решта параметрів лишається як була. */
export function mergeParams(params: URLSearchParams, values: ParamValues): URLSearchParams {
  const next = new URLSearchParams(params);
  for (const key of Object.keys(values)) {
    const value = values[key];
    if (value) {
      next.set(key, value);
    } else {
      next.delete(key);
    }
  }
  return next;
}

export interface FilterParams {
  params: URLSearchParams;
  /** Змінює фільтри, не додаючи нового запису в історію браузера на кожну зміну. */
  update: (values: ParamValues) => void;
}

export function useFilterParams(): FilterParams {
  const [params, setParams] = useSearchParams();
  const update = useCallback((values: ParamValues) => setParams((current) => mergeParams(current, values), { replace: true }), [setParams]);
  return { params, update };
}
