import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
type LegacyEditSupplierCategoryPageProps = {
  params: Promise<{ supplierCategoryId: string }>;
};

export default async function LegacyEditSupplierCategoryPage({
  params,
}: LegacyEditSupplierCategoryPageProps) {
  const { supplierCategoryId } = await params;
  redirect(`/suppliers/categories/${supplierCategoryId}`);
}
