"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon, Trash2Icon } from "lucide-react";
import { useEffect, useId } from "react";
import { Controller, useForm } from "react-hook-form";
import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { CurrencySearchField } from "@/components/common/currency-search-field";
import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import { backend } from "@/lib/api";

import { supplierServicePermissions } from "../_constants/supplier-service-permissions";
import { useServicesSearch } from "../_hooks/use-services-search";
import {
  useCreateSupplierService,
  useDeleteSupplierService,
  useSupplierServices,
} from "../_hooks/use-supplier-services";
import {
  type CreateSupplierServiceFormValues,
  createSupplierServiceSchema,
  toCreateSupplierServiceBody,
} from "../_schemas/supplier-service-schema";

type Props = {
  supplierId: string;
  isView: boolean;
};

export function SupplierPurchaseRatesBand({ supplierId, isView }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    supplierServicePermissions.view.resource,
    supplierServicePermissions.view.action,
  );
  const canCreate = canAccessPermission(
    supplierServicePermissions.create.resource,
    supplierServicePermissions.create.action,
  );
  const canDelete = canAccessPermission(
    supplierServicePermissions.delete.resource,
    supplierServicePermissions.delete.action,
  );

  const list = useSupplierServices(supplierId, canView);
  const { createAsync, isPending: isCreating } =
    useCreateSupplierService(supplierId);
  const { deleteAsync, isPending: isDeleting } =
    useDeleteSupplierService(supplierId);
  const search = useServicesSearch({ enabled: canCreate && !isView });
  const defaultPenQuery = backend.useQuery(
    "get",
    "/api/currencies",
    {
      params: {
        query: { Page: 1, PageSize: 1, Search: "PEN", IsActive: true },
      },
    },
    { enabled: canCreate && !isView },
  );
  const defaultPenId = defaultPenQuery.data?.items?.[0]?.id;

  const costId = useId();
  const form = useForm<CreateSupplierServiceFormValues>({
    resolver: zodResolver(createSupplierServiceSchema),
    defaultValues: { serviceId: "", netCost: 0, currencyId: "" },
  });

  useEffect(() => {
    if (form.getValues("currencyId")) return;
    if (defaultPenId) form.setValue("currencyId", defaultPenId);
  }, [defaultPenId, form]);

  if (!canView) return null;

  const rows = list.data ?? [];

  return (
    <FormLayout className="mt-8">
      <FormBand
        title="Tarifario de compra"
        description="Costo neto pactado por servicio. Un servicio solo una vez por proveedor."
      >
        {list.isLoading ? (
          <Skeleton className="h-16 rounded-xl" />
        ) : rows.length === 0 ? (
          <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
            Todavía no hay tarifas de compra.
          </p>
        ) : (
          <ul className="space-y-2">
            {rows.map((row) => (
              <li
                key={row.serviceId}
                className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-border/60 px-3 py-2.5"
              >
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium">
                    {row.serviceName ?? "Servicio"}
                  </p>
                  <p className="text-xs text-muted-foreground">
                    {row.netCost} {row.currency}
                  </p>
                </div>
                {canDelete && !isView ? (
                  <Button
                    type="button"
                    variant="ghost"
                    size="xs"
                    disabled={isDeleting}
                    onClick={() => void deleteAsync(row.serviceId)}
                  >
                    <Trash2Icon className="size-3.5" />
                    Quitar
                  </Button>
                ) : null}
              </li>
            ))}
          </ul>
        )}

        {canCreate && !isView ? (
          <form
            className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_7rem_minmax(8rem,10rem)_auto] sm:items-end"
            onSubmit={form.handleSubmit(async (values) => {
              await createAsync(toCreateSupplierServiceBody(values));
              form.reset({
                serviceId: "",
                netCost: 0,
                currencyId: defaultPenId ?? "",
              });
            })}
          >
            <Controller
              name="serviceId"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Servicio</FieldLabel>
                  <AsyncSearchPicker
                    value={field.value || null}
                    onValueChange={(id) => field.onChange(id ?? "")}
                    items={search.items}
                    onSearchChange={search.onSearchChange}
                    onLoadMore={() => void search.fetchNextPage()}
                    hasNextPage={search.hasNextPage}
                    isLoading={search.isLoading}
                    isFetchingNextPage={search.isFetchingNextPage}
                    selectedLabel={
                      search.items.find((i) => i.id === field.value)?.label
                    }
                    placeholder="Buscar servicio…"
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="netCost"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={costId}>Costo</FieldLabel>
                  <Input
                    id={costId}
                    type="number"
                    step="0.01"
                    min={0}
                    {...field}
                    onChange={(e) =>
                      field.onChange(
                        e.target.value === "" ? 0 : Number(e.target.value),
                      )
                    }
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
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
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Button type="submit" disabled={isCreating} className="sm:mb-0.5">
              {isCreating ? (
                <Loader2Icon className="size-4 animate-spin" />
              ) : null}
              Agregar
            </Button>
          </form>
        ) : null}
      </FormBand>
    </FormLayout>
  );
}
