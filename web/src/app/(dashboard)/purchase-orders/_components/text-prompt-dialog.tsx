"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description: string;
  label: string;
  placeholder?: string;
  maxLength: number;
  /** Motivos: textarea. Códigos: input de una línea. */
  multiline?: boolean;
  confirmLabel: string;
  destructive?: boolean;
  isPending: boolean;
  /** Si rechaza, el diálogo queda abierto (el hook ya mostró el error). */
  onConfirm: (value: string) => Promise<unknown>;
};

/**
 * Pide un texto obligatorio antes de una acción: el motivo de anular una orden
 * o un pago, o el código con que el proveedor confirmó.
 */
export function TextPromptDialog({
  open,
  onOpenChange,
  title,
  description,
  label,
  placeholder,
  maxLength,
  multiline = false,
  confirmLabel,
  destructive = false,
  isPending,
  onConfirm,
}: Props) {
  const inputId = useId();
  const [value, setValue] = useState("");
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setValue("");
      setError(null);
    }
  }, [open]);

  async function handleSubmit() {
    const trimmed = value.trim();
    if (!trimmed) {
      setError("Este campo es obligatorio");
      return;
    }
    if (trimmed.length > maxLength) {
      setError(`Máximo ${maxLength} caracteres`);
      return;
    }
    try {
      await onConfirm(trimmed);
      onOpenChange(false);
    } catch {
      // El hook ya avisó con un toast; el diálogo queda abierto para reintentar.
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>

        <form
          noValidate
          onSubmit={(event) => {
            event.preventDefault();
            void handleSubmit();
          }}
          className="space-y-4"
        >
          <Field data-invalid={Boolean(error)}>
            <FieldLabel htmlFor={inputId}>{label}</FieldLabel>
            {multiline ? (
              <Textarea
                id={inputId}
                value={value}
                placeholder={placeholder}
                maxLength={maxLength}
                rows={3}
                onChange={(event) => {
                  setValue(event.target.value);
                  setError(null);
                }}
                aria-invalid={Boolean(error)}
              />
            ) : (
              <Input
                id={inputId}
                value={value}
                placeholder={placeholder}
                maxLength={maxLength}
                onChange={(event) => {
                  setValue(event.target.value);
                  setError(null);
                }}
                aria-invalid={Boolean(error)}
              />
            )}
            {error ? <FieldError>{error}</FieldError> : null}
          </Field>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isPending}
            >
              Cancelar
            </Button>
            <Button
              type="submit"
              variant={destructive ? "destructive" : "default"}
              disabled={isPending}
            >
              {isPending ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              {confirmLabel}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
