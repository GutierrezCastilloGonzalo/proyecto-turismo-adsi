"use client";

import { cn } from "@/lib/utils";

import {
  type DestinationResponse,
  destinationDisplayName,
} from "../_types/destination";

type DestinationNameProps = {
  destination: Pick<DestinationResponse, "name">;
  className?: string;
};

/**
 * Sin traducción al español no hay nombre que mostrar. Se marca como estado en vez
 * de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function DestinationName({
  destination,
  className,
}: DestinationNameProps) {
  const name = destinationDisplayName(destination);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Este destino no tiene nombre en español. Cárgalo editándolo."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
