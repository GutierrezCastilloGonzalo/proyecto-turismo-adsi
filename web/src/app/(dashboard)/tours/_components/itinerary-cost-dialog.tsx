"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";
import { useServiceSuppliers } from "@/app/(dashboard)/services/_hooks/use-service-suppliers";
import { useServicesWithSupplierRatesSearch } from "@/app/(dashboard)/suppliers/_hooks/use-services-with-supplier-rates-search";
import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";
import {
  useCreateItineraryCost,
  useUpdateItineraryCost,
} from "../_hooks/use-itinerary-costs";
import {
  BILLING_UNIT_OPTIONS,
  billingUnitHelp,
  type ItineraryCostFormValues,
  itineraryCostSchema,
  requiresQuantityInput,
  toCreateItineraryCostBody,
  toUpdateItineraryCostBody,
} from "../_schemas/itinerary-cost-schema";

type ItineraryCostResponse = components["schemas"]["ItineraryCostResponse"];

/** Lo que el formulario necesita para editar: sirve tanto para la plantilla como para el paquete. */
export type EditableItineraryCost = Pick<
  ItineraryCostResponse,
  | "id"
  | "serviceId"
  | "supplierId"
  | "billingUnit"
  | "quantity"
  | "unitPrice"
  | "currencyId"
>;

type Props = {
  itineraryId: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  costToEdit?: EditableItineraryCost | null;
  /**
   * Quien guarda. Por defecto es el costo de plantilla del tour; el itinerario
   * del paquete pasa el suyo — el formulario y sus reglas son los mismos.
   */
  onSubmit?: (
    values: ItineraryCostFormValues,
    editing: EditableItineraryCost | null,
  ) => Promise<void>;
};

const DEFAULT_VALUES: ItineraryCostFormValues = {
  serviceId: "",
  supplierId: "",
  billingUnit: "PER_PERSON",
  quantity: 1,
  unitPrice: "",
  currencyId: "",
};

export function ItineraryCostDialog({
  itineraryId,
  open,
  onOpenChange,
  costToEdit,
  onSubmit,
}: Props) {
  const amountId = useId();

  const isEditing = Boolean(costToEdit);
  const { createItineraryCostAsync, isPending: isCreating } =
    useCreateItineraryCost(itineraryId);
  const { updateItineraryCostAsync, isPending: isUpdating } =
    useUpdateItineraryCost();
  const isPending = isCreating || isUpdating;

  const serviceSearch = useServicesWithSupplierRatesSearch({ enabled: open });

  const wantsDefaultCurrency = open && !isEditing;
  const defaultPenQuery = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: {
        query: { Page: 1, PageSize: 1, Search: "PEN", IsActive: true },
      },
    },
    { enabled: wantsDefaultCurrency },
  );
  const defaultPenId = defaultPenQuery.data?.items?.[0]?.id;

  const form = useForm<ItineraryCostFormValues>({
    resolver: zodResolver(itineraryCostSchema),
    defaultValues: DEFAULT_VALUES,
  });

  const billingUnit = form.watch("billingUnit");
  const serviceId = form.watch("serviceId");
  const supplierId = form.watch("supplierId");

  const supplierRatesQuery = useServiceSuppliers(
    serviceId,
    open && Boolean(serviceId),
  );
  const supplierRates = useMemo(
    () => supplierRatesQuery.data ?? [],
    [supplierRatesQuery.data],
  );
  const selectedSupplierRate =
    supplierRates.find((row) => row.supplierId === supplierId) ?? null;
  // Los montos vienen del tarifario de compra: mientras el proveedor elegido siga siendo uno de
  // los que factura este servicio, monto y moneda reflejan exactamente esa tarifa.
  const isSupplierRateLocked = Boolean(selectedSupplierRate);

  useEffect(() => {
    if (costToEdit) {
      form.reset({
        serviceId: costToEdit.serviceId,
        supplierId: costToEdit.supplierId ?? "",
        billingUnit:
          costToEdit.billingUnit as ItineraryCostFormValues["billingUnit"],
        quantity: Number(costToEdit.quantity ?? 1),
        unitPrice:
          costToEdit.unitPrice === null || costToEdit.unitPrice === undefined
            ? ""
            : Number(costToEdit.unitPrice),
        currencyId: costToEdit.currencyId ?? "",
      });
    } else {
      form.reset(DEFAULT_VALUES);
    }
  }, [costToEdit, form]);

  useEffect(() => {
    if (costToEdit || billingUnit === "FREE" || form.getValues("currencyId"))
      return;
    if (defaultPenId) form.setValue("currencyId", defaultPenId);
  }, [defaultPenId, costToEdit, billingUnit, form]);

  useEffect(() => {
    if (!requiresQuantityInput(billingUnit)) {
      form.setValue("quantity", 1);
    }
    if (billingUnit === "FREE") {
      form.setValue("unitPrice", "");
      form.setValue("currencyId", "");
    }
  }, [billingUnit, form]);

  // Un solo proveedor factura este servicio: no hay nada que elegir, se carga solo. No aplica a
  // Gratis: ese monto/moneda ni se muestran ni se envían.
  useEffect(() => {
    if (!open || billingUnit === "FREE" || supplierRates.length !== 1) return;
    const only = supplierRates[0];
    if (form.getValues("supplierId") === only.supplierId) return;
    form.setValue("supplierId", only.supplierId, { shouldValidate: true });
    form.setValue("unitPrice", Number(only.netCost), { shouldValidate: true });
    form.setValue("currencyId", only.currencyId, { shouldValidate: true });
  }, [open, billingUnit, supplierRates, form]);

  const handleServiceChange = (id: string | null) => {
    form.setValue("serviceId", id ?? "");
    form.setValue("supplierId", "");
    form.setValue("quantity", 1);
    form.setValue("unitPrice", "");
    form.setValue("currencyId", "");
  };

  const handleSupplierRateChange = (supplierRateSupplierId: string) => {
    const rate = supplierRates.find(
      (row) => row.supplierId === supplierRateSupplierId,
    );
    if (!rate) return;
    form.setValue("supplierId", rate.supplierId, { shouldValidate: true });
    form.setValue("unitPrice", Number(rate.netCost), { shouldValidate: true });
    form.setValue("currencyId", rate.currencyId, { shouldValidate: true });
  };

  const handleSubmit = async (values: ItineraryCostFormValues) => {
    if (onSubmit) {
      await onSubmit(values, costToEdit ?? null);
    } else if (isEditing && costToEdit) {
      await updateItineraryCostAsync(
        costToEdit.id,
        toUpdateItineraryCostBody(values),
      );
    } else {
      await createItineraryCostAsync(toCreateItineraryCostBody(values));
    }
    form.reset(DEFAULT_VALUES);
    onOpenChange(false);
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>
            {isEditing
              ? "Editar costo de itinerario"
              : "Nuevo costo de itinerario"}
          </DialogTitle>
          <DialogDescription>
            Define el servicio, proveedor y forma de cobro para este día del
            itinerario.
          </DialogDescription>
        </DialogHeader>

        <form
          onSubmit={form.handleSubmit(handleSubmit)}
          className="space-y-4 py-2"
        >
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Controller
              name="serviceId"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Servicio</FieldLabel>
                  <AsyncSearchPicker
                    value={field.value || null}
                    onValueChange={handleServiceChange}
                    items={serviceSearch.items}
                    onSearchChange={serviceSearch.onSearchChange}
                    onLoadMore={() => void serviceSearch.fetchNextPage()}
                    hasNextPage={serviceSearch.hasNextPage}
                    isLoading={serviceSearch.isLoading}
                    isFetchingNextPage={serviceSearch.isFetchingNextPage}
                    selectedLabel={
                      serviceSearch.items.find((i) => i.id === field.value)
                        ?.label
                    }
                    placeholder="Buscar servicio…"
                    allowClear={false}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                  <p className="text-xs text-muted-foreground">
                    Solo se listan servicios con tarifa de compra registrada con
                    al menos un proveedor.
                  </p>
                </Field>
              )}
            />

            <Field>
              <FieldLabel>Proveedor</FieldLabel>
              {!serviceId ? (
                <p className="flex h-9 items-center text-sm text-muted-foreground">
                  Selecciona un servicio primero
                </p>
              ) : supplierRatesQuery.isLoading ? (
                <p className="flex h-9 items-center text-sm text-muted-foreground">
                  Cargando proveedores…
                </p>
              ) : supplierRates.length === 0 ? (
                <p className="flex h-9 items-center text-sm text-muted-foreground">
                  Sin proveedores con tarifa vigente para este servicio
                </p>
              ) : supplierRates.length === 1 ? (
                <p className="flex h-9 items-center rounded-md border border-input bg-muted/40 px-3 text-sm">
                  {supplierRates[0].supplierName ?? "Proveedor"}
                </p>
              ) : (
                <Select
                  items={supplierRates.map((rate) => ({
                    value: rate.supplierId,
                    label: rate.supplierName ?? "Proveedor",
                  }))}
                  value={supplierId}
                  onValueChange={(val) => {
                    if (val) handleSupplierRateChange(val);
                  }}
                >
                  <SelectTrigger className="w-full">
                    <SelectValue placeholder="Selecciona un proveedor" />
                  </SelectTrigger>
                  <SelectContent>
                    {supplierRates.map((rate) => (
                      <SelectItem key={rate.supplierId} value={rate.supplierId}>
                        {rate.supplierName ?? "Proveedor"} — {rate.netCost}{" "}
                        {rate.currency}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              )}
            </Field>
          </div>

          <Controller
            name="billingUnit"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel>Unidad comercial</FieldLabel>
                <Select
                  items={BILLING_UNIT_OPTIONS}
                  value={field.value}
                  onValueChange={(val) => {
                    if (val) field.onChange(val);
                  }}
                >
                  <SelectTrigger className="w-full">
                    <SelectValue placeholder="Unidad comercial" />
                  </SelectTrigger>
                  <SelectContent>
                    {BILLING_UNIT_OPTIONS.map((opt) => (
                      <SelectItem key={opt.value} value={opt.value}>
                        {opt.label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
                <p className="text-xs text-muted-foreground">
                  {billingUnitHelp(billingUnit)}
                </p>
              </Field>
            )}
          />

          {billingUnit === "FREE" ? null : (
            <div
              className={
                requiresQuantityInput(billingUnit)
                  ? "grid grid-cols-3 gap-4"
                  : "grid grid-cols-2 gap-4"
              }
            >
              {requiresQuantityInput(billingUnit) ? (
                <Controller
                  name="quantity"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={amountId}>Cantidad</FieldLabel>
                      <Input
                        id={amountId}
                        type="number"
                        step="0.01"
                        min={0}
                        {...field}
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              ) : null}
              <Controller
                name="unitPrice"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel>Precio unitario</FieldLabel>
                    <Input
                      type="number"
                      step="0.01"
                      min={0}
                      {...field}
                      disabled={isSupplierRateLocked}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                    {isSupplierRateLocked ? (
                      <p className="text-xs text-muted-foreground">
                        Tarifa del proveedor seleccionado
                      </p>
                    ) : null}
                  </Field>
                )}
              />

              <Controller
                name="currencyId"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <CurrencySearchField
                      label="Moneda"
                      value={field.value || null}
                      onValueChange={(id) => field.onChange(id ?? "")}
                      disabled={isSupplierRateLocked}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </div>
          )}

          <DialogFooter className="pt-2">
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isPending}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={isPending}>
              {isPending ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              {isEditing ? "Guardar cambios" : "Crear costo"}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
