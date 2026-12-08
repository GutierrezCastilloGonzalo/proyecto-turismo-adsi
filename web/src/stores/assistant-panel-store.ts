"use client";

import { create } from "zustand";

interface AssistantPanelState {
  isOpen: boolean;
  setOpen: (open: boolean) => void;
}

export const useAssistantPanelStore = create<AssistantPanelState>()((set) => ({
  isOpen: false,
  setOpen: (open: boolean) => set({ isOpen: open }),
}));
