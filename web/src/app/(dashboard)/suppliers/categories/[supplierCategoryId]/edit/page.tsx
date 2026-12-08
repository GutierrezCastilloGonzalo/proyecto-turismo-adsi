import { redirect } from "next/navigation";

type LegacyEditSupplierCategoryPageProps = {
  params: Promise<{ supplierCategoryId: string }>;
};

export default async function LegacyEditSupplierCategoryPage({
  params,
}: LegacyEditSupplierCategoryPageProps) {
  const { supplierCategoryId } = await params;
  redirect(`/suppliers/categories/${supplierCategoryId}`);
}
