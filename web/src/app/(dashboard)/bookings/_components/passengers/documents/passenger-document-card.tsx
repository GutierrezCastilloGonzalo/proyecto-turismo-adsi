"use client";

import {
  AlertTriangleIcon,
  FileIcon,
  FileTextIcon,
  Trash2Icon,
} from "lucide-react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { formatInLocal } from "@/lib/date";
import { cn } from "@/lib/utils";

import { isExpiredBeforeTravel } from "../../../_schemas/passenger-document-schema";

type PassengerDocumentCardProps = {
  document: {
    id: string;
    documentType: string;
    documentNumber: string | null;
    expirationDate: string | null;
    url: string;
    fileName: string;
    contentType: string | null;
  };
  documentTypeLabel: string;
  travelDate: string | null | undefined;
  canDelete: boolean;
  onDelete: () => void;
  onPreview: () => void;
};

export function PassengerDocumentCard({
  document,
  documentTypeLabel,
  travelDate,
  canDelete,
  onDelete,
  onPreview,
}: PassengerDocumentCardProps) {
  const expired = isExpiredBeforeTravel(document.expirationDate, travelDate);

  return (
    <div
      role="button"
      tabIndex={0}
      onClick={onPreview}
      onKeyDown={(e) => {
        if (e.key === "Enter" || e.key === " ") {
          e.preventDefault();
          onPreview();
        }
      }}
      className={cn(
        "group flex cursor-pointer flex-col gap-2 rounded-xl border p-3 text-left transition-colors hover:border-primary/40",
        expired
          ? "border-destructive/50 bg-destructive/5"
          : "border-brand-border",
      )}
    >
      <div className="flex items-start gap-2.5">
        {document.contentType?.startsWith("image/") ? (
          // eslint-disable-next-line @next/next/no-img-element -- URL de R2 externa, no pasa por el optimizador de next/image.
          <img
            src={document.url}
            alt={document.fileName}
            className="size-10 shrink-0 rounded-lg border border-brand-border object-cover"
          />
        ) : (
          <div className="flex size-10 shrink-0 items-center justify-center rounded-lg border border-brand-border bg-muted/40">
            <FileIcon className="size-4 text-muted-foreground" />
          </div>
        )}
        <div className="min-w-0 flex-1">
          <p className="text-sm font-medium">{documentTypeLabel}</p>
          <p className="truncate text-xs text-muted-foreground">
            {document.fileName}
          </p>
        </div>
        {canDelete ? (
          <Button
            type="button"
            variant="ghost"
            size="icon-sm"
            aria-label="Eliminar documento"
            className="opacity-0 group-hover:opacity-100"
            onClick={(e) => {
              e.preventDefault();
              e.stopPropagation();
              onDelete();
            }}
          >
            <Trash2Icon className="size-3.5" />
          </Button>
        ) : null}
      </div>

      <div className="flex flex-wrap items-center gap-1.5 text-xs">
        {document.documentNumber ? (
          <span className="text-muted-foreground">
            {document.documentNumber}
          </span>
        ) : null}
        {document.expirationDate ? (
          expired ? (
            <Badge
              variant="outline"
              className="gap-1 border-destructive/50 bg-destructive/10 font-normal text-destructive"
            >
              <AlertTriangleIcon className="size-3" />
              Vence antes del viaje ·{" "}
              {formatInLocal(document.expirationDate, "d MMM yyyy")}
            </Badge>
          ) : (
            <span className="flex items-center gap-1 text-muted-foreground">
              <FileTextIcon className="size-3" />
              Vence {formatInLocal(document.expirationDate, "d MMM yyyy")}
            </span>
          )
        ) : null}
      </div>
    </div>
  );
}
