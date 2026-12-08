import { redirect } from "next/navigation";

type LegacyEditSupplierPageProps = {
  params: Promise<{ supplierId: string }>;
};

export default async function LegacyEditSupplierPage({
  params,
}: LegacyEditSupplierPageProps) {
  const { supplierId } = await params;
  redirect(`/suppliers/${supplierId}`);
}
