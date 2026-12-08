import type { Metadata } from "next";

import { RoleCreateView } from "../_components/role-create-view";

export const metadata: Metadata = {
  title: "Nuevo rol",
  description: "Crear un nuevo rol con permisos",
};

export default function NewRolePage() {
  return <RoleCreateView />;
}
