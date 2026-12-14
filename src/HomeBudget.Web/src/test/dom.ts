/** Найближчий предок за селектором; тест падає з зрозумілим повідомленням, якщо розмітка інша. */
export function closest(element: HTMLElement, selector: string): HTMLElement {
  const found = element.closest<HTMLElement>(selector);
  if (!found) {
    throw new Error(`No ancestor matches "${selector}".`);
  }
  return found;
}
