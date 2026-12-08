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

import { tourCategoryPermissions } from "../../_constants/tour-category-permissions";
import {
  type TourCategoryResponse,
  tourCategoryDisplayName,
} from "../../_types/tour-category";
import { ActivateTourCategoryDialog } from "../activate-tour-category-dialog";
import { ArchiveTourCategoryDialog } from "../archive-tour-category-dialog";
import { DeleteTourCategoryDialog } from "../delete-tour-category-dialog";

type TourCategoriesTableActionsProps = {
  tourCategory: TourCategoryResponse;
};

export function TourCategoriesTableActions({
  tourCategory,
}: TourCategoriesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    tourCategoryPermissions.update.resource,
    tourCategoryPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    tourCategoryPermissions.archive.resource,
    tourCategoryPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tourCategoryPermissions.delete.resource,
    tourCategoryPermissions.delete.action,
  );
  const canView = canAccessPermission(
    tourCategoryPermissions.view.resource,
    tourCategoryPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/tours/labels/categories/${tourCategory.id}`;
  const label = tourCategoryDisplayName(tourCategory) ?? "categoría sin nombre";

  function handlePrefetch() {
    prefetch.tourCategory(tourCategory.id);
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
            {canArchive && tourCategory.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !tourCategory.isActive ? (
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

      <ArchiveTourCategoryDialog
        tourCategory={tourCategory}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateTourCategoryDialog
        tourCategory={tourCategory}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteTourCategoryDialog
        tourCategory={tourCategory}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
