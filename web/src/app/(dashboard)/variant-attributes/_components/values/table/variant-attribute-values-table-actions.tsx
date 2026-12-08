"use client";

import {
  ArchiveIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
} from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useAuthorization } from "@/hooks/use-authorization";

import { variantAttributePermissions } from "../../../_constants/variant-attribute-permissions";
import type { VariantAttributeValueResponse } from "../../../_types/variant-attribute";
import { ActivateVariantAttributeValueDialog } from "../activate-variant-attribute-value-dialog";
import { ArchiveVariantAttributeValueDialog } from "../archive-variant-attribute-value-dialog";

type Props = {
  value: VariantAttributeValueResponse;
};

export function VariantAttributeValuesTableActions({ value }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canUpdate = canAccessPermission(
    variantAttributePermissions.update.resource,
    variantAttributePermissions.update.action,
  );
  const canArchive = canAccessPermission(
    variantAttributePermissions.archive.resource,
    variantAttributePermissions.archive.action,
  );
  const canView = canAccessPermission(
    variantAttributePermissions.view.resource,
    variantAttributePermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const hasMutations = canUpdate || canArchive;
  const detailHref = `/variant-attributes/${value.variantAttributeId}/values/${value.id}`;
  const label = value.name ?? value.code;

  if (!hasMutations && !canView) return null;

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${label}`}
        onClick={(event) => event.stopPropagation()}
      >
        <EyeIcon />
      </Button>
    );
  }

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          onClick={(event) => event.stopPropagation()}
          render={
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={`Acciones de ${label}`}
            />
          }
        >
          <MoreHorizontalIcon />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          align="end"
          className="w-44"
          onClick={(event) => event.stopPropagation()}
        >
          <DropdownMenuGroup>
            <DropdownMenuLabel>Acciones</DropdownMenuLabel>
            {canView || canUpdate ? (
              <DropdownMenuItem render={<Link href={detailHref} />}>
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && value.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !value.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
        </DropdownMenuContent>
      </DropdownMenu>

      <ArchiveVariantAttributeValueDialog
        value={value}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateVariantAttributeValueDialog
        value={value}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
    </>
  );
}
