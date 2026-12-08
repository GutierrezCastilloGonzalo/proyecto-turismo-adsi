import type { Metadata } from "next";

import { EmailDeliveriesPageContent } from "./_components/content/email-deliveries-page-content";
import { EmailDeliveriesBreadcrumbOverride } from "./_components/header/email-deliveries-breadcrumb-override";

export const metadata: Metadata = {
  title: "Entregas de correo",
};

export default function EmailDeliveriesPage() {
  return (
    <>
      <EmailDeliveriesBreadcrumbOverride />
      <EmailDeliveriesPageContent />
    </>
  );
}
