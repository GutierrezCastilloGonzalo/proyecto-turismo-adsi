"use client";

import { cn } from "@/lib/utils";

import { type ServiceResponse, serviceDisplayName } from "../_types/service";

type ServiceNameProps = {
  service: Pick<ServiceResponse, "name">;
  className?: string;
};

/**
 * Sin traducción al español no hay nombre que mostrar. Se marca como estado en vez
 * de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function ServiceName({ service, className }: ServiceNameProps) {
  const name = serviceDisplayName(service);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Este servicio no tiene nombre en español. Cárgalo editándolo."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
