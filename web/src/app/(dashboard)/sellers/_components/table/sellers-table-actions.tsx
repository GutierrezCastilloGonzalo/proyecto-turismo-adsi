"use client";

import {
  ArchiveIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
  Trash2Icon,
} from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useAuthorization } from "@/hooks/use-authorization";

import { sellerPermissions } from "../../_constants/seller-permissions";
import type { SellerResponse } from "../../_types/seller";
import { ActivateSellerDialog } from "../activate-seller-dialog";
import { ArchiveSellerDialog } from "../archive-seller-dialog";
import { DeleteSellerDialog } from "../delete-seller-dialog";

type SellersTableActionsProps = {
  seller: SellerResponse;
};

export function SellersTableActions({ seller }: SellersTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();
  const canUpdate = canAccessPermission(
    sellerPermissions.update.resource,
    sellerPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    sellerPermissions.archive.resource,
    sellerPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    sellerPermissions.delete.resource,
    sellerPermissions.delete.action,
  );
  const canView = canAccessPermission(
    sellerPermissions.view.resource,
    sellerPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/sellers/${seller.id}`;
  const handlePrefetch = () => prefetch.seller(seller.id);

  if (!hasMutations && !canView) return null;

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${seller.displayName}`}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={handlePrefetch}
        onFocus={handlePrefetch}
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
              aria-label={`Acciones de ${seller.displayName}`}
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
              <DropdownMenuItem
                render={<Link href={detailHref} />}
                onMouseEnter={handlePrefetch}
                onFocus={handlePrefetch}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && seller.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !seller.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
          {canDelete ? (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuGroup>
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => setDeleteOpen(true)}
                >
                  <Trash2Icon />
                  Eliminar
                </DropdownMenuItem>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

      <ArchiveSellerDialog
        seller={seller}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateSellerDialog
        seller={seller}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteSellerDialog
        seller={seller}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
