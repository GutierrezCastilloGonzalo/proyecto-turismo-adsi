import { redirect } from "next/navigation";

type LegacyEditCustomerPageProps = {
  params: Promise<{ customerId: string }>;
};

export default async function LegacyEditCustomerPage({
  params,
}: LegacyEditCustomerPageProps) {
  const { customerId } = await params;
  redirect(`/customers/${customerId}`);
}
