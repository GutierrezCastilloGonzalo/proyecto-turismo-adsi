import { redirect } from "next/navigation";

type LegacyEditUserPageProps = {
  params: Promise<{ userId: string }>;
};

export default async function LegacyEditUserPage({
  params,
}: LegacyEditUserPageProps) {
  const { userId } = await params;
  redirect(`/users/${userId}`);
}
