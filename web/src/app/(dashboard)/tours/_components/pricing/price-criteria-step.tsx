"use client";

import { ArchiveIcon, Loader2Icon, PlusIcon, XIcon } from "lucide-react";
import { useId, useState } from "react";

import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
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
import { Switch } from "@/components/ui/switch";
import {
  useVariantAttributesCatalog,
  useVariantAttributeValuesCatalog,
} from "@/hooks/use-variant-attribute-catalog";
import type { components } from "@/lib/api-types";
import { cn } from "@/lib/utils";

import {
  useAddTourAttributeLine,
  useDisableTourAttributeValue,
  useEnableTourAttributeValue,
  useRemoveTourAttributeLine,
  type useTourAttributeLines,
  useUpdateTourAttributeLine,
  useUpdateTourAttributeValuePrice,
} from "../../_hooks/use-tour-attribute-lines";
import { roundMoney, variantsWithTiersUsing } from "./pricing-math";

type Line = components["schemas"]["TourAttributeLineResponse"];
type Value = components["schemas"]["TourAttributeValueResponse"];
type Variant = components["schemas"]["TourVariantResponse"];

type Props = {
  tourId: string;
  canEdit: boolean;
  basePrice: number;
  currency: string;
  lines: ReturnType<typeof useTourAttributeLines>;
  variants: Variant[];
};

/** "Always" nunca se implementó en el backend: a efectos de la UI es "Dynamic". */
function affectsPrice(line: Line) {
  return line.creationMode !== "Never";
}

function money(amount: number, currency: string) {
  return `${amount.toFixed(2)} ${currency}`;
}

export function PriceCriteriaStep({
  tourId,
  canEdit,
  basePrice,
  currency,
  lines,
  variants,
}: Props) {
  const catalog = useVariantAttributesCatalog(canEdit);
  const { addAsync, isPending: isAdding } = useAddTourAttributeLine(tourId);

  const [attributeToAdd, setAttributeToAdd] = useState("");

  const rows = (lines.data ?? []).filter((line) => line.isActive);
  // Un criterio quitado tiene que poder volver a agregarse: el backend sólo
  // rechaza duplicados activos.
  const usedAttributeIds = new Set(rows.map((line) => line.variantAttributeId));
  const available = (catalog.data ?? []).filter(
    (attribute) => attribute.isActive && !usedAttributeIds.has(attribute.id),
  );

  if (lines.isLoading) return <Skeleton className="h-32 rounded-xl" />;

  return (
    <div className="space-y-4">
      {rows.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
          Este tour tiene un precio único. Agrega un criterio si el precio
          cambia según el tipo de pasajero, la modalidad u otra opción.
        </p>
      ) : (
        <div className="space-y-3">
          {rows.map((line) => (
            <CriterionCard
              key={line.id}
              tourId={tourId}
              line={line}
              canEdit={canEdit}
              basePrice={basePrice}
              currency={currency}
              variants={variants}
            />
          ))}
        </div>
      )}

      {canEdit ? (
        <div className="flex flex-wrap items-end gap-3">
          <Field className="min-w-56 flex-1">
            <FieldLabel>Agregar criterio</FieldLabel>
            <Select
              items={available.map((attribute) => ({
                value: attribute.id,
                label: attribute.name ?? attribute.code,
              }))}
              value={attributeToAdd}
              onValueChange={(value) =>
                setAttributeToAdd(typeof value === "string" ? value : "")
              }
              disabled={available.length === 0}
            >
              <SelectTrigger>
                <SelectValue
                  placeholder={
                    available.length === 0
                      ? "No quedan criterios por agregar"
                      : "Elige un criterio"
                  }
                />
              </SelectTrigger>
              <SelectContent>
                {available.map((attribute) => (
                  <SelectItem key={attribute.id} value={attribute.id}>
                    {attribute.name ?? attribute.code}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>
          <Button
            type="button"
            variant="outline"
            disabled={!attributeToAdd || isAdding}
            onClick={async () => {
              await addAsync({
                variantAttributeId: attributeToAdd,
                creationMode: "Dynamic",
                sortOrder: rows.length,
              });
              setAttributeToAdd("");
            }}
          >
            {isAdding ? (
              <Loader2Icon className="size-4 animate-spin" />
            ) : (
              <PlusIcon className="size-4" />
            )}
            Agregar
          </Button>
        </div>
      ) : null}
    </div>
  );
}

type CriterionCardProps = {
  tourId: string;
  line: Line;
  canEdit: boolean;
  basePrice: number;
  currency: string;
  variants: Variant[];
};

function CriterionCard({
  tourId,
  line,
  canEdit,
  basePrice,
  currency,
  variants,
}: CriterionCardProps) {
  const switchId = useId();
  const globalValues = useVariantAttributeValuesCatalog(
    line.variantAttributeId,
    canEdit,
  );
  const { updateAsync } = useUpdateTourAttributeLine(tourId);
  const { removeAsync, isPending: isRemoving } =
    useRemoveTourAttributeLine(tourId);
  const { enableAsync, isPending: isEnabling } =
    useEnableTourAttributeValue(tourId);

  const [valueToAdd, setValueToAdd] = useState("");
  const [extraToAdd, setExtraToAdd] = useState("0");
  const [archiveOpen, setArchiveOpen] = useState(false);
  const [switchOffOpen, setSwitchOffOpen] = useState(false);

  const enabled = line.values.filter((value) => value.isActive);
  const enabledGlobalIds = new Set(
    enabled.map((value) => value.variantAttributeValueId),
  );
  const availableValues = (globalValues.data ?? []).filter(
    (value) => value.isActive && !enabledGlobalIds.has(value.id),
  );

  const priced = affectsPrice(line);
  const tiersAtRisk = variantsWithTiersUsing(
    variants,
    enabled.map((v) => v.id),
  );

  function setMode(creationMode: "Dynamic" | "Never") {
    void updateAsync(line.id, {
      creationMode,
      sortOrder: Number(line.sortOrder),
    });
  }

  return (
    <div className="space-y-3 rounded-xl border border-border/60 px-3 py-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p
          className="min-w-0 truncate text-sm font-medium"
          title={line.attributeCode}
        >
          {line.attributeName ?? line.attributeCode}
        </p>
        <div className="flex items-center gap-3">
          <label
            htmlFor={switchId}
            className="flex items-center gap-2 text-xs text-muted-foreground"
          >
            <Switch
              id={switchId}
              size="sm"
              checked={priced}
              disabled={!canEdit}
              onCheckedChange={(checked) => {
                if (checked) {
                  setMode("Dynamic");
                  return;
                }
                if (tiersAtRisk > 0) {
                  setSwitchOffOpen(true);
                  return;
                }
                setMode("Never");
              }}
            />
            {priced
              ? "Cambia el precio: cada opción ajusta el precio base"
              : "No cambia el precio: solo se anota en la reserva"}
          </label>
          {canEdit ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              onClick={() => setArchiveOpen(true)}
              title="Quitar este criterio del tour"
            >
              <ArchiveIcon className="size-3.5" />
              Quitar
            </Button>
          ) : null}
        </div>
      </div>

      {enabled.length === 0 ? (
        <p className="rounded-lg border border-dashed border-border/70 px-3 py-2 text-xs text-muted-foreground">
          Sin opciones todavía. Sin al menos una, este criterio bloquea la
          venta.
        </p>
      ) : (
        <ul className="divide-y divide-border/60 rounded-lg border border-border/60">
          {enabled.map((value) => (
            <OptionRow
              key={value.id}
              tourId={tourId}
              line={line}
              value={value}
              canEdit={canEdit}
              priced={priced}
              basePrice={basePrice}
              currency={currency}
              variants={variants}
            />
          ))}
        </ul>
      )}

      {canEdit ? (
        <div
          className={cn(
            "grid gap-2 sm:items-end",
            priced ? "sm:grid-cols-[1fr_8rem_auto]" : "sm:grid-cols-[1fr_auto]",
          )}
        >
          <Field>
            <FieldLabel>Agregar opción</FieldLabel>
            <Select
              items={availableValues.map((value) => ({
                value: value.id,
                label: value.name ?? value.code,
              }))}
              value={valueToAdd}
              onValueChange={(value) =>
                setValueToAdd(typeof value === "string" ? value : "")
              }
              disabled={availableValues.length === 0}
            >
              <SelectTrigger>
                <SelectValue
                  placeholder={
                    availableValues.length === 0
                      ? "No quedan opciones por agregar"
                      : "Elige una opción"
                  }
                />
              </SelectTrigger>
              <SelectContent>
                {availableValues.map((value) => (
                  <SelectItem key={value.id} value={value.id}>
                    {value.name ?? value.code}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>
          {priced ? (
            <Field>
              <FieldLabel>Ajuste</FieldLabel>
              <Input
                type="number"
                step="0.01"
                value={extraToAdd}
                onChange={(e) => setExtraToAdd(e.target.value)}
              />
            </Field>
          ) : null}
          <Button
            type="button"
            variant="outline"
            disabled={!valueToAdd || isEnabling}
            onClick={async () => {
              const priceExtra = Number(extraToAdd);
              await enableAsync(line.id, {
                variantAttributeValueId: valueToAdd,
                priceExtra:
                  priced && Number.isFinite(priceExtra) ? priceExtra : 0,
              });
              setValueToAdd("");
              setExtraToAdd("0");
            }}
          >
            <PlusIcon className="size-4" />
            Agregar
          </Button>
        </div>
      ) : null}

      <ConfirmDialog
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
        title={`¿Quitar "${line.attributeName ?? line.attributeCode}" de este tour?`}
        description={
          tiersAtRisk > 0
            ? `Sus opciones dejan de ofrecerse y se dejarán de aplicar los precios por tamaño de grupo de ${tiersAtRisk} combinación(es).`
            : "Sus opciones dejan de ofrecerse al vender este tour. Puedes volver a agregarlo después."
        }
        confirmLabel="Quitar"
        cancelLabel="Cancelar"
        destructive
        isPending={isRemoving}
        onConfirm={() =>
          void removeAsync(line.id).then(() => setArchiveOpen(false))
        }
      />

      <ConfirmDialog
        open={switchOffOpen}
        onOpenChange={setSwitchOffOpen}
        title="¿Dejar de usar este criterio en el precio?"
        description={`Se dejarán de aplicar los precios por tamaño de grupo de ${tiersAtRisk} combinación(es) que dependen de sus opciones.`}
        confirmLabel="Sí, no cambia el precio"
        cancelLabel="Cancelar"
        onConfirm={() => {
          setMode("Never");
          setSwitchOffOpen(false);
        }}
      />
    </div>
  );
}

type OptionRowProps = {
  tourId: string;
  line: Line;
  value: Value;
  canEdit: boolean;
  priced: boolean;
  basePrice: number;
  currency: string;
  variants: Variant[];
};

function OptionRow({
  tourId,
  line,
  value,
  canEdit,
  priced,
  basePrice,
  currency,
  variants,
}: OptionRowProps) {
  const { updatePriceAsync } = useUpdateTourAttributeValuePrice(tourId);
  const { disableAsync, isPending: isDisabling } =
    useDisableTourAttributeValue(tourId);

  const [draft, setDraft] = useState(String(Number(value.priceExtra)));
  const [removeOpen, setRemoveOpen] = useState(false);

  const extra = Number(draft);
  const preview = Number.isFinite(extra) ? roundMoney(basePrice + extra) : null;
  const tiersAtRisk = variantsWithTiersUsing(variants, [value.id]);

  function remove() {
    void disableAsync(line.id, value.id).then(() => setRemoveOpen(false));
  }

  return (
    <li className="flex flex-wrap items-center gap-x-3 gap-y-2 px-3 py-2">
      <span className="min-w-28 flex-1 text-sm">
        {value.valueName ?? value.valueCode}
      </span>

      {priced ? (
        <>
          <label className="flex items-center gap-1.5 text-xs text-muted-foreground">
            ajuste
            {canEdit ? (
              <Input
                type="number"
                step="0.01"
                className="h-7 w-24 text-right tabular-nums"
                value={draft}
                aria-label={`Ajuste de ${value.valueName ?? value.valueCode}`}
                onChange={(e) => setDraft(e.target.value)}
                onBlur={() => {
                  if (!Number.isFinite(extra)) {
                    setDraft(String(Number(value.priceExtra)));
                    return;
                  }
                  if (extra === Number(value.priceExtra)) return;
                  void updatePriceAsync(line.id, value.id, extra);
                }}
              />
            ) : (
              <span className="font-mono tabular-nums text-foreground">
                {extra >= 0 ? "+" : "−"}
                {Math.abs(extra).toFixed(2)}
              </span>
            )}
          </label>
          <span
            className={cn(
              "font-mono text-sm tabular-nums",
              preview !== null && preview < 0
                ? "text-destructive"
                : "text-foreground",
            )}
          >
            = {preview === null ? "—" : money(preview, currency)}
            <span className="ml-1 text-xs text-muted-foreground">por pax</span>
          </span>
        </>
      ) : null}

      {canEdit ? (
        <Button
          type="button"
          variant="ghost"
          size="xs"
          onClick={() => (tiersAtRisk > 0 ? setRemoveOpen(true) : remove())}
          title="Quitar esta opción del tour"
          disabled={isDisabling}
        >
          <XIcon className="size-3.5" />
        </Button>
      ) : null}

      <ConfirmDialog
        open={removeOpen}
        onOpenChange={setRemoveOpen}
        title={`¿Quitar "${value.valueName ?? value.valueCode}"?`}
        description={`Se dejarán de aplicar los precios por tamaño de grupo de ${tiersAtRisk} combinación(es) que usan esta opción.`}
        confirmLabel="Quitar"
        cancelLabel="Cancelar"
        destructive
        isPending={isDisabling}
        onConfirm={remove}
      />
    </li>
  );
}
