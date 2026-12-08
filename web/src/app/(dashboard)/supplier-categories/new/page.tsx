import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
export default function LegacyNewSupplierCategoryPage() {
  redirect("/suppliers/categories/new");
}
