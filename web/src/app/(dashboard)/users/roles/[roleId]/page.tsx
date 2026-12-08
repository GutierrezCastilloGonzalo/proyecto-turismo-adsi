import type { Metadata } from "next";

import { RoleEditView } from "../_components/role-edit-view";

type RoleDetailPageProps = {
  params: Promise<{ roleId: string }>;
};

export const metadata: Metadata = {
  title: "Rol",
  description: "Detalle y edición de rol y permisos",
};

export default async function RoleDetailPage({ params }: RoleDetailPageProps) {
  const { roleId } = await params;
  return <RoleEditView roleId={roleId} />;
}
