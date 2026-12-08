import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
type LegacySupplierCategoryDetailPageProps = {
  params: Promise<{ supplierCategoryId: string }>;
};

export default async function LegacySupplierCategoryDetailPage({
  params,
}: LegacySupplierCategoryDetailPageProps) {
  const { supplierCategoryId } = await params;
  redirect(`/suppliers/categories/${supplierCategoryId}`);
}
