"use client";

import { FileTextIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";

import type { TourPdfLocale } from "../_hooks/use-download-tour-guide";
import { TourGuidePdfPreviewDialog } from "./tour-guide-pdf-preview-dialog";

type DownloadTourGuideButtonProps = {
  tourId: string;
  tourTitle?: string | null;
  disabled?: boolean;
  size?: "sm" | "default" | "lg";
  variant?: "outline" | "default" | "secondary" | "ghost";
};

export function DownloadTourGuideButton({
  tourId,
  tourTitle,
  disabled = false,
  size = "default",
  variant = "outline",
}: DownloadTourGuideButtonProps) {
  const [previewOpen, setPreviewOpen] = useState(false);
  const [previewLocale, setPreviewLocale] = useState<TourPdfLocale>("es");

  const openPreview = () => {
    setPreviewLocale("es");
    setPreviewOpen(true);
  };

  return (
    <>
      <Button
        type="button"
        variant={variant}
        size={size}
        disabled={disabled}
        onClick={openPreview}
      >
        <FileTextIcon data-icon="inline-start" />
        Guía (PDF)
      </Button>

      <TourGuidePdfPreviewDialog
        open={previewOpen}
        onOpenChange={setPreviewOpen}
        tourId={tourId}
        tourTitle={tourTitle}
        locale={previewLocale}
        onLocaleChange={setPreviewLocale}
      />
    </>
  );
}
