"use client";

import { FileIcon } from "lucide-react";
import { useState } from "react";

import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";

import {
  useDeletePassengerDocument,
  usePassengerDocuments,
} from "../../../_hooks/use-passenger-documents";
import { passengerDocumentTypeLabel } from "../../../_schemas/passenger-document-schema";
import { PassengerDocumentCard } from "./passenger-document-card";
import { PassengerDocumentDropzone } from "./passenger-document-dropzone";
import { PassengerDocumentPreviewDialog } from "./passenger-document-preview-dialog";

type Props = {
  passengerId: string;
  passengerName: string;
  /** Fecha de viaje de la reserva, para la alerta de vencimiento. Ya viene cargada en la página de la reserva — no hace falta pedirla de nuevo. */
  travelDate: string | null | undefined;
  canUpload: boolean;
  canDelete: boolean;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function PassengerDocumentsDialog({
  passengerId,
  passengerName,
  travelDate,
  canUpload,
  canDelete,
  open,
  onOpenChange,
}: Props) {
  const { data, isLoading } = usePassengerDocuments(passengerId, open);
  const { deleteDocument, isPending: isDeleting } =
    useDeletePassengerDocument();
  const [toDelete, setToDelete] = useState<string | null>(null);

  const documents = data ?? [];
  const [previewId, setPreviewId] = useState<string | null>(null);
  const previewDocument =
    documents.find((document) => document.id === previewId) ?? null;

  return (
    <>
      <Dialog open={open} onOpenChange={onOpenChange}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Documentos de {passengerName}</DialogTitle>
            <DialogDescription>
              Pasaporte, DNI y demás documentos de viaje. Un documento vencido
              antes de la fecha de viaje se marca en rojo.
            </DialogDescription>
          </DialogHeader>

          {canUpload ? (
            <PassengerDocumentDropzone passengerId={passengerId} />
          ) : null}

          {isLoading ? (
            <div className="flex items-center justify-center py-8">
              <Spinner className="size-6" />
            </div>
          ) : documents.length === 0 ? (
            <Empty className="border-0 py-6">
              <EmptyHeader>
                <EmptyMedia variant="icon">
                  <FileIcon />
                </EmptyMedia>
                <EmptyTitle>Todavía no hay documentos</EmptyTitle>
                <EmptyDescription>
                  Subí el pasaporte, DNI o seguro de viaje de este pasajero.
                </EmptyDescription>
              </EmptyHeader>
            </Empty>
          ) : (
            <div className="grid gap-2">
              {documents.map((document) => (
                <PassengerDocumentCard
                  key={document.id}
                  document={document}
                  documentTypeLabel={passengerDocumentTypeLabel(
                    document.documentType,
                  )}
                  travelDate={travelDate}
                  canDelete={canDelete}
                  onDelete={() => setToDelete(document.id)}
                  onPreview={() => setPreviewId(document.id)}
                />
              ))}
            </div>
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDialog
        open={toDelete !== null}
        onOpenChange={(isOpen) => {
          if (!isOpen) setToDelete(null);
        }}
        title="¿Eliminar el documento?"
        description="El documento se elimina del pasajero y del almacenamiento. No se puede deshacer."
        confirmLabel="Eliminar"
        cancelLabel="Cancelar"
        destructive
        isPending={isDeleting}
        onConfirm={() => {
          if (!toDelete) return;
          deleteDocument(
            { params: { path: { passengerId, documentId: toDelete } } },
            { onSuccess: () => setToDelete(null) },
          );
        }}
      />

      <PassengerDocumentPreviewDialog
        document={previewDocument}
        documentTypeLabel={
          previewDocument
            ? passengerDocumentTypeLabel(previewDocument.documentType)
            : ""
        }
        onOpenChange={(isOpen) => {
          if (!isOpen) setPreviewId(null);
        }}
      />
    </>
  );
}
