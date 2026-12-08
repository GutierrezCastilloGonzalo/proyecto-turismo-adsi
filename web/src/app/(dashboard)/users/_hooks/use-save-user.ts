"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

function errorMessage(error: unknown, fallback: string) {
  const err = error as FetchErrorResponse;
  return err?.message || fallback;
}

function sameRoleIds(left: string[], right: string[]) {
  if (left.length !== right.length) return false;
  const a = [...left].sort();
  const b = [...right].sort();
  return a.every((id, index) => id === b[index]);
}

type SaveUserInput = {
  email: string;
  previousEmail: string;
  roleIds: string[];
  previousRoleIds: string[];
  password?: string;
  includeRoles: boolean;
};

const SAVE_USER_INVALIDATES = [
  "/api/accounts",
  "/api/accounts/{accountId}",
  "/api/accounts/{accountId}/roles",
] as const;

export function useSaveUser(accountId: string) {
  const emailMutation = backend.useMutation(
    "put",
    "/api/accounts/{accountId}/email",
    { meta: { invalidates: SAVE_USER_INVALIDATES } },
  );
  const rolesMutation = backend.useMutation(
    "put",
    "/api/accounts/{accountId}/roles",
    { meta: { invalidates: SAVE_USER_INVALIDATES } },
  );
  const passwordMutation = backend.useMutation(
    "put",
    "/api/accounts/{accountId}/password",
    { meta: { invalidates: SAVE_USER_INVALIDATES } },
  );

  async function saveUser(input: SaveUserInput) {
    const nextEmail = input.email.trim();
    const password = input.password?.trim() ?? "";
    const emailChanged = nextEmail !== input.previousEmail.trim();
    const rolesChanged =
      input.includeRoles && !sameRoleIds(input.roleIds, input.previousRoleIds);

    if (!emailChanged && !rolesChanged && !password) {
      toast.message("No hay cambios para guardar");
      return;
    }

    try {
      if (emailChanged) {
        await emailMutation.mutateAsync({
          params: { path: { accountId } },
          body: { email: nextEmail },
        });
      }
      if (rolesChanged) {
        await rolesMutation.mutateAsync({
          params: { path: { accountId } },
          body: { roleIds: input.roleIds },
        });
      }
      if (password) {
        await passwordMutation.mutateAsync({
          params: { path: { accountId } },
          body: { password },
        });
      }
      toast.success("Cambios guardados");
    } catch (error) {
      toast.error(errorMessage(error, "No se pudieron guardar los cambios"));
      throw error;
    }
  }

  return {
    saveUser,
    isPending:
      emailMutation.isPending ||
      rolesMutation.isPending ||
      passwordMutation.isPending,
  };
}
