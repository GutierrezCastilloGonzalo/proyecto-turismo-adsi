"use client";

import { cn } from "@/lib/utils";

import { type TagResponse, tagDisplayName } from "../_types/tag";

type TagNameProps = {
  tag: Pick<TagResponse, "name">;
  className?: string;
};

/**
 * Sin traducción al español no hay nombre que mostrar. Se marca como estado en vez
 * de renderizar vacío, que se confundiría con un dato en blanco.
 */
export function TagName({ tag, className }: TagNameProps) {
  const name = tagDisplayName(tag);

  if (!name) {
    return (
      <span
        className={cn("text-muted-foreground italic", className)}
        title="Esta palabra clave no tiene nombre en español. Cárgalo editándolo."
      >
        Sin nombre
      </span>
    );
  }

  return <span className={className}>{name}</span>;
}
