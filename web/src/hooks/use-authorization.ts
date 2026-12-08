"use client";

import { useCallback, useMemo } from "react";

import { useSession } from "@/hooks/use-auth";

/** Wildcard de Superadmin (mismo valor que AppRole.AdminWildcardKey en backend). */
export const ADMIN_WILDCARD_KEY = "*:*";

/**
 * Autorización basada en permisos de sesión (Resource:Action).
 * Superadmin llega como *:*. También se aceptan * y Resource:*.
 */
export function useAuthorization() {
  const { data: session, isLoading, isFetching } = useSession();

  const permissionSet = useMemo(() => {
    return new Set(session?.permissions ?? []);
  }, [session?.permissions]);

  const roleSet = useMemo(() => {
    return new Set(session?.roles ?? []);
  }, [session?.roles]);

  const isSuperAdmin = useMemo(() => {
    return (
      permissionSet.has(ADMIN_WILDCARD_KEY) ||
      permissionSet.has("*") ||
      roleSet.has("Superadmin")
    );
  }, [permissionSet, roleSet]);

  const canAccessPermission = useCallback(
    (resource: string, action: string) => {
      if (
        isSuperAdmin ||
        permissionSet.has(ADMIN_WILDCARD_KEY) ||
        permissionSet.has("*") ||
        permissionSet.has(`${resource}:*`)
      ) {
        return true;
      }
      return permissionSet.has(`${resource}:${action}`);
    },
    [isSuperAdmin, permissionSet],
  );

  const hasRole = useCallback((role: string) => roleSet.has(role), [roleSet]);

  return {
    session,
    isLoading: isLoading || isFetching,
    canAccessPermission,
    hasRole,
    isSuperAdmin,
    permissions: session?.permissions ?? [],
    roles: session?.roles ?? [],
  };
}
