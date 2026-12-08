import type { Metadata } from "next";

import { RolesListView } from "./_components/roles-list-view";

export const metadata: Metadata = {
  title: "Roles",
  description: "Gestión de roles y permisos",
};

export default function RolesPage() {
  return <RolesListView />;
}
