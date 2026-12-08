"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo, useState } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { variantAttributePermissions } from "../../_constants/variant-attribute-permissions";
import { useVariantAttributes } from "../../_hooks/use-variant-attributes";
import { variantAttributesColumns } from "./variant-attributes-columns";
import { VariantAttributesFilters } from "./variant-attributes-filters";

export function VariantAttributesDataTable() {
  const router = useRouter();
  const { canAccessPermission } = useAuthorization();
  const canCreate = canAccessPermission(
    variantAttributePermissions.create.resource,
    variantAttributePermissions.create.action,
  );
  const canView = canAccessPermission(
    variantAttributePermissions.view.resource,
    variantAttributePermissions.view.action,
  );

  // El backend devuelve el catálogo entero sin paginar: búsqueda y filtro
  // de estado se resuelven en el cliente.
  const list = useVariantAttributes();
  const [isActive, setIsActive] = useState<boolean | undefined>();
  const items = useMemo(
    () =>
      (list.data ?? []).filter(
        (attribute) =>
          isActive === undefined || attribute.isActive === isActive,
      ),
    [list.data, isActive],
  );

  const columns = useMemo(() => variantAttributesColumns(), []);

  return (
    <DataTable
      columns={columns}
      data={items}
      filterPlaceholder="Buscar ejes..."
      isLoading={list.isLoading}
      strikethroughCondition={(attribute) => !attribute.isActive}
      filterGroupContent={
        <VariantAttributesFilters
          isActive={isActive}
          onIsActiveChange={setIsActive}
        />
      }
      hasActiveFilters={isActive !== undefined}
      onClearAll={() => setIsActive(undefined)}
      onClickRow={(attribute) => {
        if (canView) router.push(`/variant-attributes/${attribute.id}`);
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={<Link href="/variant-attributes/new" />}
          >
            <PlusIcon data-icon="inline-start" />
            Nuevo eje
          </Button>
        ) : null
      }
    />
  );
}
