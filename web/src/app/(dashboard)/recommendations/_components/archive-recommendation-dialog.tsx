"use client";

import { Loader2Icon } from "lucide-react";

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

import { useDeactivateRecommendation } from "../_hooks/use-deactivate-recommendation";
import {
  type RecommendationResponse,
  recommendationDisplayName,
} from "../_types/recommendation";

type ArchiveRecommendationDialogProps = {
  recommendation: RecommendationResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveRecommendationDialog({
  recommendation,
  open,
  onOpenChange,
}: ArchiveRecommendationDialogProps) {
  const { deactivateRecommendation, isPending } = useDeactivateRecommendation();
  const label = recommendation
    ? (recommendationDisplayName(recommendation) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!recommendation) return;
    deactivateRecommendation(
      { params: { path: { recommendationId: recommendation.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar recomendación</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar la recomendación{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !recommendation}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Archivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
