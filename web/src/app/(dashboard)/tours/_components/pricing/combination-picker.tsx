"use client";

import { Field, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { components } from "@/lib/api-types";

type Line = components["schemas"]["TourAttributeLineResponse"];

/**
 * Sólo los ejes que generan variante entran en la combinación. Los `Never` se
 * eligen al reservar y no cambian ni el precio ni la identidad de la variante,
 * así que pedirlos acá confundiría.
 */
export function variantGeneratingLines(lines: Line[]) {
  return lines
    .filter((line) => line.isActive && line.creationMode !== "Never")
    .sort((a, b) => Number(a.sortOrder) - Number(b.sortOrder));
}

/**
 * Ejes `Never`: se eligen al reservar, no cambian el precio ni la variante, y
 * son opcionales (un tour puede no pedir punto de recojo para todos).
 */
export function optionalLines(lines: Line[]) {
  return lines
    .filter((line) => line.isActive && line.creationMode === "Never")
    .sort((a, b) => Number(a.sortOrder) - Number(b.sortOrder));
}

type Props = {
  lines: Line[];
  /** Valor elegido por eje, indexado por id de la línea. */
  selection: Record<string, string>;
  onChange: (next: Record<string, string>) => void;
  disabled?: boolean;
};

export function CombinationPicker({
  lines,
  selection,
  onChange,
  disabled,
}: Props) {
  const relevant = variantGeneratingLines(lines);

  if (relevant.length === 0) {
    return (
      <p className="text-sm text-muted-foreground">
        Este tour no varía por ningún eje, así que tiene una sola combinación.
      </p>
    );
  }

  return (
    <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
      {relevant.map((line) => {
        const values = line.values.filter((value) => value.isActive);
        return (
          <Field key={line.id}>
            <FieldLabel>{line.attributeName ?? line.attributeCode}</FieldLabel>
            <Select
              items={values.map((value) => ({
                value: value.id,
                label: value.valueName ?? value.valueCode,
              }))}
              value={selection[line.id] ?? ""}
              disabled={disabled || values.length === 0}
              onValueChange={(value) =>
                onChange({
                  ...selection,
                  [line.id]: typeof value === "string" ? value : "",
                })
              }
            >
              <SelectTrigger>
                <SelectValue
                  placeholder={
                    values.length === 0 ? "Sin valores" : "Selecciona…"
                  }
                />
              </SelectTrigger>
              <SelectContent>
                {values.map((value) => (
                  <SelectItem key={value.id} value={value.id}>
                    {value.valueName ?? value.valueCode}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>
        );
      })}
    </div>
  );
}

/** La combinación sólo sirve si tiene un valor por cada eje que genera variante. */
export function isCombinationComplete(
  lines: Line[],
  selection: Record<string, string>,
) {
  const relevant = variantGeneratingLines(lines);
  return relevant.every((line) => Boolean(selection[line.id]));
}

export function selectedValueIds(
  lines: Line[],
  selection: Record<string, string>,
) {
  return variantGeneratingLines(lines)
    .map((line) => selection[line.id])
    .filter((id): id is string => Boolean(id));
}
