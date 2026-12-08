import type { HelpGuide, TabsHelp } from "./types";

/** Conserva las claves literales para que `HelpKey` sea una unión exacta. */
export function defineGuides<const T extends Record<string, HelpGuide>>(
  guides: T,
): T {
  return guides;
}

/** Conserva los `value` literales para que la barra exija ayuda de cada pestaña. */
export function defineTabsHelp<const T extends TabsHelp>(tabs: T): T {
  return tabs;
}
