"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useDeleteSupplierCategory } from "../_hooks/use-delete-supplier-category";
import type { SupplierCategoryResponse } from "../_types/supplier-category";

type DeleteSupplierCategoryDialogProps = {
  supplierCategory: SupplierCategoryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

export function DeleteSupplierCategoryDialog({
  supplierCategory,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteSupplierCategoryDialogProps) {
  const confirmId = useId();
  const { deleteSupplierCategory, isPending } = useDeleteSupplierCategory({
    redirectToList,
  });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const canDelete =
    Boolean(supplierCategory) &&
    confirmation.trim() === (supplierCategory?.name ?? "");

  function handleConfirm() {
    if (!supplierCategory || !canDelete) return;
    deleteSupplierCategory(
      {
        params: {
          path: { supplierCategoryId: supplierCategory.id },
        },
      },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar categoría</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente la
            categoría{" "}
            <span className="font-medium text-foreground">
              {supplierCategory?.name ?? ""}
            </span>
            .
          </AlertDialogDescription>
        </AlertDialogHeader>
        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe{" "}
            <span className="font-medium">{supplierCategory?.name}</span> para
            confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={supplierCategory?.name}
            disabled={isPending || !supplierCategory}
            autoComplete="off"
          />
        </Field>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !canDelete}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Eliminar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
