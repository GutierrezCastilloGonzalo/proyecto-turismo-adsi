"use client";

import { Loader2Icon } from "lucide-react";
import { useId, useState } from "react";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useToursSearch } from "@/hooks/use-tours-search";

import { useCopyTourTariff } from "../../_hooks/use-tour-tariff";

type Props = {
  tourId: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function CopyTariffDialog({ tourId, open, onOpenChange }: Props) {
  const { copyAsync, isPending } = useCopyTourTariff(tourId);
  const tourSearch = useToursSearch({ enabled: open });

  const [sourceTourId, setSourceTourId] = useState<string | null>(null);
  const [adjustment, setAdjustment] = useState("0");
  const adjustmentId = useId();

  const parsedAdjustment = Number(adjustment);
  // -100% dejaría todo en cero; el backend lo rechaza, así que no se ofrece.
  const isAdjustmentValid =
    Number.isFinite(parsedAdjustment) && parsedAdjustment > -100;
  const canSubmit =
    Boolean(sourceTourId) && sourceTourId !== tourId && isAdjustmentValid;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Copiar tarifario</DialogTitle>
          <DialogDescription>
            Trae el precio base, los ejes con sus recargos y las variantes con
            sus tramos desde otro tour. Sólo funciona si este tour todavía no
            tiene tarifario.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4 py-2">
          <Field>
            <FieldLabel>Tour de origen</FieldLabel>
            <AsyncSearchPicker
              value={sourceTourId}
              onValueChange={(id) => setSourceTourId(id ?? null)}
              items={tourSearch.items}
              onSearchChange={tourSearch.onSearchChange}
              onLoadMore={() => void tourSearch.fetchNextPage()}
              hasNextPage={tourSearch.hasNextPage}
              isLoading={tourSearch.isLoading}
              isFetchingNextPage={tourSearch.isFetchingNextPage}
              selectedLabel={
                tourSearch.items.find((i) => i.id === sourceTourId)?.label
              }
              placeholder="Buscar tour…"
            />
            {sourceTourId === tourId ? (
              <p className="text-xs text-destructive">
                No se puede copiar un tarifario sobre sí mismo.
              </p>
            ) : null}
          </Field>

          <Field>
            <FieldLabel htmlFor={adjustmentId}>Ajuste (%)</FieldLabel>
            <Input
              id={adjustmentId}
              type="number"
              step="0.01"
              value={adjustment}
              onChange={(e) => setAdjustment(e.target.value)}
            />
            <p className="text-xs text-muted-foreground">
              Se aplica a todos los importes. Un extra negativo escala como
              negativo: −100 con +10% queda −110.
            </p>
            {!isAdjustmentValid ? (
              <p className="text-xs text-destructive">
                El ajuste tiene que ser mayor a −100%.
              </p>
            ) : null}
          </Field>
        </div>

        <div className="flex justify-end gap-2">
          <Button
            type="button"
            variant="ghost"
            onClick={() => onOpenChange(false)}
          >
            Cancelar
          </Button>
          <Button
            type="button"
            disabled={!canSubmit || isPending}
            onClick={async () => {
              if (!sourceTourId) return;
              await copyAsync({
                sourceTourId,
                percentageAdjustment: parsedAdjustment,
              });
              onOpenChange(false);
              setSourceTourId(null);
              setAdjustment("0");
            }}
          >
            {isPending ? <Loader2Icon className="size-4 animate-spin" /> : null}
            Copiar
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
