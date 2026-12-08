"use client";

import { ExternalLinkIcon } from "lucide-react";
import Link from "next/link";
import { supplierServicePermissions } from "@/app/(dashboard)/suppliers/_constants/supplier-service-permissions";
import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import { useServiceSuppliers } from "../_hooks/use-service-suppliers";

type Props = {
  serviceId: string;
};

export function ServiceSuppliersBand({ serviceId }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    supplierServicePermissions.view.resource,
    supplierServicePermissions.view.action,
  );

  const list = useServiceSuppliers(serviceId, canView);

  if (!canView) return null;

  const rows = list.data ?? [];

  return (
    <FormLayout className="mt-8">
      <FormBand
        title="Tarifario por Proveedor"
        description="Proveedores que venden este servicio y sus costos netos pactados."
      >
        {list.isLoading ? (
          <Skeleton className="h-16 rounded-xl" />
        ) : rows.length === 0 ? (
          <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
            Ningún proveedor tiene tarifario registrado para este servicio.
          </p>
        ) : (
          <div className="rounded-xl border border-border/60 overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-border/60 bg-muted/40 text-xs font-semibold text-muted-foreground uppercase">
                <tr>
                  <th className="px-4 py-3">Proveedor</th>
                  <th className="px-4 py-3">Categoría</th>
                  <th className="px-4 py-3 text-right">Costo Neto</th>
                  <th className="px-4 py-3 text-right">Acción</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border/60">
                {rows.map((row) => (
                  <tr key={row.supplierId} className="hover:bg-muted/20">
                    <td className="px-4 py-3 font-medium">
                      {row.supplierName ?? "Proveedor"}
                    </td>
                    <td className="px-4 py-3 text-xs text-muted-foreground">
                      <span className="inline-flex items-center gap-1.5">
                        {row.colorHex ? (
                          <span
                            className="size-2 rounded-full"
                            style={{ backgroundColor: row.colorHex }}
                          />
                        ) : null}
                        {row.categoryName ?? "—"}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-right font-medium">
                      {row.netCost} {row.currency}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Link
                        href={`/suppliers/${row.supplierId}`}
                        className="inline-flex items-center gap-1 text-xs text-primary hover:underline"
                      >
                        Ver ficha
                        <ExternalLinkIcon className="size-3" />
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </FormBand>
    </FormLayout>
  );
}
