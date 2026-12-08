import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
type LegacyEditRolePageProps = {
  params: Promise<{ roleId: string }>;
};

export default async function LegacyEditRolePage({
  params,
}: LegacyEditRolePageProps) {
  const { roleId } = await params;
  redirect(`/users/roles/${roleId}`);
}
