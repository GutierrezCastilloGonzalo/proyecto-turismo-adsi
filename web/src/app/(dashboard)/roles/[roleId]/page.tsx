import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
type LegacyRolePageProps = {
  params: Promise<{ roleId: string }>;
};

export default async function LegacyRolePage({ params }: LegacyRolePageProps) {
  const { roleId } = await params;
  redirect(`/users/roles/${roleId}`);
}
