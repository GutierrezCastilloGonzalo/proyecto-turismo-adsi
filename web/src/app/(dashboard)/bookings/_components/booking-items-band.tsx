"use client";

import {
  AlertTriangleIcon,
  ChevronDownIcon,
  PencilIcon,
  PlusIcon,
  RefreshCwIcon,
  Settings2Icon,
  Trash2Icon,
} from "lucide-react";
import { Fragment, useEffect, useMemo, useState } from "react";

import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Switch } from "@/components/ui/switch";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useAuthorization } from "@/hooks/use-authorization";
import { formatRateLine } from "@/lib/exchange-rate-display";
import type { RateSyncPair } from "../../tours/_components/pricing/rate-sync-dialog";
import { bookingItemPermissions } from "../_constants/booking-permissions";
import {
  useDeleteBookingItem,
  useRemoveBookingItemCosts,
} from "../_hooks/use-booking-items";
import {
  type BookingItineraryCostResponse,
  type BookingItineraryResponse,
  useBookingItineraries,
} from "../_hooks/use-booking-itineraries";
import type { BookingItemResponse } from "../_types/booking";
import { type BookedTour, BookingItemDialog } from "./booking-item-dialog";
import { BookingItemSnapshotDialog } from "./booking-item-snapshot-dialog";
import { BookingRateSyncAllDialog } from "./booking-rate-sync-all-dialog";

type Props = {
  bookingId: string;
  mainCurrency: string;
  paxCount: number;
  items: BookingItemResponse[];
  totalAmount: number | string;
  canEdit: boolean;
};

const COLUMNS_STORAGE_KEY = "booking-items-columns-v1";

type ItemColumn = { id: string; label: string };

function useItemColumns(mainCurrency: string) {
  const columns: ItemColumn[] = useMemo(
    () => [
      { id: "cant", label: "Cant." },
      { id: "pax", label: "Monto x pax" },
      { id: "grupo", label: "Monto x grupo" },
      { id: "conv", label: `Monto (${mainCurrency})` },
      { id: "subtotal", label: "Subtotal" },
    ],
    [mainCurrency],
  );
  const [hidden, setHidden] = useState<Record<string, boolean>>(() => {
    try {
      const saved = JSON.parse(
        sessionStorage.getItem(COLUMNS_STORAGE_KEY) ?? "{}",
      );
      return { grupo: true, ...saved };
    } catch {
      return { grupo: true };
    }
  });
  const toggle = (id: string) =>
    setHidden((prev) => {
      const next = { ...prev, [id]: !prev[id] };
      try {
        sessionStorage.setItem(COLUMNS_STORAGE_KEY, JSON.stringify(next));
      } catch {
        /* sin persistencia */
      }
      return next;
    });
  return { columns, hidden, toggle };
}

type TourGroup = {
  tourId: string;
  tourName: string;
  sortOrder: number;
  items: BookingItemResponse[];
  pax: number;
  subtotal: number;
};

/** Líneas agrupadas por tour en el orden del paquete. */
function groupByTour(items: BookingItemResponse[]): TourGroup[] {
  const groups = new Map<string, TourGroup>();
  for (const item of items) {
    let group = groups.get(item.tourId);
    if (!group) {
      group = {
        tourId: item.tourId,
        tourName: item.tourName,
        sortOrder: Number(item.sortOrder),
        items: [],
        pax: 0,
        subtotal: 0,
      };
      groups.set(item.tourId, group);
    }
    group.items.push(item);
    group.subtotal += Number(item.subtotal);
    group.pax += Number(item.quantity);
  }
  return [...groups.values()].sort((a, b) => a.sortOrder - b.sortOrder);
}

/** Incluidos agrupados por día para el detalle de cada línea; sin día van al final. */
type DayCost = BookingItineraryCostResponse & {
  dayNumber?: number | string | null;
};

function groupCostsByDay(costs: DayCost[]) {
  const groups = new Map<
    string,
    { key: string; label: string; costs: DayCost[] }
  >();
  for (const c of costs) {
    const key =
      c.dayNumber != null && c.dayNumber !== "" ? String(c.dayNumber) : "";
    let g = groups.get(key);
    if (!g) {
      g = {
        key: key === "" ? "sin-dia" : `dia-${key}`,
        label: key === "" ? "Sin día asignado" : `Día ${key}`,
        costs: [],
      };
      groups.set(key, g);
    }
    g.costs.push(c);
  }
  return [...groups.entries()]
    .sort(([a], [b]) => (a === "" ? 1 : b === "" ? -1 : Number(a) - Number(b)))
    .map(([, g]) => g);
}

/** Color pseudo-aleatorio pero estable por valor, para los badges de variante. */
const BADGE_COLORS = [
  { bg: "rgba(59,130,246,0.15)", fg: "#2563eb" },
  { bg: "rgba(16,185,129,0.15)", fg: "#047857" },
  { bg: "rgba(245,158,11,0.15)", fg: "#b45309" },
  { bg: "rgba(139,92,246,0.15)", fg: "#6d28d9" },
  { bg: "rgba(236,72,153,0.15)", fg: "#be185d" },
  { bg: "rgba(14,165,183,0.15)", fg: "#0e7490" },
  { bg: "rgba(249,115,22,0.15)", fg: "#c2410c" },
  { bg: "rgba(101,163,13,0.15)", fg: "#4d7c0f" },
];

function badgeColor(value: string) {
  let h = 0;
  for (let i = 0; i < value.length; i++)
    h = (h * 31 + value.charCodeAt(i)) >>> 0;
  return BADGE_COLORS[h % BADGE_COLORS.length];
}

function formatRateDate(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", { dateStyle: "short" }).format(
      new Date(`${value}T00:00:00`),
    );
  } catch {
    return value;
  }
}

export function BookingItemsBand({
  bookingId,
  mainCurrency,
  paxCount,
  items,
  totalAmount,
  canEdit,
}: Props) {
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    bookingItemPermissions.create.resource,
    bookingItemPermissions.create.action,
  );
  const canDelete = canAccessPermission(
    bookingItemPermissions.delete.resource,
    bookingItemPermissions.delete.action,
  );
  const canUpdate = canAccessPermission(
    bookingItemPermissions.update.resource,
    bookingItemPermissions.update.action,
  );

  const { deleteItemAsync } = useDeleteBookingItem(bookingId);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [toRemove, setToRemove] = useState<BookingItemResponse | null>(null);
  const [snapshotItem, setSnapshotItem] = useState<BookingItemResponse | null>(
    null,
  );
  const [syncPairs, setSyncPairs] = useState<RateSyncPair[] | null>(null);

  // Quitar un tour se lleva sus días del itinerario; si el asesor los editó,
  // conviene decirlo antes. Misma query que la pestaña Itinerario.
  const itineraries = useBookingItineraries(bookingId, true);
  const missingRatePairs = useMemo<RateSyncPair[]>(() => {
    const seen = new Set<string>();
    const pairs: RateSyncPair[] = [];
    for (const day of itineraries.data ?? []) {
      for (const cost of day.costs ?? []) {
        if (
          cost.unitPrice != null &&
          cost.convertedAmount == null &&
          cost.currencyCode &&
          cost.currencyCode.toUpperCase() !== mainCurrency.toUpperCase()
        ) {
          const from = cost.currencyCode.toUpperCase();
          if (!seen.has(from)) {
            seen.add(from);
            pairs.push({ from, to: mainCurrency.toUpperCase() });
          }
        }
      }
    }
    return pairs;
  }, [itineraries.data, mainCurrency]);
  const editedDaysOf = (itemId: string) =>
    (itineraries.data ?? []).filter(
      (d) => d.bookingItemId === itemId && d.isEdited,
    ).length;

  const showAdd = canEdit && canCreate;
  const showRemove = canEdit && canDelete;
  const showSnapshot = canEdit && canUpdate;
  const { columns, hidden, toggle } = useItemColumns(mainCurrency);
  const [recalculate, setRecalculate] = useState(true);

  const groups = useMemo(() => groupByTour(items), [items]);
  const bookedTours = useMemo<BookedTour[]>(
    () =>
      groups
        .filter((g) => g.items.some((i) => i.tourVariantId))
        .map((g) => ({
          id: g.tourId,
          name: g.tourName,
          totalQuantity: g.items.reduce((n, i) => n + Number(i.quantity), 0),
        })),
    [groups],
  );

  return (
    <FormLayout>
      <FormBand
        title="Tours del paquete"
        description="Cada tour con sus pasajeros, con el monto ya convertido a la moneda principal y el tipo de cambio que se usó."
        help="booking.items-band"
      >
        <div className="space-y-4">
          <div className="flex items-center justify-between">
            <p className="text-xs text-muted-foreground">
              {groups.length} tour{groups.length === 1 ? "" : "s"} ·{" "}
              {items.length} línea{items.length === 1 ? "" : "s"}.
            </p>
            <div className="flex flex-wrap items-center gap-2">
              {missingRatePairs.length > 0 ? (
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  className="border-amber-500/40 bg-amber-500/10 text-amber-700 hover:bg-amber-500/20 dark:text-amber-300"
                  onClick={() => setSyncPairs(missingRatePairs)}
                >
                  <RefreshCwIcon className="size-3.5" />
                  Sincronizar {missingRatePairs.length} tipo
                  {missingRatePairs.length === 1 ? "" : "s"} de cambio
                </Button>
              ) : null}
              {showRemove ? (
                <label className="flex cursor-pointer items-center gap-1.5 text-xs text-muted-foreground">
                  <Switch
                    size="sm"
                    checked={recalculate}
                    onCheckedChange={setRecalculate}
                  />
                  Recalcular al retirar
                </label>
              ) : null}
              <DropdownMenu>
                <DropdownMenuTrigger
                  render={
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      title="Columnas"
                      aria-label="Columnas"
                    >
                      <Settings2Icon className="size-4" />
                    </Button>
                  }
                />
                <DropdownMenuContent align="end" className="w-[180px]">
                  <DropdownMenuGroup>
                    <DropdownMenuLabel>Columnas</DropdownMenuLabel>
                  </DropdownMenuGroup>
                  <DropdownMenuSeparator />
                  <DropdownMenuGroup>
                    {columns.map((c) => (
                      <DropdownMenuCheckboxItem
                        key={c.id}
                        checked={!hidden[c.id]}
                        onCheckedChange={() => toggle(c.id)}
                      >
                        {c.label}
                      </DropdownMenuCheckboxItem>
                    ))}
                  </DropdownMenuGroup>
                </DropdownMenuContent>
              </DropdownMenu>
              {showAdd ? (
                <Button
                  type="button"
                  size="sm"
                  onClick={() => setDialogOpen(true)}
                >
                  <PlusIcon className="size-4 mr-1" />
                  Agregar línea
                </Button>
              ) : null}
            </div>
          </div>

          {rateSummary(items, mainCurrency).map((r) => (
            <p
              key={r.key}
              className="font-mono text-[11px] text-muted-foreground tabular-nums"
            >
              {r.line}
            </p>
          ))}

          {items.length === 0 ? (
            <div className="rounded-xl border border-dashed border-border/70 p-8 text-center text-sm text-muted-foreground">
              Todavía no hay tours en este paquete.
            </div>
          ) : (
            <div className="rounded-xl border border-border/60 overflow-hidden bg-background">
              <Table>
                <TableHeader>
                  <TableRow className="bg-muted/40 hover:bg-muted/40">
                    <TableHead>Concepto</TableHead>
                    {!hidden.cant ? (
                      <TableHead className="text-center">Cant.</TableHead>
                    ) : null}
                    {!hidden.pax ? (
                      <TableHead className="text-right">Monto x pax</TableHead>
                    ) : null}
                    {!hidden.grupo ? (
                      <TableHead className="text-right">
                        Monto x grupo
                      </TableHead>
                    ) : null}
                    {!hidden.conv ? (
                      <TableHead className="text-right">
                        Monto ({mainCurrency})
                      </TableHead>
                    ) : null}
                    {!hidden.subtotal ? (
                      <TableHead className="text-right">Subtotal</TableHead>
                    ) : null}
                    {showRemove || showSnapshot ? (
                      <TableHead className="text-right">Acciones</TableHead>
                    ) : null}
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {groups.map((group) => (
                    <GroupRows
                      key={group.tourId}
                      group={group}
                      mainCurrency={mainCurrency}
                      bookingId={bookingId}
                      days={itineraries.data ?? []}
                      hidden={hidden}
                      recalculate={recalculate}
                      showRemove={showRemove}
                      showSnapshot={showSnapshot}
                      onSnapshot={(id) => {
                        const item = items.find((i) => i.id === id);
                        if (item) setSnapshotItem(item);
                      }}
                      onRemove={(id) => {
                        const item = items.find((i) => i.id === id);
                        if (item?.tourVariantId) setToRemove(item);
                        else void deleteItemAsync(id);
                      }}
                      onSyncMissingRates={(pairs) => setSyncPairs(pairs)}
                    />
                  ))}
                </TableBody>
              </Table>
            </div>
          )}

          <div className="flex items-center justify-end gap-4 pt-2">
            <span className="text-sm text-muted-foreground">Total</span>
            <span className="text-xl font-semibold">
              {Number(totalAmount).toFixed(2)} {mainCurrency}
            </span>
          </div>
        </div>

        <ConfirmDialog
          open={toRemove !== null}
          onOpenChange={(open) => {
            if (!open) setToRemove(null);
          }}
          title="¿Quitar este tour del paquete?"
          description={
            toRemove
              ? `Se quita «${toRemove.tourName}» con sus días del itinerario${
                  editedDaysOf(toRemove.id) > 0
                    ? ` — ${editedDaysOf(toRemove.id)} de ellos editado${
                        editedDaysOf(toRemove.id) === 1 ? "" : "s"
                      } a mano, que se perderán`
                    : ""
                }.`
              : ""
          }
          confirmLabel="Quitar tour"
          cancelLabel="Conservar"
          destructive
          onConfirm={() => {
            const target = toRemove;
            setToRemove(null);
            if (target) void deleteItemAsync(target.id);
          }}
        />

        <BookingItemDialog
          bookingId={bookingId}
          bookedTours={bookedTours}
          mainCurrency={mainCurrency}
          paxCount={paxCount}
          open={dialogOpen}
          onOpenChange={setDialogOpen}
        />

        <BookingItemSnapshotDialog
          bookingId={bookingId}
          item={snapshotItem}
          days={itineraries.data ?? []}
          open={snapshotItem !== null}
          onOpenChange={(open) => {
            if (!open) setSnapshotItem(null);
          }}
        />

        <BookingRateSyncAllDialog
          bookingId={bookingId}
          pairs={syncPairs}
          onOpenChange={(open) => {
            if (!open) setSyncPairs(null);
          }}
          onSynced={() => {
            void itineraries.refetch();
          }}
        />
      </FormBand>
    </FormLayout>
  );
}

/** Contenido conceptual de una línea: badges de variante + avisos. Se usa en la
 * fila de la línea y en la fila fusionada de tours de una sola línea. */
function ItemConcept({ item }: { item: BookingItemResponse }) {
  const tariffComponents = useMemo(() => {
    if (!item.priceBreakdown) return [];
    return item.priceBreakdown.components.filter(
      (c) =>
        c.label !== "Costos operativos por pax (estimado)" &&
        c.label !== "Margen comercial por pax (estimado)" &&
        c.label !== "Diferencia bruta por pax (venta - costos)" &&
        !c.label.startsWith("Costos en otra moneda"),
    );
  }, [item.priceBreakdown]);

  const operationalCost = useMemo(() => {
    return item.priceBreakdown?.components.find(
      (c) => c.label === "Costos operativos por pax (estimado)",
    );
  }, [item.priceBreakdown]);

  const commercialMargin = useMemo(() => {
    return item.priceBreakdown?.components.find(
      (c) =>
        c.label === "Diferencia bruta por pax (venta - costos)" ||
        c.label === "Margen comercial por pax (estimado)",
    );
  }, [item.priceBreakdown]);

  const unconvertedWarning = useMemo(() => {
    return item.priceBreakdown?.components.find((c) =>
      c.label.startsWith("Costos en otra moneda"),
    );
  }, [item.priceBreakdown]);

  return (
    <>
      <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5">
        {/* Etiquetas congeladas al vender: siguen explicando la línea
          aunque después se renombre o archive el valor. Cada valor de
          la combinación va como badge. */}
        {item.variantLabel ? (
          <span className="inline-flex flex-wrap items-center gap-1">
            {item.variantLabel
              .split(" · ")
              .filter((v) => v !== "Precio base")
              .map((v) => {
                const c = badgeColor(v);
                return (
                  <Badge
                    key={v}
                    variant="secondary"
                    style={{ backgroundColor: c.bg, color: c.fg }}
                  >
                    {v}
                  </Badge>
                );
              })}
          </span>
        ) : null}
        {item.isCustomized ? (
          <span
            className="inline-block px-1.5 py-0.5 rounded text-[10px] font-semibold bg-violet-500/15 text-violet-700 dark:text-violet-400"
            title={
              item.customizationNotes ??
              "Snapshot editado sin tocar el tour base"
            }
          >
            Modificado
          </span>
        ) : null}
      </div>
      {item.warnings.length > 0 ? (
        <div className="mt-1 space-y-1">
          {item.warnings.map((w) => (
            <div
              key={w.code}
              className="rounded border border-amber-500/40 bg-amber-500/10 px-1.5 py-0.5 text-[11px] text-amber-700 dark:text-amber-400"
            >
              {w.detail}
            </div>
          ))}
        </div>
      ) : null}
      {item.optionalValues.length > 0 ? (
        <div className="text-xs text-muted-foreground">
          {item.optionalValues.join(" · ")}
        </div>
      ) : null}
      {item.missingTranslations.length > 0 ? (
        <div className="mt-1 rounded border border-amber-500/40 bg-amber-500/10 px-1.5 py-0.5 text-[11px] text-amber-700 dark:text-amber-400">
          Sin traducir al {item.missingTranslations[0]?.locale}:{" "}
          {item.missingTranslations.length} texto
          {item.missingTranslations.length === 1 ? "" : "s"} (se muestra en
          español).
        </div>
      ) : null}
      {item.priceBreakdown ? (
        <details className="mt-1 text-[11px] text-muted-foreground group">
          <summary className="cursor-pointer font-medium text-brand-primary hover:underline">
            ¿Cómo se calculó este precio? ({Number(item.unitAmount).toFixed(2)}{" "}
            {item.priceBreakdown.currency} x pax)
          </summary>
          <div className="mt-1.5 max-w-sm rounded-lg border border-border/80 bg-card/90 p-2.5 text-xs shadow-xs space-y-2">
            <div>
              <span className="font-semibold text-foreground text-[11px]">
                Composición comercial de la venta:
              </span>
              <ul className="mt-1 space-y-0.5">
                {tariffComponents.map((c) => (
                  <li
                    key={c.label}
                    className="flex justify-between gap-4 tabular-nums text-muted-foreground"
                  >
                    <span>{c.label}</span>
                    <span className="font-medium text-foreground">
                      {Number(c.amountPerPax) >= 0
                        ? `+${Number(c.amountPerPax).toFixed(2)}`
                        : Number(c.amountPerPax).toFixed(2)}{" "}
                      {item.priceBreakdown?.currency}
                    </span>
                  </li>
                ))}
                <li className="flex justify-between gap-4 pt-1 border-t border-border/60 font-semibold text-foreground">
                  <span>Precio de venta final x pax</span>
                  <span>
                    {Number(item.priceBreakdown.totalPerPax).toFixed(2)}{" "}
                    {item.priceBreakdown.currency}
                  </span>
                </li>
              </ul>
            </div>
            {operationalCost || unconvertedWarning ? (
              <div className="pt-2 border-t border-dashed border-border/70 space-y-1">
                <span className="font-semibold text-foreground text-[11px]">
                  Comparativa operativa por pax:
                </span>
                {operationalCost ? (
                  <div className="flex items-center justify-between gap-2 text-muted-foreground">
                    <span>Costo operativo proveedores:</span>
                    <span className="font-mono tabular-nums text-foreground">
                      {Number(operationalCost.amountPerPax).toFixed(2)}{" "}
                      {item.priceBreakdown.currency}
                    </span>
                  </div>
                ) : null}
                {unconvertedWarning ? (
                  <p className="text-[11px] text-amber-700 dark:text-amber-400">
                    {unconvertedWarning.label}. Sincroniza los tipos de cambio
                    para ver la diferencia bruta real.
                  </p>
                ) : commercialMargin ? (
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-muted-foreground">
                      Diferencia bruta (venta − costos):
                    </span>
                    <span className="font-mono font-semibold text-foreground tabular-nums">
                      {Number(commercialMargin.amountPerPax) >= 0 ? "+" : ""}
                      {Number(commercialMargin.amountPerPax).toFixed(2)}{" "}
                      {item.priceBreakdown.currency}
                    </span>
                  </div>
                ) : null}
              </div>
            ) : null}
          </div>
        </details>
      ) : null}
    </>
  );
}

/** Celdas numéricas de una línea, respetando columnas ocultas. */
function ItemNumbers({
  item,
  mainCurrency,
  hidden,
}: {
  item: BookingItemResponse;
  mainCurrency: string;
  hidden: Record<string, boolean>;
}) {
  return (
    <>
      {!hidden.cant ? (
        <TableCell className="text-center text-muted-foreground">
          {item.quantity}
        </TableCell>
      ) : null}
      {!hidden.pax ? (
        <TableCell className="text-right">
          {Number(item.unitAmount).toFixed(2)} {mainCurrency}
        </TableCell>
      ) : null}
      {!hidden.grupo ? <TableCell /> : null}
      {!hidden.conv ? <TableCell /> : null}
      {!hidden.subtotal ? (
        <TableCell className="text-right font-semibold">
          {Number(item.subtotal).toFixed(2)} {mainCurrency}
        </TableCell>
      ) : null}
    </>
  );
}

/** Acciones de una línea (snapshot + quitar). */
function ItemActions({
  itemId,
  showRemove,
  showSnapshot,
  onSnapshot,
  onRemove,
}: {
  itemId: string;
  showRemove: boolean;
  showSnapshot: boolean;
  onSnapshot: (id: string) => void;
  onRemove: (id: string) => void;
}) {
  if (!showRemove && !showSnapshot) return null;
  return (
    <TableCell className="text-right">
      <span className="inline-flex gap-1">
        {showSnapshot ? (
          <Button
            type="button"
            variant="ghost"
            size="icon-xs"
            onClick={() => onSnapshot(itemId)}
            title="Editar snapshot"
          >
            <PencilIcon className="size-3.5 text-muted-foreground hover:text-foreground" />
          </Button>
        ) : null}
        {showRemove ? (
          <Button
            type="button"
            variant="ghost"
            size="icon-xs"
            onClick={() => onRemove(itemId)}
            title="Quitar línea"
          >
            <Trash2Icon className="size-3.5 text-destructive/80 hover:text-destructive" />
          </Button>
        ) : null}
      </span>
    </TableCell>
  );
}

/** Conversiones congeladas distintas en las líneas, agrupadas para el resumen. */
function rateSummary(
  items: BookingItemResponse[],
  mainCurrency: string,
): { key: string; line: string }[] {
  const groups = new Map<
    string,
    { amounts: string[]; sample: BookingItemResponse }
  >();
  for (const i of items) {
    if (!i.exchangeRateUsed) continue;
    const key = `${i.originalCurrency}|${i.exchangeRateUsed}|${i.rateDate ?? ""}`;
    let g = groups.get(key);
    if (!g) {
      g = { amounts: [], sample: i };
      groups.set(key, g);
    }
    g.amounts.push(Number(i.originalAmount).toFixed(2));
  }
  return [...groups.entries()].map(([key, g]) => ({
    key,
    line: `${formatRateLine(
      g.sample.originalCurrency,
      mainCurrency,
      Number(g.sample.exchangeRateUsed),
    )}${g.sample.rateDate ? ` · ${formatRateDate(g.sample.rateDate)}` : ""} (de ${g.amounts.join(" y ")} ${g.sample.originalCurrency})`,
  }));
}

function GroupRows({
  group,
  mainCurrency,
  bookingId,
  days,
  hidden,
  recalculate,
  showRemove,
  showSnapshot,
  onSnapshot,
  onRemove,
  onSyncMissingRates,
}: {
  group: TourGroup;
  mainCurrency: string;
  bookingId: string;
  days: BookingItineraryResponse[];
  hidden: Record<string, boolean>;
  recalculate: boolean;
  showRemove: boolean;
  showSnapshot: boolean;
  onSnapshot: (id: string) => void;
  onRemove: (id: string) => void;
  onSyncMissingRates: (pairs: RateSyncPair[]) => void;
}) {
  const colSpan =
    1 +
    ["cant", "pax", "grupo", "conv", "subtotal"].filter((id) => !hidden[id])
      .length +
    (showRemove || showSnapshot ? 1 : 0);
  const [expanded, setExpanded] = useState(
    group.items.some((i) => i.isCustomized),
  );
  const [toRemoveService, setToRemoveService] = useState<{
    itemId: string;
    id: string;
    name: string;
    costIds: string[];
  } | null>(null);
  const { removeCostsAsync } = useRemoveBookingItemCosts(bookingId);

  useEffect(() => {
    setExpanded(group.items.some((i) => i.isCustomized));
  }, [group.tourId, group.items]);

  const tourItemIds = useMemo(
    () => new Set(group.items.map((i) => i.id)),
    [group.items],
  );
  const tourCosts = useMemo(
    () =>
      days
        .filter(
          (d) => d.bookingItemId != null && tourItemIds.has(d.bookingItemId),
        )
        .flatMap((d) =>
          (d.costs ?? []).map((c) => ({
            ...c,
            dayNumber: d.dayNumber,
            ownerItemId: d.bookingItemId ?? group.items[0]?.id ?? "",
          })),
        )
        .sort((a, b) => Number(a.dayNumber) - Number(b.dayNumber)),
    [days, tourItemIds, group.items],
  );
  const includedCount = tourCosts.length;
  const ownerItemId = tourCosts[0]?.ownerItemId ?? group.items[0]?.id ?? "";

  const singleItem = group.items.length === 1 ? group.items[0] : undefined;

  return (
    <>
      {singleItem ? (
        <TableRow>
          <TableCell>
            <div>
              {includedCount > 0 ? (
                <button
                  type="button"
                  className="flex cursor-pointer items-center gap-1.5"
                  onClick={() => setExpanded((v) => !v)}
                  title={expanded ? "Ocultar incluidos" : "Ver incluidos"}
                >
                  <ChevronDownIcon
                    className={`size-4 text-muted-foreground transition-transform ${expanded ? "" : "-rotate-90"}`}
                  />
                  <span className="font-heading text-base font-semibold text-brand-ink">
                    {group.tourName}
                  </span>
                  <span className="text-[11px] text-muted-foreground">
                    {includedCount} incluido{includedCount === 1 ? "" : "s"}
                  </span>
                </button>
              ) : (
                <span className="font-heading text-base font-semibold text-brand-ink">
                  {group.tourName}
                </span>
              )}
            </div>
            <div className="mt-1 pl-6">
              <ItemConcept item={singleItem} />
            </div>
          </TableCell>
          <ItemNumbers
            item={singleItem}
            mainCurrency={mainCurrency}
            hidden={hidden}
          />
          <ItemActions
            itemId={singleItem.id}
            showRemove={showRemove}
            showSnapshot={showSnapshot}
            onSnapshot={onSnapshot}
            onRemove={onRemove}
          />
        </TableRow>
      ) : (
        <TableRow className="bg-muted/20 hover:bg-muted/20">
          <TableCell colSpan={colSpan} className="py-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div>
                {includedCount > 0 ? (
                  <button
                    type="button"
                    className="flex cursor-pointer items-center gap-1.5"
                    onClick={() => setExpanded((v) => !v)}
                    title={expanded ? "Ocultar incluidos" : "Ver incluidos"}
                  >
                    <ChevronDownIcon
                      className={`size-4 text-muted-foreground transition-transform ${expanded ? "" : "-rotate-90"}`}
                    />
                    <span className="font-heading text-base font-semibold text-brand-ink">
                      {group.tourName}
                    </span>
                    <span className="text-[11px] text-muted-foreground">
                      {includedCount} incluido{includedCount === 1 ? "" : "s"}
                    </span>
                  </button>
                ) : (
                  <span className="font-heading text-base font-semibold text-brand-ink">
                    {group.tourName}
                  </span>
                )}
              </div>
              <span className="flex flex-wrap items-center gap-3">
                <span className="text-xs text-muted-foreground">
                  {group.pax} pax · {group.subtotal.toFixed(2)} {mainCurrency}
                </span>
              </span>
            </div>
          </TableCell>
        </TableRow>
      )}
      {group.items.map((item) => (
        <Fragment key={item.id}>
          {!singleItem ? (
            <TableRow>
              <TableCell className="pl-6">
                <ItemConcept item={item} />
              </TableCell>
              <ItemNumbers
                item={item}
                mainCurrency={mainCurrency}
                hidden={hidden}
              />
              <ItemActions
                itemId={item.id}
                showRemove={showRemove}
                showSnapshot={showSnapshot}
                onSnapshot={onSnapshot}
                onRemove={onRemove}
              />
            </TableRow>
          ) : null}
        </Fragment>
      ))}
      {expanded
        ? groupCostsByDay(tourCosts).map((g) => (
            <Fragment key={g.key}>
              <TableRow className="bg-muted/10 hover:bg-muted/10">
                <TableCell
                  colSpan={colSpan}
                  className="py-1 pl-8 text-[11px] font-medium text-muted-foreground"
                >
                  {g.label}
                </TableCell>
              </TableRow>
              {g.costs.map((c) => {
                const missingConversion =
                  c.unitPrice != null &&
                  c.convertedAmount == null &&
                  c.currencyCode &&
                  c.currencyCode.toUpperCase() !== mainCurrency.toUpperCase();
                return (
                  <TableRow
                    key={`${c.bookingItineraryId}-${c.id}`}
                    className="bg-muted/20 hover:bg-muted/20"
                  >
                    <TableCell className="pl-8 text-[13px] text-muted-foreground">
                      {c.serviceName ?? c.serviceId}
                    </TableCell>
                    {!hidden.cant ? <TableCell /> : null}
                    {!hidden.pax ? (
                      <TableCell className="text-right tabular-nums">
                        {c.perPaxShare != null
                          ? `${Number(c.perPaxShare).toFixed(2)} ${c.currencyCode ?? ""}`
                          : null}
                      </TableCell>
                    ) : null}
                    {!hidden.grupo ? (
                      <TableCell className="text-right tabular-nums text-[11px] text-muted-foreground">
                        {c.billingUnit !== "PER_PERSON" && c.unitPrice != null
                          ? `${Number(c.lineTotal).toFixed(2)} ${c.currencyCode ?? ""}`
                          : null}
                      </TableCell>
                    ) : null}
                    {!hidden.conv ? (
                      <TableCell className="text-right tabular-nums">
                        {c.convertedAmount != null ? (
                          <span className="text-muted-foreground">
                            {Number(c.convertedAmount).toFixed(2)}{" "}
                            {c.convertedCurrencyCode ?? mainCurrency}
                          </span>
                        ) : missingConversion ? (
                          <span className="inline-flex items-center gap-1 text-[11px] text-amber-700 dark:text-amber-400">
                            <AlertTriangleIcon className="size-3" />
                            Sin tasa ({c.currencyCode})
                          </span>
                        ) : null}
                      </TableCell>
                    ) : null}
                    {!hidden.subtotal ? <TableCell /> : null}
                    {showRemove || showSnapshot ? (
                      <TableCell className="text-right">
                        {showRemove ? (
                          <Button
                            type="button"
                            size="sm"
                            variant="ghost"
                            onClick={() =>
                              setToRemoveService({
                                itemId: ownerItemId,
                                id: c.serviceId,
                                name: c.serviceName ?? c.serviceId,
                                costIds: tourCosts
                                  .filter((x) => x.serviceId === c.serviceId)
                                  .map((x) => x.id),
                              })
                            }
                          >
                            Retirar
                          </Button>
                        ) : null}
                      </TableCell>
                    ) : null}
                  </TableRow>
                );
              })}
            </Fragment>
          ))
        : null}
      {expanded && tourCosts.length > 0
        ? (() => {
            const missingPairsMap = new Map<string, RateSyncPair>();
            for (const c of tourCosts) {
              if (
                c.unitPrice != null &&
                c.convertedAmount == null &&
                c.currencyCode &&
                c.currencyCode.toUpperCase() !== mainCurrency.toUpperCase()
              ) {
                const from = c.currencyCode.toUpperCase();
                if (!missingPairsMap.has(from)) {
                  missingPairsMap.set(from, {
                    from,
                    to: mainCurrency.toUpperCase(),
                  });
                }
              }
            }
            const missingPairs = [...missingPairsMap.values()];
            const hasMissingRates = missingPairs.length > 0;
            const totalCostsConverted = tourCosts.reduce(
              (acc, c) =>
                acc +
                (c.convertedAmount != null
                  ? Number(c.convertedAmount)
                  : c.currencyCode === mainCurrency
                    ? Number(c.lineTotal)
                    : 0),
              0,
            );
            const grossDiff = group.subtotal - totalCostsConverted;
            const totalPax = group.pax > 0 ? group.pax : 1;

            return (
              <TableRow className="bg-muted/30 border-t border-border font-medium text-xs">
                <TableCell className="pl-8 py-2">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="font-semibold text-brand-ink">
                      Total costos operativos ({tourCosts.length})
                    </span>
                    {hasMissingRates ? (
                      <>
                        <Badge
                          variant="outline"
                          className="border-amber-500/40 bg-amber-500/10 text-amber-700 dark:text-amber-300 font-mono text-[10px]"
                        >
                          Faltan {missingPairs.length} tipo
                          {missingPairs.length === 1 ? "" : "s"} de cambio (
                          {missingPairs.map((p) => p.from).join(", ")})
                        </Badge>
                        <Button
                          type="button"
                          size="xs"
                          variant="outline"
                          className="h-6 border-amber-500/40 bg-amber-500/10 text-[11px] text-amber-700 hover:bg-amber-500/20 dark:text-amber-300"
                          onClick={() => onSyncMissingRates(missingPairs)}
                        >
                          <RefreshCwIcon className="size-3" />
                          Sincronizar tasas
                        </Button>
                      </>
                    ) : (
                      <Badge
                        variant="secondary"
                        className="font-mono text-[10px]"
                      >
                        Venta − Costos: {grossDiff >= 0 ? "+" : ""}
                        {grossDiff.toFixed(2)} {mainCurrency}
                      </Badge>
                    )}
                  </div>
                </TableCell>
                {!hidden.cant ? <TableCell /> : null}
                {!hidden.pax ? (
                  <TableCell className="text-right tabular-nums text-muted-foreground">
                    {hasMissingRates
                      ? "—"
                      : `${(totalCostsConverted / totalPax).toFixed(2)} ${mainCurrency}`}
                  </TableCell>
                ) : null}
                {!hidden.grupo ? <TableCell /> : null}
                {!hidden.conv ? (
                  <TableCell className="text-right tabular-nums font-semibold text-foreground">
                    {hasMissingRates
                      ? `Parcial: ${totalCostsConverted.toFixed(2)} ${mainCurrency}`
                      : `${totalCostsConverted.toFixed(2)} ${mainCurrency}`}
                  </TableCell>
                ) : null}
                {!hidden.subtotal ? <TableCell /> : null}
                {showRemove || showSnapshot ? <TableCell /> : null}
              </TableRow>
            );
          })()
        : null}
      <ConfirmDialog
        open={toRemoveService !== null}
        onOpenChange={(o) => {
          if (!o) setToRemoveService(null);
        }}
        title="¿Retirar este servicio del paquete?"
        description={
          toRemoveService
            ? `«${toRemoveService.name}» sale de los días de esta línea (${toRemoveService.costIds.length} costo${toRemoveService.costIds.length === 1 ? "" : "s"}) y se recalcula el precio. El tour base no cambia.`
            : ""
        }
        confirmLabel="Retirar"
        cancelLabel="Conservar"
        destructive
        onConfirm={() => {
          const target = toRemoveService;
          setToRemoveService(null);
          if (target)
            void removeCostsAsync(target.itemId, target.costIds, recalculate);
        }}
      />
    </>
  );
}
