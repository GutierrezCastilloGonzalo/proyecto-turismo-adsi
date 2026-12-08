import type { RowData } from "@tanstack/react-table";

declare module "@tanstack/react-table" {
  // biome-ignore lint/correctness/noUnusedVariables: estoy declarando un modulo
  interface ColumnMeta<TData extends RowData, TValue> {
    title: string;
    /** Oculta la columna bajo `md` (768px). El usuario puede volver a mostrarla. */
    hideBelowMd?: boolean;
  }
}
