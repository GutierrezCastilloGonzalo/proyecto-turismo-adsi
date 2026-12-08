import { useSyncExternalStore } from "react";

const emptySubscribe = () => () => undefined;

/**
 * `true` solo en el cliente tras hidratar.
 * Evita mismatches SSR y el lint de setState en effects.
 */
export function useHydrated() {
  return useSyncExternalStore(
    emptySubscribe,
    () => true,
    () => false,
  );
}
