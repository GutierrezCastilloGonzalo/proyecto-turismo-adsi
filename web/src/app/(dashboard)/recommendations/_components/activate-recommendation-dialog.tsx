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

import { useActivateRecommendation } from "../_hooks/use-activate-recommendation";
import {
  type RecommendationResponse,
  recommendationDisplayName,
} from "../_types/recommendation";

type ActivateRecommendationDialogProps = {
  recommendation: RecommendationResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateRecommendationDialog({
  recommendation,
  open,
  onOpenChange,
}: ActivateRecommendationDialogProps) {
  const { activateRecommendation, isPending } = useActivateRecommendation();
  const label = recommendation
    ? (recommendationDisplayName(recommendation) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!recommendation) return;
    activateRecommendation(
      { params: { path: { recommendationId: recommendation.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar recomendación</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la recomendación{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !recommendation}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Reactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
