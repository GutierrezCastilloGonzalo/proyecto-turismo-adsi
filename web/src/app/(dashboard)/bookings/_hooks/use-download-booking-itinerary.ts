"use client";

import { useState } from "react";
import { toast } from "sonner";

import {
  fetchPdfDocument,
  slugifyFilenamePart,
  triggerBlobDownload,
} from "@/lib/pdf-fetch";

export type BookingPdfLocale = "es" | "en";

export const BOOKING_PDF_LOCALES = [
  { value: "es", label: "Español (ES)", shortLabel: "ES" },
  { value: "en", label: "English (EN)", shortLabel: "EN" },
] as const;

export interface DownloadBookingItineraryOptions {
  bookingCode?: string;
  customerName?: string;
  tourName?: string;
}

export function buildBookingItineraryPdfEndpoint(
  bookingId: string,
  locale: BookingPdfLocale,
): string {
  return `/api/bookings/${bookingId}/itinerary-pdf?locale=${locale}`;
}

export function buildBookingItineraryFallbackFilename(
  locale: BookingPdfLocale,
  options?: DownloadBookingItineraryOptions,
): string {
  const parts = ["Voucher"];
  if (options?.bookingCode) {
    parts.push(slugifyFilenamePart(options.bookingCode));
  }
  if (options?.tourName) {
    parts.push(slugifyFilenamePart(options.tourName));
  }
  if (options?.customerName) {
    parts.push(slugifyFilenamePart(options.customerName));
  }
  if (parts.length === 1) {
    parts.push("Reserva");
  }
  parts.push(locale.toUpperCase());
  return `${parts.filter(Boolean).join("-")}.pdf`;
}

export function useDownloadBookingItinerary() {
  const [isDownloading, setIsDownloading] = useState(false);

  const downloadItinerary = async (
    bookingId: string,
    locale: BookingPdfLocale,
    options?: DownloadBookingItineraryOptions,
  ) => {
    try {
      setIsDownloading(true);
      const { blob, fileName } = await fetchPdfDocument({
        endpoint: buildBookingItineraryPdfEndpoint(bookingId, locale),
        fallbackFileName: buildBookingItineraryFallbackFilename(
          locale,
          options,
        ),
        errorMessage:
          "No se pudo generar el itinerario y voucher de reserva en PDF.",
      });

      const url = URL.createObjectURL(blob);
      try {
        triggerBlobDownload(url, fileName);
      } finally {
        URL.revokeObjectURL(url);
      }

      toast.success(
        locale === "en"
          ? "Itinerario de reserva descargado en inglés"
          : "Itinerario de reserva descargado en español",
      );
    } catch (error) {
      toast.error(
        error instanceof Error
          ? error.message
          : "Error al descargar el PDF del itinerario de reserva.",
      );
    } finally {
      setIsDownloading(false);
    }
  };

  return {
    downloadItinerary,
    isDownloading,
  };
}
