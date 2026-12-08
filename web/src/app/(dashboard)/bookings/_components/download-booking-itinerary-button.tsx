"use client";

import { FileTextIcon } from "lucide-react";
import { useState } from "react";

import { PdfPreviewDialog } from "@/components/common/pdf-preview-dialog";
import { Button } from "@/components/ui/button";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";

import {
  BOOKING_PDF_LOCALES,
  type BookingPdfLocale,
  buildBookingItineraryFallbackFilename,
  buildBookingItineraryPdfEndpoint,
} from "../_hooks/use-download-booking-itinerary";

type DownloadBookingItineraryButtonProps = {
  bookingId: string;
  bookingCode?: string;
  customerName?: string;
  tourName?: string;
  status?: string;
  disabled?: boolean;
  disabledReason?: string;
  size?: "xs" | "sm" | "default" | "lg";
  variant?: "outline" | "default" | "secondary" | "ghost";
};

export function DownloadBookingItineraryButton({
  bookingId,
  bookingCode,
  customerName,
  tourName,
  status,
  disabled = false,
  disabledReason,
  size = "default",
  variant = "outline",
}: DownloadBookingItineraryButtonProps) {
  const [previewOpen, setPreviewOpen] = useState(false);
  const [previewLocale, setPreviewLocale] = useState<BookingPdfLocale>("es");

  const isQuote = status === "QUOTE";
  const label = isQuote
    ? "Cotización e Itinerario (PDF)"
    : "Itinerario y Voucher (PDF)";

  const openPreview = () => {
    setPreviewLocale("es");
    setPreviewOpen(true);
  };

  if (disabled) {
    const buttonNode = (
      <Button type="button" variant={variant} size={size} disabled>
        <FileTextIcon data-icon="inline-start" />
        {label}
      </Button>
    );

    if (disabledReason) {
      return (
        <Tooltip>
          <TooltipTrigger render={<span className="inline-block" />}>
            {buttonNode}
          </TooltipTrigger>
          <TooltipContent side="bottom">{disabledReason}</TooltipContent>
        </Tooltip>
      );
    }

    return buttonNode;
  }

  const descriptionParts = [bookingCode, customerName, tourName].filter(
    Boolean,
  );

  return (
    <>
      <Button type="button" variant={variant} size={size} onClick={openPreview}>
        <FileTextIcon data-icon="inline-start" />
        {label}
      </Button>

      <PdfPreviewDialog
        open={previewOpen}
        onOpenChange={setPreviewOpen}
        title={
          isQuote
            ? "Vista previa · Cotización e Itinerario"
            : "Vista previa · Itinerario y Voucher"
        }
        description={
          descriptionParts.length > 0 ? descriptionParts.join(" · ") : undefined
        }
        endpoint={
          previewOpen
            ? buildBookingItineraryPdfEndpoint(bookingId, previewLocale)
            : null
        }
        fallbackFileName={buildBookingItineraryFallbackFilename(previewLocale, {
          bookingCode,
          customerName,
          tourName,
        })}
        loadingMessage={
          isQuote
            ? "Generando cotización e itinerario en PDF..."
            : "Generando itinerario y voucher en PDF..."
        }
        errorMessage="No se pudo generar el itinerario y voucher de reserva en PDF."
        previewTitle={
          bookingCode ? `Vista previa PDF de ${bookingCode}` : label
        }
        locales={BOOKING_PDF_LOCALES}
        locale={previewLocale}
        onLocaleChange={(next) => {
          if (next === "es" || next === "en") {
            setPreviewLocale(next);
          }
        }}
        downloadSuccessMessage={
          previewLocale === "en"
            ? "Itinerario de reserva descargado en inglés"
            : "Itinerario de reserva descargado en español"
        }
      />
    </>
  );
}
