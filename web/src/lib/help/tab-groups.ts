import type { HelpTabContent, TabsHelp } from "./types";

/** Lo que una barra de pestañas declara al montarse. */
export type TabGroupRegistration = {
  id: string;
  title: string;
  /** 0 = barra principal, 1 = sub-pestañas, etc. */
  level: number;
  /** Pestañas que la barra dibuja (ya filtradas por permisos). */
  tabs: readonly { value: string; label: string }[];
  active: string;
  help: TabsHelp;
};

export type TabGroup = {
  id: string;
  title: string;
  active: string;
  tabs: { value: string; label: string; content?: HelpTabContent }[];
};

export function buildTabGroups(
  registrations: readonly TabGroupRegistration[],
): TabGroup[] {
  return [...registrations]
    .sort((a, b) => a.level - b.level)
    .filter((r) => r.tabs.length > 0)
    .map((r) => ({
      id: r.id,
      title: r.title,
      active: r.tabs.some((t) => t.value === r.active)
        ? r.active
        : r.tabs[0].value,
      tabs: r.tabs.map((t) => ({ ...t, content: r.help[t.value] })),
    }));
}
