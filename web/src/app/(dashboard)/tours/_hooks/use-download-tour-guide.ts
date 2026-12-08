"use client";

import { useState } from "react";
import { toast } from "sonner";

import {
  fetchPdfDocument,
  slugifyFilenamePart,
  triggerBlobDownload,
} from "@/lib/pdf-fetch";

export type TourPdfLocale = "es" | "en";

export const TOUR_PDF_LOCALES = [
  { value: "es", label: "Español (ES)", shortLabel: "ES" },
  { value: "en", label: "English (EN)", shortLabel: "EN" },
] as const;

export function buildTourGuidePdfEndpoint(
  tourId: string,
  locale: TourPdfLocale,
): string {
  return `/api/tours/${tourId}/itineraries/guide-pdf?locale=${locale}`;
}

export function buildTourGuideFallbackFilename(
  locale: TourPdfLocale,
  tourTitle?: string,
): string {
  const slug = tourTitle ? slugifyFilenamePart(tourTitle) : "tour";
  return `Guia-Tour-${slug || "tour"}-${locale.toUpperCase()}.pdf`;
}

export function useDownloadTourGuide() {
  const [isDownloading, setIsDownloading] = useState(false);

  const downloadGuide = async (
    tourId: string,
    locale: TourPdfLocale,
    tourTitle?: string,
  ) => {
    try {
      setIsDownloading(true);
      const { blob, fileName } = await fetchPdfDocument({
        endpoint: buildTourGuidePdfEndpoint(tourId, locale),
        fallbackFileName: buildTourGuideFallbackFilename(locale, tourTitle),
        errorMessage: "No se pudo generar la guía turística en PDF.",
      });

      const url = URL.createObjectURL(blob);
      try {
        triggerBlobDownload(url, fileName);
      } finally {
        URL.revokeObjectURL(url);
      }

      toast.success(
        locale === "en"
          ? "Guía turística descargada en inglés (con fallback)"
          : "Guía turística descargada en español",
      );
    } catch (error) {
      toast.error(
        error instanceof Error
          ? error.message
          : "Error al descargar la guía turística en PDF.",
      );
    } finally {
      setIsDownloading(false);
    }
  };

  return {
    downloadGuide,
    isDownloading,
  };
}
