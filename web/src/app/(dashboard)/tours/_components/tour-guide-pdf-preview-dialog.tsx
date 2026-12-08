"use client";

import { PdfPreviewDialog } from "@/components/common/pdf-preview-dialog";

import {
  buildTourGuideFallbackFilename,
  buildTourGuidePdfEndpoint,
  TOUR_PDF_LOCALES,
  type TourPdfLocale,
} from "../_hooks/use-download-tour-guide";

interface TourGuidePdfPreviewDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  tourId: string;
  tourTitle?: string | null;
  locale: TourPdfLocale;
  onLocaleChange: (locale: TourPdfLocale) => void;
}

export function TourGuidePdfPreviewDialog({
  open,
  onOpenChange,
  tourId,
  tourTitle,
  locale,
  onLocaleChange,
}: TourGuidePdfPreviewDialogProps) {
  const normalizedTitle = tourTitle?.trim() || undefined;

  return (
    <PdfPreviewDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Vista previa · Guía turística"
      description={normalizedTitle}
      endpoint={open ? buildTourGuidePdfEndpoint(tourId, locale) : null}
      fallbackFileName={buildTourGuideFallbackFilename(locale, normalizedTitle)}
      loadingMessage="Generando guía turística en PDF..."
      errorMessage="No se pudo generar la guía turística en PDF."
      previewTitle={
        normalizedTitle
          ? `Vista previa de guía · ${normalizedTitle}`
          : "Vista previa de guía turística"
      }
      locales={TOUR_PDF_LOCALES}
      locale={locale}
      onLocaleChange={(next) => {
        if (next === "es" || next === "en") {
          onLocaleChange(next);
        }
      }}
      downloadSuccessMessage={
        locale === "en"
          ? "Guía turística descargada en inglés (con fallback)"
          : "Guía turística descargada en español"
      }
    />
  );
}
