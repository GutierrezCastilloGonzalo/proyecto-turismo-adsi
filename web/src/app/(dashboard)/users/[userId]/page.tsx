import type { Metadata } from "next";

import { UserEditView } from "../_components/user-edit-view";

type UserDetailPageProps = {
  params: Promise<{ userId: string }>;
};

export const metadata: Metadata = {
  title: "Usuario",
  description: "Detalle y edición de cuenta del panel",
};

export default async function UserDetailPage({ params }: UserDetailPageProps) {
  const { userId } = await params;
  return <UserEditView userId={userId} />;
}
