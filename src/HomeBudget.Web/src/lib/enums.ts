/** Звужує довільний рядок (наприклад, значення `<select>`) до значення переліку, оголошеного через `as const`. */
export function isEnumValue<T extends string>(enumeration: Readonly<Record<string, T>>, value: string): value is T {
  return Object.values(enumeration).some((item) => item === value);
}
