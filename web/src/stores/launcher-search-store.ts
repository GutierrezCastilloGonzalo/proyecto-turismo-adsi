"use client";

import { create } from "zustand";

interface LauncherSearchState {
  query: string;
  setQuery: (query: string) => void;
  clearQuery: () => void;
}

export const useLauncherSearchStore = create<LauncherSearchState>((set) => ({
  query: "",
  setQuery: (query: string) => set({ query }),
  clearQuery: () => set({ query: "" }),
}));
