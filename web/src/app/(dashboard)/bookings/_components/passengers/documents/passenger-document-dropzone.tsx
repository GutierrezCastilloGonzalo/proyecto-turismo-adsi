"use client";

import { FileTextIcon, UploadIcon } from "lucide-react";
import { useEffect, useId, useRef, useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { DatePickerField } from "@/components/ui/date-picker-field";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";

import { useUploadPassengerDocument } from "../../../_hooks/use-passenger-documents";
import {
  ACCEPTED_DOCUMENT_TYPES_ATTRIBUTE,
  DOCUMENT_TYPES_CAPTION,
  PASSENGER_DOCUMENT_TYPES,
  validateDocumentFile,
} from "../../../_schemas/passenger-document-schema";

type Props = {
  passengerId: string;
};

/**
 * A diferencia de una foto de tour, un documento no se puede subir con sólo el
 * archivo: hace falta saber de qué tipo es. Por eso el drop no dispara la
 * subida directo — deja el archivo "pendiente" y abre un mini formulario de
 * metadata que recién al confirmar dispara la request.
 */
export function PassengerDocumentDropzone({ passengerId }: Props) {
  const { uploadDocumentAsync, isPending } =
    useUploadPassengerDocument(passengerId);
  const inputRef = useRef<HTMLInputElement>(null);
  const [isOver, setIsOver] = useState(false);
  const [pendingFile, setPendingFile] = useState<File | null>(null);
  const [documentType, setDocumentType] =
    useState<(typeof PASSENGER_DOCUMENT_TYPES)[number]["value"]>("Passport");
  const [documentNumber, setDocumentNumber] = useState("");
  const [expirationDate, setExpirationDate] = useState("");

  const typeId = useId();
  const numberId = useId();
  const expirationId = useId();

  const [previewUrl, setPreviewUrl] = useState<string | null>(null);

  // Sólo las imágenes tienen preview visual; un PDF muestra su icono. La URL
  // se revoca al cambiar de archivo o desmontar, para no filtrar memoria.
  useEffect(() => {
    if (!pendingFile || !pendingFile.type.startsWith("image/")) {
      setPreviewUrl(null);
      return;
    }
    const url = URL.createObjectURL(pendingFile);
    setPreviewUrl(url);
    return () => URL.revokeObjectURL(url);
  }, [pendingFile]);

  function pickFile(files: FileList | null) {
    const file = files?.[0];
    if (!file) return;

    const error = validateDocumentFile(file);
    if (error) {
      toast.error(`${file.name}: ${error}`);
      return;
    }

    setPendingFile(file);
  }

  function reset() {
    setPendingFile(null);
    setDocumentNumber("");
    setExpirationDate("");
  }

  async function confirmUpload() {
    if (!pendingFile) return;
    try {
      await uploadDocumentAsync({
        file: pendingFile,
        documentType,
        documentNumber: documentNumber.trim() || null,
        expirationDate: expirationDate || null,
      });
      reset();
    } catch {
      // El toast lo emite el onError del hook.
    }
  }

  if (pendingFile) {
    if (isPending) {
      return (
        <div className="flex items-center gap-3 rounded-xl border border-brand-border bg-muted/20 p-4">
          <FilePreview file={pendingFile} previewUrl={previewUrl} />
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-medium">{pendingFile.name}</p>
            <p className="flex items-center gap-1.5 text-xs text-muted-foreground">
              <Spinner className="size-3.5" />
              Subiendo documento…
            </p>
          </div>
        </div>
      );
    }

    return (
      <div className="space-y-3 rounded-xl border border-brand-border p-4">
        <div className="flex items-center gap-3">
          <FilePreview file={pendingFile} previewUrl={previewUrl} />
          <p className="min-w-0 flex-1 truncate text-sm font-medium">
            {pendingFile.name}
          </p>
        </div>

        <div className="grid gap-3 @sm:grid-cols-2">
          <Field>
            <FieldLabel htmlFor={typeId}>Tipo de documento</FieldLabel>
            <Select
              items={PASSENGER_DOCUMENT_TYPES}
              value={documentType}
              disabled={isPending}
              onValueChange={(value) => {
                if (typeof value === "string")
                  setDocumentType(
                    value as (typeof PASSENGER_DOCUMENT_TYPES)[number]["value"],
                  );
              }}
            >
              <SelectTrigger id={typeId} className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {PASSENGER_DOCUMENT_TYPES.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>

          <Field>
            <FieldLabel htmlFor={numberId}>Número (opcional)</FieldLabel>
            <Input
              id={numberId}
              value={documentNumber}
              disabled={isPending}
              onChange={(e) => setDocumentNumber(e.target.value)}
            />
          </Field>

          <Field className="@sm:col-span-2">
            <FieldLabel htmlFor={expirationId}>
              Vencimiento (opcional)
            </FieldLabel>
            <DatePickerField
              id={expirationId}
              value={expirationDate}
              disabled={isPending}
              placeholder="dd/mm/aaaa"
              onChange={(value) => setExpirationDate(value)}
            />
          </Field>
        </div>

        <div className="flex justify-end gap-2">
          <Button type="button" variant="ghost" onClick={reset}>
            Cancelar
          </Button>
          <Button type="button" onClick={confirmUpload}>
            Subir documento
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center gap-2 rounded-xl border border-dashed p-6 text-center transition-colors",
        isOver ? "border-primary bg-primary/5" : "border-brand-border",
      )}
      onDragOver={(event) => {
        event.preventDefault();
        setIsOver(true);
      }}
      onDragLeave={() => setIsOver(false)}
      onDrop={(event) => {
        event.preventDefault();
        setIsOver(false);
        pickFile(event.dataTransfer.files);
      }}
    >
      <UploadIcon className="size-5 text-muted-foreground" />
      <p className="text-sm text-muted-foreground">
        Arrastrá el archivo acá o{" "}
        <button
          type="button"
          className="underline underline-offset-2"
          onClick={() => inputRef.current?.click()}
        >
          elegilo del equipo
        </button>
      </p>
      <p className="text-xs text-muted-foreground">{DOCUMENT_TYPES_CAPTION}</p>

      <input
        ref={inputRef}
        type="file"
        accept={ACCEPTED_DOCUMENT_TYPES_ATTRIBUTE}
        className="sr-only"
        onChange={(event) => {
          pickFile(event.target.files);
          event.target.value = "";
        }}
      />
    </div>
  );
}

/** Thumbnail para imágenes; icono para PDF y demás formatos sin preview visual. */
function FilePreview({
  file,
  previewUrl,
}: {
  file: File;
  previewUrl: string | null;
}) {
  if (previewUrl) {
    return (
      // eslint-disable-next-line @next/next/no-img-element -- blob: local, no pasa por el optimizador de next/image.
      <img
        src={previewUrl}
        alt={file.name}
        className="size-12 shrink-0 rounded-lg border border-brand-border object-cover"
      />
    );
  }

  return (
    <div className="flex size-12 shrink-0 items-center justify-center rounded-lg border border-brand-border bg-muted/40">
      <FileTextIcon className="size-5 text-muted-foreground" />
    </div>
  );
}
