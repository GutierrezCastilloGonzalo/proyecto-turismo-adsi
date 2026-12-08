import type { Metadata } from "next";
import { Suspense } from "react";

import { Spinner } from "@/components/ui/spinner";
import { NotificationsPageContent } from "./_components/content/notifications-page-content";

export const metadata: Metadata = {
  title: "Notificaciones",
  description: "Bandeja de notificaciones",
};

export default function NotificationsPage() {
  return (
    <Suspense
      fallback={
        <div className="flex items-center justify-center py-24">
          <Spinner className="size-6" />
        </div>
      }
    >
      <NotificationsPageContent />
    </Suspense>
  );
}
