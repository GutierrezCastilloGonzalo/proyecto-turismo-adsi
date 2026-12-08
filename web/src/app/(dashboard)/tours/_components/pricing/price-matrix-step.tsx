"use client";

import {
  ChevronDownIcon,
  PencilIcon,
  Trash2Icon,
  UsersIcon,
} from "lucide-react";
import { Fragment, useId, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { FetchErrorResponse } from "@/lib/api";
import { cn } from "@/lib/utils";

import type { useTourAttributeLines } from "../../_hooks/use-tour-attribute-lines";
import {
  useCreateTourVariant,
  useCreateVariantPriceTier,
  useDeleteVariantPriceTier,
  type useTourVariants,
  useUpdateVariantPriceTier,
} from "../../_hooks/use-tour-variants";
import { variantGeneratingLines } from "./combination-picker";
import { buildPriceMatrix, type PriceRow } from "./pricing-math";
import { TierFields } from "./tier-fields";

/** Por encima de esto la tabla deja de leerse de un vistazo: aparecen filtros. */
const FILTER_THRESHOLD = 48;

type Props = {
  tourId: string;
  canEdit: boolean;
  basePrice: number;
  currency: string;
  lines: ReturnType<typeof useTourAttributeLines>;
  variants: ReturnType<typeof useTourVariants>;
};

function money(amount: number | null, currency: string) {
  return amount === null ? "—" : `${amount.toFixed(2)} ${currency}`;
}

export function PriceMatrixStep({
  tourId,
  canEdit,
  basePrice,
  currency,
  lines,
  variants,
}: Props) {
  const paxId = useId();
  const [paxDraft, setPaxDraft] = useState("2");
  const [expanded, setExpanded] = useState<string | null>(null);
  const [filters, setFilters] = useState<Record<string, string>>({});

  if (lines.isLoading || variants.isLoading) {
    return <Skeleton className="h-40 rounded-xl" />;
  }

  const pax = Math.max(1, Math.floor(Number(paxDraft)) || 1);
  const lineRows = lines.data ?? [];
  const { rows, orphanVariants } = buildPriceMatrix({
    basePrice,
    lines: lineRows,
    variants: variants.data ?? [],
    pax,
  });

  const pricedLines = variantGeneratingLines(lineRows);
  const showFilters = rows.length > FILTER_THRESHOLD;
  const visible = showFilters
    ? rows.filter((row) =>
        pricedLines.every((line) => {
          const chosen = filters[line.id];
          return !chosen || row.valueIds.includes(chosen);
        }),
      )
    : rows;

  if (rows.length === 0) {
    return (
      <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
        Algún criterio todavía no tiene opciones. Sin eso no hay combinaciones
        que vender.
      </p>
    );
  }

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <label
          htmlFor={paxId}
          className="flex items-center gap-2 text-sm text-muted-foreground"
        >
          <UsersIcon className="size-4" />
          Calcular para
          <Input
            id={paxId}
            type="number"
            min={1}
            step={1}
            className="h-8 w-20 text-right tabular-nums"
            value={paxDraft}
            onChange={(e) => setPaxDraft(e.target.value)}
          />
          pasajeros
        </label>
        <p className="text-xs text-muted-foreground">
          {rows.length === 1 ? "1 combinación" : `${rows.length} combinaciones`}
        </p>
      </div>

      {showFilters ? (
        <div className="flex flex-wrap gap-2">
          {pricedLines.map((line) => {
            const values = line.values.filter((v) => v.isActive);
            return (
              <Field key={line.id} className="min-w-40">
                <FieldLabel className="text-xs">
                  {line.attributeName ?? line.attributeCode}
                </FieldLabel>
                <Select
                  items={[
                    { value: "", label: "Todas" },
                    ...values.map((v) => ({
                      value: v.id,
                      label: v.valueName ?? v.valueCode,
                    })),
                  ]}
                  value={filters[line.id] ?? ""}
                  onValueChange={(value) =>
                    setFilters((prev) => ({
                      ...prev,
                      [line.id]: typeof value === "string" ? value : "",
                    }))
                  }
                >
                  <SelectTrigger className="h-8">
                    <SelectValue placeholder="Todas" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="">Todas</SelectItem>
                    {values.map((v) => (
                      <SelectItem key={v.id} value={v.id}>
                        {v.valueName ?? v.valueCode}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </Field>
            );
          })}
        </div>
      ) : null}

      <div className="overflow-hidden rounded-xl border border-border/60 bg-background">
        <div className="overflow-x-auto">
          <Table>
            <TableHeader>
              <TableRow className="bg-muted/40 hover:bg-muted/40">
                <TableHead>Combinación</TableHead>
                <TableHead className="text-right">Precio por pax</TableHead>
                <TableHead className="text-right">Con {pax} pax</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead className="w-10" />
              </TableRow>
            </TableHeader>
            <TableBody>
              {visible.map((row) => {
                const isOpen = expanded === row.key;
                const negative = row.pricePerPax === null;
                const tierCount = row.variant
                  ? row.variant.tiers.filter((t) => t.isActive).length
                  : 0;
                return (
                  <Fragment key={row.key}>
                    <TableRow
                      className={cn(
                        "cursor-pointer",
                        isOpen && "bg-muted/30 hover:bg-muted/30",
                      )}
                      onClick={() => setExpanded(isOpen ? null : row.key)}
                    >
                      <TableCell className="font-medium">
                        {row.label || "Precio único"}
                        {tierCount > 0 ? (
                          <span className="ml-2 text-xs font-normal text-muted-foreground">
                            {tierCount === 1
                              ? "1 precio por grupo"
                              : `${tierCount} precios por grupo`}
                          </span>
                        ) : null}
                        {negative ? (
                          <span className="ml-2 text-xs font-normal text-destructive">
                            Los ajustes dejan el precio en negativo
                          </span>
                        ) : null}
                      </TableCell>
                      <TableCell
                        className={cn(
                          "text-right font-mono tabular-nums",
                          negative && "text-destructive",
                        )}
                      >
                        {money(row.pricePerPax, currency)}
                      </TableCell>
                      <TableCell className="text-right font-mono tabular-nums">
                        {row.tier ? (
                          <span className="inline-flex items-center gap-2">
                            <Badge variant="default">por grupo</Badge>
                            {money(row.effectivePricePerPax, currency)}
                          </span>
                        ) : (
                          money(row.effectivePricePerPax, currency)
                        )}
                      </TableCell>
                      <TableCell className="text-right font-mono font-semibold tabular-nums">
                        {money(row.total, currency)}
                      </TableCell>
                      <TableCell className="text-right">
                        <ChevronDownIcon
                          className={cn(
                            "inline size-4 text-muted-foreground transition-transform",
                            isOpen && "rotate-180",
                          )}
                        />
                      </TableCell>
                    </TableRow>
                    {isOpen ? (
                      <TableRow className="bg-muted/20 hover:bg-muted/20">
                        <TableCell colSpan={5} className="px-4 py-3">
                          <GroupPricingPanel
                            tourId={tourId}
                            row={row}
                            canEdit={canEdit}
                            currency={currency}
                          />
                        </TableCell>
                      </TableRow>
                    ) : null}
                  </Fragment>
                );
              })}
            </TableBody>
          </Table>
        </div>
      </div>

      {orphanVariants > 0 ? (
        <p className="text-xs text-muted-foreground">
          {orphanVariants === 1
            ? "1 combinación antigua (de criterios u opciones ya quitados) no se muestra."
            : `${orphanVariants} combinaciones antiguas (de criterios u opciones ya quitados) no se muestran.`}
        </p>
      ) : null}
    </div>
  );
}

type PanelProps = {
  tourId: string;
  row: PriceRow;
  canEdit: boolean;
  currency: string;
};

/**
 * Precios por tamaño de grupo de una combinación. Si la combinación todavía
 * no existe como variante, el primer precio la crea de paso: para quien carga
 * el tour es un solo gesto.
 */
function GroupPricingPanel({ tourId, row, canEdit, currency }: PanelProps) {
  const { createAsync: createVariant, isPending: isCreatingVariant } =
    useCreateTourVariant(tourId);
  const { createAsync: createTier, isPending: isAddingTier } =
    useCreateVariantPriceTier(tourId);
  const { updateAsync, isPending: isUpdating } =
    useUpdateVariantPriceTier(tourId);
  const { deleteAsync } = useDeleteVariantPriceTier(tourId);

  const [editingTierId, setEditingTierId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const tiers = row.variant
    ? row.variant.tiers.filter((tier) => tier.isActive)
    : [];

  /** Devuelve false si falló, para que TierFields no limpie lo escrito. */
  async function withError(action: () => Promise<unknown>) {
    setError(null);
    try {
      await action();
      return true;
    } catch (err) {
      setError(
        (err as FetchErrorResponse)?.message ||
          "No se pudo guardar el precio por grupo",
      );
      return false;
    }
  }

  return (
    <div className="space-y-3">
      <div>
        <p className="text-sm font-medium">Precios por tamaño de grupo</p>
        <p className="text-xs text-muted-foreground">
          Cuando la cantidad de pasajeros cae en un rango, se cobra ese precio
          en lugar de {money(row.pricePerPax, currency)}.
        </p>
      </div>

      {tiers.length === 0 ? (
        <p className="text-xs text-muted-foreground">
          Sin precios por grupo: siempre se cobra el precio por pax.
        </p>
      ) : (
        <ul className="flex flex-wrap gap-2">
          {tiers.map((tier) =>
            editingTierId === tier.id ? (
              <li
                key={tier.id}
                className="rounded-lg border border-border/60 bg-card px-2 py-1.5"
              >
                <TierFields
                  defaultValues={{
                    minPax: Number(tier.minPax),
                    maxPax: Number(tier.maxPax),
                    pricePerPax: Number(tier.pricePerPax),
                  }}
                  isPending={isUpdating}
                  onSubmit={async (values) => {
                    const variantId = row.variant?.id;
                    if (!variantId) return false;
                    const ok = await withError(() =>
                      updateAsync(variantId, tier.id, values),
                    );
                    if (ok) setEditingTierId(null);
                    return ok;
                  }}
                  onCancel={() => setEditingTierId(null)}
                />
              </li>
            ) : (
              <li
                key={tier.id}
                className="flex items-center gap-2 rounded-lg border border-border/60 bg-card px-2.5 py-1.5 text-sm"
              >
                <span className="font-mono tabular-nums">
                  {Number(tier.minPax)}–{Number(tier.maxPax)} pax
                </span>
                <span className="text-muted-foreground">→</span>
                <strong className="font-mono tabular-nums">
                  {money(Number(tier.pricePerPax), currency)}
                </strong>
                <span className="text-xs text-muted-foreground">por pax</span>
                {canEdit ? (
                  <>
                    <Button
                      type="button"
                      variant="ghost"
                      size="xs"
                      onClick={() => setEditingTierId(tier.id)}
                      title="Editar"
                    >
                      <PencilIcon className="size-3.5" />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="xs"
                      onClick={() => {
                        if (!row.variant) return;
                        void deleteAsync(row.variant.id, tier.id);
                      }}
                      title="Eliminar"
                    >
                      <Trash2Icon className="size-3.5" />
                    </Button>
                  </>
                ) : null}
              </li>
            ),
          )}
        </ul>
      )}

      {canEdit && row.pricePerPax !== null ? (
        <TierFields
          isPending={isCreatingVariant || isAddingTier}
          onSubmit={(values) =>
            withError(async () => {
              const variantId =
                row.variant?.id ?? (await createVariant(row.valueIds)).id;
              await createTier(variantId, values);
            })
          }
        />
      ) : null}

      {error ? <p className="text-xs text-destructive">{error}</p> : null}
    </div>
  );
}
