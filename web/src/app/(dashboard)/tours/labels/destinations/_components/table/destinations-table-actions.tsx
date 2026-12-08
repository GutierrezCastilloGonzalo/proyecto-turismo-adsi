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

import { destinationPermissions } from "../../_constants/destination-permissions";
import {
  type DestinationResponse,
  destinationDisplayName,
} from "../../_types/destination";
import { ActivateDestinationDialog } from "../activate-destination-dialog";
import { ArchiveDestinationDialog } from "../archive-destination-dialog";
import { DeleteDestinationDialog } from "../delete-destination-dialog";

type DestinationsTableActionsProps = {
  destination: DestinationResponse;
};

export function DestinationsTableActions({
  destination,
}: DestinationsTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    destinationPermissions.update.resource,
    destinationPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    destinationPermissions.archive.resource,
    destinationPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    destinationPermissions.delete.resource,
    destinationPermissions.delete.action,
  );
  const canView = canAccessPermission(
    destinationPermissions.view.resource,
    destinationPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/tours/labels/destinations/${destination.id}`;
  const label = destinationDisplayName(destination) ?? "destino sin nombre";

  function handlePrefetch() {
    prefetch.destination(destination.id);
  }

  if (!hasMutations && !canView) {
    return null;
  }

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${label}`}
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
              <DropdownMenuItem
                render={<Link href={detailHref} />}
                onMouseEnter={handlePrefetch}
                onFocus={handlePrefetch}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && destination.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !destination.isActive ? (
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

      <ArchiveDestinationDialog
        destination={destination}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateDestinationDialog
        destination={destination}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteDestinationDialog
        destination={destination}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
