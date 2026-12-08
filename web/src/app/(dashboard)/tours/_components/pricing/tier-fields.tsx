"use client";

import { CheckIcon, Loader2Icon, PlusIcon, XIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

export type TierValues = {
  minPax: number;
  maxPax: number;
  pricePerPax: number;
};

type Props = {
  /** Ausente = alta. Presente = edición del precio por grupo. */
  defaultValues?: TierValues;
  isPending: boolean;
  /** Devolver `false` deja lo escrito en pantalla (por ejemplo, tras un 409). */
  onSubmit: (values: TierValues) => Promise<boolean | undefined>;
  onCancel?: () => void;
};

/**
 * Los tres campos de un precio por grupo, compartidos entre crear y editar:
 * duplicarlos llevaba a que la validación de rangos se arreglara en un lado y
 * no en el otro.
 */
export function TierFields({
  defaultValues,
  isPending,
  onSubmit,
  onCancel,
}: Props) {
  const isEdit = Boolean(defaultValues);
  const [minPax, setMinPax] = useState(
    defaultValues ? String(defaultValues.minPax) : "",
  );
  const [maxPax, setMaxPax] = useState(
    defaultValues ? String(defaultValues.maxPax) : "",
  );
  const [price, setPrice] = useState(
    defaultValues ? String(defaultValues.pricePerPax) : "",
  );

  const parsed: TierValues = {
    minPax: Number(minPax),
    maxPax: Number(maxPax),
    pricePerPax: Number(price),
  };

  // El solapamiento contra otros rangos lo valida el backend; acá sólo se
  // corta lo que ni siquiera es un rango.
  const isValid =
    Number.isInteger(parsed.minPax) &&
    Number.isInteger(parsed.maxPax) &&
    parsed.minPax > 0 &&
    parsed.maxPax >= parsed.minPax &&
    Number.isFinite(parsed.pricePerPax) &&
    parsed.pricePerPax >= 0;

  return (
    <div className="flex flex-wrap items-end gap-2">
      <label className="flex flex-col gap-1 text-xs text-muted-foreground">
        Desde (pax)
        <Input
          type="number"
          min={1}
          className="h-8 w-24"
          placeholder="3"
          value={minPax}
          onChange={(e) => setMinPax(e.target.value)}
        />
      </label>
      <label className="flex flex-col gap-1 text-xs text-muted-foreground">
        Hasta (pax)
        <Input
          type="number"
          min={1}
          className="h-8 w-24"
          placeholder="5"
          value={maxPax}
          onChange={(e) => setMaxPax(e.target.value)}
        />
      </label>
      <label className="flex flex-col gap-1 text-xs text-muted-foreground">
        Precio por pax
        <Input
          type="number"
          step="0.01"
          min={0}
          className="h-8 w-28"
          placeholder="180.00"
          value={price}
          onChange={(e) => setPrice(e.target.value)}
        />
      </label>
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={!isValid || isPending}
        onClick={async () => {
          const ok = await onSubmit(parsed);
          if (isEdit || ok === false) return;
          setMinPax("");
          setMaxPax("");
          setPrice("");
        }}
      >
        {isPending ? (
          <Loader2Icon className="size-4 animate-spin" />
        ) : isEdit ? (
          <CheckIcon className="size-4" />
        ) : (
          <PlusIcon className="size-4" />
        )}
        {isEdit ? "Guardar" : "Agregar precio por grupo"}
      </Button>
      {onCancel ? (
        <Button type="button" variant="ghost" size="sm" onClick={onCancel}>
          <XIcon className="size-4" />
          Cancelar
        </Button>
      ) : null}
    </div>
  );
}
