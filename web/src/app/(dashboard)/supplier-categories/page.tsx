import { redirect } from "next/navigation";

// legacy redirect, quitar en Q2
export default function LegacySupplierCategoriesPage() {
  redirect("/suppliers/categories");
}
