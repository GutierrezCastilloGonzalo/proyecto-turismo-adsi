"use client";

import {
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useMemo,
  useState,
} from "react";

import { useAuthorization } from "@/hooks/use-authorization";
import { useEntityTranslations } from "@/hooks/use-entity-translations";
import { entityTranslationPermissions } from "@/lib/i18n/entity-translation-permissions";
import {
  isTranslatable,
  type TranslationCoverage,
} from "@/lib/i18n/translatable-registry";

import { EntityTranslationsSheet } from "./entity-translations-sheet";

export type SourceValues = Record<string, string | null | undefined>;

type EntityI18nContextValue = {
  entityType: string;
  entityId: string | null | undefined;
  sourceValues: SourceValues;
  canView: boolean;
  canEdit: boolean;
  coverage: TranslationCoverage | null;
  isLoading: boolean;
  openSheet: () => void;
  closeSheet: () => void;
  sheetOpen: boolean;
};

const EntityI18nContext = createContext<EntityI18nContextValue | null>(null);

export function useEntityI18n() {
  const ctx = useContext(EntityI18nContext);
  if (!ctx) {
    throw new Error("useEntityI18n debe usarse dentro de EntityI18nProvider");
  }
  return ctx;
}

export function useEntityI18nOptional() {
  return useContext(EntityI18nContext);
}

type EntityI18nProviderProps = {
  entityType: string;
  entityId: string | null | undefined;
  sourceValues?: SourceValues;
  /** Fichas en modo "view": el panel abre, pero no deja guardar. */
  readOnly?: boolean;
  children: ReactNode;
};

export function EntityI18nProvider({
  entityType,
  entityId,
  sourceValues = {},
  readOnly = false,
  children,
}: EntityI18nProviderProps) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    entityTranslationPermissions.view.resource,
    entityTranslationPermissions.view.action,
  );
  const canCreate = canAccessPermission(
    entityTranslationPermissions.create.resource,
    entityTranslationPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    entityTranslationPermissions.update.resource,
    entityTranslationPermissions.update.action,
  );
  const canEdit = (canCreate || canUpdate) && !readOnly;

  const enabled = canView && isTranslatable(entityType) && Boolean(entityId);

  const { coverage, isLoading, findRow, upsertLocale, isSaving, config } =
    useEntityTranslations({
      entityType,
      entityId,
      enabled,
    });

  const [sheetOpen, setSheetOpen] = useState(false);

  const openSheet = useCallback(() => {
    if (!entityId || !canView) return;
    setSheetOpen(true);
  }, [canView, entityId]);

  const closeSheet = useCallback(() => setSheetOpen(false), []);

  const value = useMemo<EntityI18nContextValue>(
    () => ({
      entityType,
      entityId,
      sourceValues,
      canView: canView && isTranslatable(entityType),
      canEdit,
      coverage: enabled ? coverage : null,
      isLoading: enabled ? isLoading : false,
      openSheet,
      closeSheet,
      sheetOpen,
    }),
    [
      canEdit,
      canView,
      closeSheet,
      coverage,
      enabled,
      entityId,
      entityType,
      isLoading,
      openSheet,
      sheetOpen,
      sourceValues,
    ],
  );

  return (
    <EntityI18nContext.Provider value={value}>
      {children}
      {value.canView && entityId ? (
        <EntityTranslationsSheet
          open={sheetOpen}
          onOpenChange={setSheetOpen}
          sourceValues={sourceValues}
          config={config}
          coverage={coverage}
          findRow={findRow}
          upsertLocale={upsertLocale}
          isSaving={isSaving}
          canEdit={canEdit}
          isLoading={isLoading}
        />
      ) : null}
    </EntityI18nContext.Provider>
  );
}
