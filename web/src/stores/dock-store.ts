"use client";

import { create } from "zustand";
import { persist } from "zustand/middleware";

import { DEFAULT_DOCK_TRANSPARENCY } from "@/lib/dock-glass";

interface DockState {
  isVisible: boolean;
  transparency: number;
  toggleVisibility: () => void;
  setVisibility: (visible: boolean) => void;
  setTransparency: (value: number) => void;
}

export const useDockStore = create<DockState>()(
  persist(
    (set) => ({
      isVisible: false,
      transparency: DEFAULT_DOCK_TRANSPARENCY,
      toggleVisibility: () => set((state) => ({ isVisible: !state.isVisible })),
      setVisibility: (visible: boolean) => set({ isVisible: visible }),
      setTransparency: (value: number) =>
        set({
          transparency: Math.min(100, Math.max(0, Math.round(value))),
        }),
    }),
    {
      name: "tourism-hub-dock-visibility",
      merge: (persisted, current) => {
        const saved = persisted as Partial<DockState> | undefined;
        return {
          ...current,
          ...saved,
          transparency:
            typeof saved?.transparency === "number"
              ? saved.transparency
              : DEFAULT_DOCK_TRANSPARENCY,
        };
      },
    },
  ),
);
