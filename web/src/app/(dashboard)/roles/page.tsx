import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
/** Roles vive dentro de Accesos; la ruta vieja se conserva por enlaces guardados. */
export default function LegacyRolesPage() {
  redirect("/users/roles");
}
