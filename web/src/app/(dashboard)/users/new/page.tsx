import type { Metadata } from "next";

import { UserCreateView } from "../_components/user-create-view";

export const metadata: Metadata = {
  title: "Nuevo usuario",
  description: "Alta de usuario del panel",
};

export default function NewUserPage() {
  return <UserCreateView />;
}
