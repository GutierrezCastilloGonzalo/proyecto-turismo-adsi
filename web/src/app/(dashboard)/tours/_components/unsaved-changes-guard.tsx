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

type UnsavedChangesContextValue = {
  /** Marca o desmarca una sección como sucia. La clave identifica la pestaña. */
  setDirty: (key: string, dirty: boolean) => void;
  /** Hay al menos una sección con cambios sin guardar. */
  hasUnsavedChanges: boolean;
  /** Olvida todo lo sucio. Se llama al descartar, nunca al guardar. */
  clearAll: () => void;
};

const UnsavedChangesContext = createContext<UnsavedChangesContextValue | null>(
  null,
);

export function UnsavedChangesProvider({ children }: { children: ReactNode }) {
  const [dirtyKeys, setDirtyKeys] = useState<string[]>([]);

  const setDirty = useCallback((key: string, dirty: boolean) => {
    setDirtyKeys((current) => {
      const alreadyDirty = current.includes(key);
      if (dirty === alreadyDirty) return current;
      return dirty ? [...current, key] : current.filter((k) => k !== key);
    });
  }, []);

  const clearAll = useCallback(() => setDirtyKeys([]), []);

  const hasUnsavedChanges = dirtyKeys.length > 0;

  /**
   * Cerrar la pestaña del navegador o recargar no pasa por el router de Next,
   * así que el guard de las pestañas no lo ve. Este listener es el único aviso
   * posible en ese caso.
   */
  useEffect(() => {
    if (!hasUnsavedChanges) return;
    function handleBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault();
    }
    window.addEventListener("beforeunload", handleBeforeUnload);
    return () => window.removeEventListener("beforeunload", handleBeforeUnload);
  }, [hasUnsavedChanges]);

  const value = useMemo(
    () => ({ setDirty, hasUnsavedChanges, clearAll }),
    [setDirty, hasUnsavedChanges, clearAll],
  );

  return (
    <UnsavedChangesContext.Provider value={value}>
      {children}
    </UnsavedChangesContext.Provider>
  );
}

export function useUnsavedChanges() {
  const ctx = useContext(UnsavedChangesContext);
  if (!ctx) {
    throw new Error(
      "useUnsavedChanges debe usarse dentro de UnsavedChangesProvider",
    );
  }
  return ctx;
}

/**
 * Registra el estado sucio de una sección mientras está montada, y lo limpia al
 * desmontarse: una pestaña que ya no está no puede tener cambios pendientes.
 */
export function useRegisterUnsavedChanges(key: string, dirty: boolean) {
  const { setDirty } = useUnsavedChanges();

  useEffect(() => {
    setDirty(key, dirty);
  }, [key, dirty, setDirty]);

  useEffect(() => {
    return () => setDirty(key, false);
  }, [key, setDirty]);
}
