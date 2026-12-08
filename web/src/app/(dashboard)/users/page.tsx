import type { Metadata } from "next";

import { UsersListView } from "./_components/users-list-view";

export const metadata: Metadata = {
  title: "Usuarios",
  description: "Gestión de usuarios del panel",
};

export default function UsersPage() {
  return <UsersListView />;
}
