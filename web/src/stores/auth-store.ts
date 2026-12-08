import { create } from "zustand";

/**
 * Estado local de UI relacionado con auth.
 * Para estado de servidor, usar useSession() de React Query.
 */
interface AuthState {
  isLoggingOut: boolean;
  setIsLoggingOut: (value: boolean) => void;
}

export const useAuthStore = create<AuthState>()((set) => ({
  isLoggingOut: false,
  setIsLoggingOut: (value) => set({ isLoggingOut: value }),
}));
