/** Nombre del rol seed de sistema (backend: `AppRole.AdminRoleName`). */
export const SUPERADMIN_ROLE_NAME = "Superadmin";

export function isSuperAdminRole(name: string | null | undefined): boolean {
  return (
    (name ?? "").trim().toLowerCase() === SUPERADMIN_ROLE_NAME.toLowerCase()
  );
}
