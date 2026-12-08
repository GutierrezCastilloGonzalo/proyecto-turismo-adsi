"use client";

import {
  CheckIcon,
  CopyIcon,
  InfoIcon,
  Loader2Icon,
  PencilIcon,
  RefreshCwIcon,
  RotateCcwIcon,
  TagIcon,
  XIcon,
} from "lucide-react";
import Link from "next/link";
import { Fragment, useEffect, useRef, useState } from "react";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { todayLocalISO } from "@/lib/date";
import {
  type useTourTariff,
  useTourTariffBasePriceSuggestion,
  useUpsertTourTariff,
} from "../../_hooks/use-tour-tariff";
import { BILLING_UNIT_LABELS } from "../../_schemas/itinerary-cost-schema";
import { CopyTariffDialog } from "./copy-tariff-dialog";
import { RateSyncAllDialog } from "./rate-sync-all-dialog";
import { RateSyncDialog, type RateSyncPair } from "./rate-sync-dialog";
import { groupLinesByDay, usedRates } from "./suggestion-view";

const CHARGE_TYPE_LABELS = BILLING_UNIT_LABELS;

type Props = {
  tourId: string;
  canEdit: boolean;
  tariff: ReturnType<typeof useTourTariff>;
};

type CurrencyPick = { id: string; code: string } | null;

function money(amount: number | string, currency: string) {
  return `${Number(amount).toFixed(2)} ${currency}`;
}

/**
 * El precio calculado desde costos manda; si no conviene, se edita con el lápiz y el
 * tarifario guarda las dos cosas: el vigente (BasePrice) y la referencia calculada
 * (CalculatedBasePrice), para que siempre se vea de dónde se partió.
 */
export function BasePriceStep({ tourId, canEdit, tariff }: Props) {
  const { upsertAsync, isPending } = useUpsertTourTariff(tourId);
  const [isCopyOpen, setIsCopyOpen] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [draft, setDraft] = useState("");
  const priceInputRef = useRef<HTMLInputElement>(null);
  useEffect(() => {
    if (isEditing) priceInputRef.current?.select();
  }, [isEditing]);
  const draftPrice = Number(draft);
  const isDraftValid =
    draft.trim() !== "" && Number.isFinite(draftPrice) && draftPrice >= 0;

  function startEditing() {
    const initial = existing
      ? Number(existing.basePrice)
      : suggestion.data?.canCalculate
        ? Number(suggestion.data.total)
        : 0;
    setDraft(String(initial));
    setIsEditing(true);
  }

  const existing = tariff.data;
  const hasTariff = Boolean(existing);

  const [targetCurrency, setTargetCurrency] = useState<CurrencyPick>(null);
  // Siempre la última tasa disponible de cada par; la lista "Tipos de cambio usados" dice cuál.
  const asOfDate = todayLocalISO();
  const [hasCalculated, setHasCalculated] = useState(false);
  const [syncPair, setSyncPair] = useState<RateSyncPair | null>(null);
  const [syncAll, setSyncAll] = useState<RateSyncPair[] | null>(null);

  const currencyId = targetCurrency?.id ?? "";
  const suggestion = useTourTariffBasePriceSuggestion(
    tourId,
    currencyId,
    asOfDate,
    hasCalculated,
  );

  // Cálculo "de hoy" en la moneda del tarifario, siempre que exista uno. Sirve para dos cosas:
  // listar los costos por grupo que no entran al precio por pax, y detectar que el costeo
  // cambió desde la última vez que se calculó (para avisar y poder recalcular).
  const current = useTourTariffBasePriceSuggestion(
    tourId,
    existing?.currencyId ?? "",
    todayLocalISO(),
    Boolean(existing),
  );
  const freshTotal =
    current.data?.canCalculate === true ? Number(current.data.total) : null;

  // Moneda para una edición a mano: la del tarifario si ya existe, si no la elegida arriba.
  const manualCurrency = existing
    ? { id: existing.currencyId, code: existing.currency }
    : targetCurrency;

  const calculated =
    existing?.calculatedBasePrice === null ||
    existing?.calculatedBasePrice === undefined
      ? null
      : Number(existing.calculatedBasePrice);
  const isManual = existing?.basePriceSource === "Manual";

  // Sólo hay "desfase" si alguna vez se calculó: un tarifario 100% manual no tiene con qué
  // compararse, y si el cálculo de hoy no cierra (falta tasa) tampoco se puede afirmar nada.
  const priceStale =
    freshTotal !== null && calculated !== null && freshTotal !== calculated;
  const isStale = priceStale;

  async function handleRecalculate() {
    if (!existing || freshTotal === null) return;
    // Si el precio vigente era el calculado, se reemplaza; si era manual, sólo se actualiza la
    // referencia y el precio vigente queda como lo dejó el usuario.
    await upsertAsync({
      basePrice: isManual ? Number(existing.basePrice) : freshTotal,
      currencyId: existing.currencyId,
      basePriceSource: isManual ? "Manual" : "Calculated",
      calculatedBasePrice: freshTotal,
    });
  }

  function handleCurrencyChange(
    id: string | undefined,
    item?: { code: string },
  ) {
    setTargetCurrency(id && item ? { id, code: item.code } : null);
    // Calcula de una vez con la última tasa disponible: así se ve qué tipos de cambio faltan
    // antes de elegir fecha.
    setHasCalculated(Boolean(id));
  }

  function handleSynced() {
    setHasCalculated(true);
  }

  async function handleSaveCalculated() {
    if (!suggestion.data || !suggestion.data.canCalculate) return;
    await upsertAsync({
      basePrice: suggestion.data.total,
      currencyId: suggestion.data.targetCurrencyId,
      basePriceSource: "Calculated",
    });
    setHasCalculated(false);
  }

  async function handleSaveManual(price: number) {
    if (!manualCurrency) return;
    // Volver exactamente al calculado es volver al modo calculado, no un manual que coincide.
    const backToCalculated = calculated !== null && price === calculated;
    await upsertAsync({
      basePrice: price,
      currencyId: manualCurrency.id,
      basePriceSource: backToCalculated ? "Calculated" : "Manual",
    });
    setIsEditing(false);
  }

  if (tariff.isLoading) return <Skeleton className="h-16 rounded-xl" />;

  return (
    <div className="space-y-4">
      {/* Placa de precio: el número que importa, grande, con su origen al lado. */}
      <div className="rounded-xl border border-dashed border-border/70 bg-muted/30 p-4">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="min-w-0 flex-1">
            <span className="flex items-center gap-1.5 text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
              <TagIcon className="size-3.5 shrink-0" />
              Precio por pasajero
            </span>

            {isEditing && manualCurrency ? (
              <form
                className="mt-1 flex flex-wrap items-baseline gap-x-2 gap-y-1"
                onSubmit={(event) => {
                  event.preventDefault();
                  if (isDraftValid) void handleSaveManual(draftPrice);
                }}
              >
                {/* El mismo número grande, pero editable: no cambia de forma al entrar. */}
                <input
                  type="number"
                  step="0.01"
                  min={0}
                  ref={priceInputRef}
                  aria-label={`Precio por pasajero en ${manualCurrency.code}`}
                  className="w-44 border-b-2 border-primary bg-transparent font-mono text-3xl font-semibold tabular-nums outline-none [appearance:textfield] [&::-webkit-inner-spin-button]:appearance-none [&::-webkit-outer-spin-button]:appearance-none"
                  value={draft}
                  onChange={(e) => setDraft(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Escape") setIsEditing(false);
                  }}
                />
                <span className="text-sm font-medium text-muted-foreground">
                  {manualCurrency.code}
                </span>
                <Badge variant="secondary">Editando</Badge>
              </form>
            ) : existing ? (
              <div className="mt-1 flex flex-wrap items-baseline gap-x-6 gap-y-2">
                <div className="flex flex-wrap items-baseline gap-x-2 gap-y-1">
                  <span className="font-mono text-3xl font-semibold tabular-nums">
                    {Number(existing.basePrice).toFixed(2)}
                  </span>
                  <span className="text-sm font-medium text-muted-foreground">
                    {existing.currency}
                  </span>
                  <Badge variant={isManual ? "secondary" : "success"}>
                    {isManual ? "Editado a mano" : "Calculado desde costos"}
                  </Badge>
                </div>

                {Number(current.data?.groupTotal ?? 0) > 0 ? (
                  <div className="flex flex-wrap items-baseline gap-x-2 gap-y-1 border-l border-border/60 pl-5">
                    <span className="text-xs text-muted-foreground">
                      + Por grupo (a dividir al vender):
                    </span>
                    <span className="font-mono text-xl font-semibold tabular-nums text-foreground">
                      {Number(current.data?.groupTotal).toFixed(2)}
                    </span>
                    <span className="text-xs font-medium text-muted-foreground">
                      {existing.currency}
                    </span>
                  </div>
                ) : null}
              </div>
            ) : (
              <p className="mt-1 text-sm text-muted-foreground">
                Sin precio todavía. Calcúlalo desde los costos de itinerario,
                defínelo a mano o cópialo de otro tour.
              </p>
            )}

            {isManual && calculated !== null && !isEditing ? (
              <div className="mt-2 flex flex-wrap items-center gap-x-2 text-xs text-muted-foreground">
                <span>
                  Referencia calculada desde costos:{" "}
                  <span className="font-mono tabular-nums text-foreground">
                    {money(calculated, existing?.currency ?? "")}
                  </span>
                </span>
                {canEdit ? (
                  <Button
                    type="button"
                    variant="ghost"
                    size="xs"
                    disabled={isPending}
                    onClick={() => void handleSaveManual(calculated)}
                  >
                    <RotateCcwIcon className="size-3.5" />
                    Volver al calculado
                  </Button>
                ) : null}
              </div>
            ) : null}
          </div>

          {canEdit && isEditing ? (
            <div className="flex flex-wrap justify-end gap-2">
              <Button
                type="button"
                size="sm"
                disabled={!isDraftValid || isPending}
                onClick={() => void handleSaveManual(draftPrice)}
              >
                {isPending ? (
                  <Loader2Icon className="size-3.5 animate-spin" />
                ) : (
                  <CheckIcon className="size-3.5" />
                )}
                Guardar
              </Button>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={isPending}
                onClick={() => setIsEditing(false)}
              >
                <XIcon className="size-3.5" />
                Cancelar
              </Button>
            </div>
          ) : null}

          {canEdit && !isEditing ? (
            <div className="flex flex-col items-end gap-2">
              {existing && isStale ? (
                <span className="inline-flex items-center gap-1.5 rounded-full border border-sky-500/40 bg-sky-500/10 px-2.5 py-1 text-xs text-sky-700 dark:text-sky-300">
                  <InfoIcon className="size-3.5 shrink-0" />
                  Se actualizaron los costos de itinerario ·
                  <button
                    type="button"
                    disabled={isPending || current.isFetching}
                    onClick={() => void handleRecalculate()}
                    title={
                      priceStale
                        ? `Hoy el cálculo da ${money(freshTotal ?? 0, existing.currency)}${isManual ? "; tu precio a mano no cambia" : ""}`
                        : undefined
                    }
                    className="font-medium underline underline-offset-2 hover:text-sky-900 disabled:opacity-50 dark:hover:text-sky-100"
                  >
                    {isPending ? "Recalculando…" : "Recalcular"}
                  </button>
                </span>
              ) : null}
              <div className="flex flex-wrap justify-end gap-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={!manualCurrency}
                  title={
                    manualCurrency
                      ? undefined
                      : "Elige primero la moneda en la calculadora de abajo"
                  }
                  onClick={startEditing}
                >
                  <PencilIcon className="size-3.5" />
                  {existing ? "Editar a mano" : "Definir a mano"}
                </Button>
                {!hasTariff ? (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={() => setIsCopyOpen(true)}
                    title="Trae también sus criterios y opciones"
                  >
                    <CopyIcon className="size-3.5" />
                    Copiar de otro tour
                  </Button>
                ) : null}
              </div>
            </div>
          ) : null}
        </div>
      </div>

      {/* Calculadora: la vía preferida, con su desglose debajo. */}
      <div className="space-y-3 rounded-xl border border-border/60 px-4 py-3">
        <div>
          <p className="text-sm font-medium">
            Calcular desde los costos de itinerario
          </p>
          <p className="text-xs text-muted-foreground">
            Suma los costos por persona de la pestaña Costos, convertidos a la
            moneda elegida con la última tasa disponible de cada par.
          </p>
        </div>
        <div className="flex flex-wrap items-end gap-x-3 gap-y-3">
          <div className="w-56">
            <CurrencySearchField
              label="Moneda"
              value={targetCurrency?.id ?? null}
              onValueChange={handleCurrencyChange}
              disabled={!canEdit}
            />
          </div>
        </div>

        {hasCalculated && suggestion.isLoading ? (
          <Skeleton className="h-32 rounded-xl" />
        ) : null}

        {hasCalculated && suggestion.data ? (
          <BasePriceSuggestionSummary
            suggestion={suggestion.data}
            canEdit={canEdit}
            isPending={isPending}
            onSave={handleSaveCalculated}
            onSync={setSyncPair}
            onSyncAll={setSyncAll}
          />
        ) : null}

        <RateSyncDialog
          tourId={tourId}
          pair={syncPair}
          onOpenChange={(open) => {
            if (!open) setSyncPair(null);
          }}
          onSynced={handleSynced}
        />

        <RateSyncAllDialog
          tourId={tourId}
          pairs={syncAll}
          onOpenChange={(open) => {
            if (!open) setSyncAll(null);
          }}
          onSynced={handleSynced}
        />
      </div>

      <CopyTariffDialog
        tourId={tourId}
        open={isCopyOpen}
        onOpenChange={setIsCopyOpen}
      />
    </div>
  );
}

type SuggestionData = NonNullable<
  ReturnType<typeof useTourTariffBasePriceSuggestion>["data"]
>;

function BasePriceSuggestionSummary({
  suggestion,
  canEdit,
  isPending,
  onSave,
  onSync,
  onSyncAll,
}: {
  suggestion: SuggestionData;
  canEdit: boolean;
  isPending: boolean;
  onSave: () => void;
  onSync: (pair: RateSyncPair) => void;
  onSyncAll: (pairs: RateSyncPair[]) => void;
}) {
  if (suggestion.lines.length === 0) {
    return (
      <div className="space-y-3">
        <div className="flex items-start gap-2 rounded-xl border border-amber-500/30 bg-amber-500/10 p-4 text-sm text-amber-700 dark:text-amber-400">
          <InfoIcon className="size-4 shrink-0" />
          <span>
            Este tour no tiene costos de itinerario por persona cargados — cargá
            al menos uno en la pestaña Costos para poder calcular el precio
            base.
          </span>
        </div>
        <ExcludedLinesSection lines={suggestion.excludedLines} />
      </div>
    );
  }

  const rates = usedRates(suggestion.lines);
  const days = groupLinesByDay(suggestion.lines);

  return (
    <div className="space-y-3">
      {suggestion.missingConversions.length > 0 ? (
        <div className="space-y-2 rounded-lg border border-amber-500/30 bg-amber-500/10 p-3 text-xs text-amber-700 dark:text-amber-400">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <span className="font-medium">
              {suggestion.missingConversions.length === 1
                ? "Falta 1 tipo de cambio"
                : `Faltan ${suggestion.missingConversions.length} tipos de cambio`}
            </span>
            {canEdit && suggestion.missingConversions.length > 1 ? (
              <button
                type="button"
                className="inline-flex items-center gap-1 rounded-md border border-amber-500/40 bg-background/60 px-2 py-1 font-medium hover:bg-background"
                onClick={() =>
                  onSyncAll(
                    suggestion.missingConversions.map((missing) => ({
                      from: missing.sourceCurrencyCode,
                      to: missing.targetCurrencyCode,
                    })),
                  )
                }
              >
                <RefreshCwIcon className="size-3" />
                Sincronizar todos
              </button>
            ) : null}
          </div>
          {suggestion.missingConversions.map((missing) => (
            <div
              key={`${missing.sourceCurrencyId}-${missing.targetCurrencyId}`}
              className="flex items-center justify-between gap-2"
            >
              <span className="font-mono">
                {missing.sourceCurrencyCode} → {missing.targetCurrencyCode}
              </span>
              <span className="flex shrink-0 items-center gap-3">
                {canEdit ? (
                  <button
                    type="button"
                    className="inline-flex items-center gap-1 font-medium underline underline-offset-2"
                    onClick={() =>
                      onSync({
                        from: missing.sourceCurrencyCode,
                        to: missing.targetCurrencyCode,
                      })
                    }
                  >
                    <RefreshCwIcon className="size-3" />
                    Sincronizar
                  </button>
                ) : null}

                <Link
                  href={`/exchange-rates/new?baseCurrencyCode=${missing.sourceCurrencyCode}&targetCurrencyCode=${missing.targetCurrencyCode}`}
                  className="underline underline-offset-2"
                >
                  Cargar a mano
                </Link>
              </span>
            </div>
          ))}
        </div>
      ) : null}

      {rates.length > 0 ? (
        <div className="space-y-1 text-xs">
          <p className="text-muted-foreground">
            {rates.length === 1
              ? "Tipo de cambio usado"
              : `Tipos de cambio usados (${rates.length})`}
          </p>
          <ul className="space-y-1">
            {rates.map((r) => (
              <li
                key={`${r.label}|${r.date}`}
                className="flex items-center justify-between gap-3 rounded-md border border-border/60 bg-muted/40 px-2.5 py-1 font-mono tabular-nums"
              >
                <span>{r.label}</span>
                {r.date ? (
                  <span className="text-muted-foreground">{r.date}</span>
                ) : null}
              </li>
            ))}
          </ul>
        </div>
      ) : null}

      <div className="overflow-hidden rounded-xl border border-border/60 bg-background">
        <div className="overflow-x-auto">
          <Table>
            <TableHeader>
              <TableRow className="bg-muted/40 hover:bg-muted/40">
                <TableHead>Servicio</TableHead>
                <TableHead className="text-right">Costo original</TableHead>
                <TableHead className="text-right">
                  Convertido a {suggestion.targetCurrencyCode}
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {days.map((group) => (
                <Fragment key={group.day}>
                  {/* Un encabezado por día: el día no se repite en cada fila. */}
                  <TableRow className="bg-muted/20 hover:bg-muted/20">
                    <TableCell
                      colSpan={2}
                      className="py-1.5 text-xs font-semibold"
                    >
                      Día {group.day}
                      <span className="ml-2 font-normal text-muted-foreground">
                        {group.lines.length}{" "}
                        {group.lines.length === 1 ? "servicio" : "servicios"}
                      </span>
                    </TableCell>
                    <TableCell className="py-1.5 text-right text-xs">
                      {/* Dos totales: no se suman igual al vender. */}
                      <div className="flex flex-col items-end gap-0.5">
                        {group.lines.some((l) => !l.isProratedAtSale) ? (
                          <span>
                            <span className="text-muted-foreground">
                              Por pasajero{" "}
                            </span>
                            <span className="font-mono font-semibold tabular-nums">
                              {group.perPax != null
                                ? `${group.perPax.toFixed(2)} ${suggestion.targetCurrencyCode}`
                                : "—"}
                            </span>
                          </span>
                        ) : null}
                        {group.lines.some((l) => l.isProratedAtSale) ? (
                          <span>
                            <span className="text-muted-foreground">
                              Por grupo (se divide al vender){" "}
                            </span>
                            <span className="font-mono font-semibold tabular-nums">
                              {group.prorated != null
                                ? `${group.prorated.toFixed(2)} ${suggestion.targetCurrencyCode}`
                                : "—"}
                            </span>
                          </span>
                        ) : null}
                      </div>
                    </TableCell>
                  </TableRow>
                  {group.lines.map((line) => (
                    <TableRow key={line.itineraryCostId}>
                      <TableCell className="pl-6">
                        <div className="flex flex-wrap items-center gap-1.5">
                          <span className="font-medium">
                            {line.serviceName ?? "Servicio"}
                          </span>
                          {line.supplierName ? (
                            <Badge variant="outline" className="font-normal">
                              {line.supplierName}
                            </Badge>
                          ) : null}
                        </div>
                        <span className="block text-xs text-muted-foreground">
                          {BILLING_UNIT_LABELS[line.billingUnit] ??
                            line.billingUnit}
                        </span>
                      </TableCell>
                      <TableCell className="text-right font-mono tabular-nums">
                        {Number(line.quantity) !== 1
                          ? `${Number(line.quantity).toFixed(2)} × `
                          : ""}
                        {line.unitPrice != null
                          ? Number(line.unitPrice).toFixed(2)
                          : "—"}{" "}
                        {line.sourceCurrencyCode}
                      </TableCell>
                      <TableCell className="text-right font-mono tabular-nums">
                        {line.convertedAmount != null ? (
                          `${Number(line.convertedAmount).toFixed(2)} ${suggestion.targetCurrencyCode}`
                        ) : (
                          <span className="text-amber-600 dark:text-amber-400">
                            sin tasa
                          </span>
                        )}
                        {line.isProratedAtSale ? (
                          <span className="block text-xs font-normal text-muted-foreground">
                            se divide entre pax al vender
                          </span>
                        ) : null}
                      </TableCell>
                    </TableRow>
                  ))}
                </Fragment>
              ))}
            </TableBody>
          </Table>
        </div>
      </div>

      <ExcludedLinesSection lines={suggestion.excludedLines} />

      <div className="flex flex-wrap items-center justify-between gap-4 border-t border-border/60 pt-3">
        <div className="flex flex-wrap items-baseline gap-x-8 gap-y-3">
          <div>
            <span className="text-xs text-muted-foreground">
              Precio por pasajero calculado
            </span>
            <p className="font-mono text-2xl font-semibold tabular-nums">
              {Number(suggestion.perPaxTotal ?? suggestion.total).toFixed(2)}{" "}
              <span className="text-sm font-medium text-muted-foreground">
                {suggestion.targetCurrencyCode}
              </span>
            </p>
          </div>

          {Number(suggestion.groupTotal ?? 0) > 0 ? (
            <div className="border-l border-border/60 pl-6">
              <span className="text-xs text-muted-foreground">
                Costos por grupo (se dividen entre pax al vender)
              </span>
              <p className="font-mono text-xl font-semibold tabular-nums text-muted-foreground">
                {Number(suggestion.groupTotal).toFixed(2)}{" "}
                <span className="text-sm font-medium">
                  {suggestion.targetCurrencyCode}
                </span>
              </p>
            </div>
          ) : null}
        </div>
        {canEdit ? (
          <Button
            type="button"
            disabled={!suggestion.canCalculate || isPending}
            onClick={onSave}
          >
            {isPending ? (
              <Loader2Icon className="size-4 animate-spin" />
            ) : (
              <CheckIcon className="size-4" />
            )}
            Usar este precio
          </Button>
        ) : null}
      </div>
    </div>
  );
}

function ExcludedLinesSection({
  lines,
}: {
  lines: SuggestionData["excludedLines"];
}) {
  if (lines.length === 0) return null;

  return (
    <div className="space-y-1.5 rounded-lg border border-dashed border-border/60 p-3 text-xs text-muted-foreground">
      <p className="font-medium">No incluidos en el cálculo ({lines.length})</p>
      <ul className="space-y-1">
        {lines.map((line) => (
          <li
            key={line.itineraryCostId}
            className="flex flex-wrap justify-between gap-x-2 gap-y-0.5"
          >
            <span>
              Día {line.dayNumber} —{" "}
              {CHARGE_TYPE_LABELS[line.billingUnit] ?? line.billingUnit}
            </span>
            <span className="tabular-nums">Gratis</span>
          </li>
        ))}
      </ul>
      <p>
        Los costos gratuitos no entran al cálculo. Los costos por grupo, lote,
        hotel o transporte sí entran y se marcan para dividirse entre pasajeros
        al vender.
      </p>
    </div>
  );
}
