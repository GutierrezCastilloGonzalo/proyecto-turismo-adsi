"use client";

import {
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";

import type { TabGroupRegistration } from "./tab-groups";
import type { TabsHelp } from "./types";

type Ctx = {
  groups: TabGroupRegistration[];
  register: (group: TabGroupRegistration) => () => void;
};

const HelpTabsContext = createContext<Ctx | null>(null);

/** Montado en el layout del dashboard: recoge las barras de la pantalla. */
export function HelpTabsProvider({ children }: { children: ReactNode }) {
  const [groups, setGroups] = useState<TabGroupRegistration[]>([]);

  // `register` debe ser estable: si cambiara con `groups`, cada barra se
  // volvería a registrar en bucle.
  const register = useCallback((group: TabGroupRegistration) => {
    setGroups((prev) => [...prev.filter((g) => g.id !== group.id), group]);
    return () => setGroups((prev) => prev.filter((g) => g.id !== group.id));
  }, []);

  const value = useMemo<Ctx>(() => ({ groups, register }), [groups, register]);

  return <HelpTabsContext value={value}>{children}</HelpTabsContext>;
}

export function useRegisteredTabGroups(): TabGroupRegistration[] {
  return useContext(HelpTabsContext)?.groups ?? [];
}

type UseHelpTabsInput<V extends string> = {
  id: string;
  title: string;
  level?: number;
  /** Pestañas visibles tal como las dibuja la barra. */
  tabs: readonly { value: V; label: string }[];
  active: V | (string & {});
  /** TypeScript exige ayuda para cada `value` de la barra. */
  help: TabsHelp<V>;
};

/**
 * Una barra de pestañas se anuncia a la guía flotante. Así la guía usa
 * los labels reales, respeta permisos y conoce la pestaña activa sin leer la URL.
 */
export function useHelpTabs<V extends string>({
  id,
  title,
  level = 0,
  tabs,
  active,
  help,
}: UseHelpTabsInput<V>) {
  const register = useContext(HelpTabsContext)?.register;
  const tabsKey = tabs.map((t) => `${t.value}:${t.label}`).join("|");

  useEffect(() => {
    if (!register) return;
    if (process.env.NODE_ENV !== "production") {
      const missing = tabs.filter((t) => !(t.value in help));
      if (missing.length > 0) {
        console.warn(
          `[help] La barra "${id}" no tiene ayuda para: ${missing.map((t) => t.value).join(", ")}`,
        );
      }
    }
    return register({ id, title, level, tabs, active, help });
  }, [register, id, title, level, tabsKey, active]);
}
