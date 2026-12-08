import type { Metadata } from "next";
import { Suspense } from "react";

import { Spinner } from "@/components/ui/spinner";

import { TourEditView } from "../_components/tour-edit-view";

type TourDetailPageProps = {
  params: Promise<{ tourId: string }>;
};

export const metadata: Metadata = {
  title: "Tour",
  description: "Detalle y edición de tour",
};

export default async function TourDetailPage({ params }: TourDetailPageProps) {
  const { tourId } = await params;
  return (
    <Suspense
      fallback={
        <div className="flex items-center justify-center py-24">
          <Spinner className="size-6" />
        </div>
      }
    >
      <TourEditView tourId={tourId} />
    </Suspense>
  );
}
