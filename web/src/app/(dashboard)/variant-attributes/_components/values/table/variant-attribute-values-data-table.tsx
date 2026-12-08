"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo, useState } from "react";

import { DataTable } from "@/components/data-table/data-table";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { variantAttributePermissions } from "../../../_constants/variant-attribute-permissions";
import { useVariantAttributeValues } from "../../../_hooks/use-variant-attribute-values";
import { VariantAttributesFilters } from "../../table/variant-attributes-filters";
import { variantAttributeValuesColumns } from "./variant-attribute-values-columns";

type Props = {
  attributeId: string;
};

export function VariantAttributeValuesDataTable({ attributeId }: Props) {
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

  // Los valores llegan completos con el eje: búsqueda y estado en el cliente.
  const list = useVariantAttributeValues(attributeId);
  const [isActive, setIsActive] = useState<boolean | undefined>();
  const items = useMemo(
    () =>
      (list.data ?? []).filter(
        (value) => isActive === undefined || value.isActive === isActive,
      ),
    [list.data, isActive],
  );

  const columns = useMemo(() => variantAttributeValuesColumns(), []);

  return (
    <DataTable
      columns={columns}
      data={items}
      filterPlaceholder="Buscar valores..."
      isLoading={list.isLoading}
      strikethroughCondition={(value) => !value.isActive}
      filterGroupContent={
        <VariantAttributesFilters
          isActive={isActive}
          onIsActiveChange={setIsActive}
        />
      }
      hasActiveFilters={isActive !== undefined}
      onClearAll={() => setIsActive(undefined)}
      onClickRow={(value) => {
        if (canView)
          router.push(`/variant-attributes/${attributeId}/values/${value.id}`);
      }}
      toolbarActions={
        canCreate ? (
          <Button
            nativeButton={false}
            render={
              <Link href={`/variant-attributes/${attributeId}/values/new`} />
            }
          >
            <PlusIcon data-icon="inline-start" />
            Nuevo valor
          </Button>
        ) : null
      }
    />
  );
}
