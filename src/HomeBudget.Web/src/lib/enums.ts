/** Narrows an arbitrary string (e.g. a `<select>` value) to a value of an `as const` enumeration object. */
export function isEnumValue<T extends string>(enumeration: Readonly<Record<string, T>>, value: string): value is T {
  return Object.values(enumeration).some((item) => item === value);
}
