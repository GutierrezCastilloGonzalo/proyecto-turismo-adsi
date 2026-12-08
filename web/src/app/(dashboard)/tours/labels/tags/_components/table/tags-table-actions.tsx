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

import { tagPermissions } from "../../_constants/tag-permissions";
import { type TagResponse, tagDisplayName } from "../../_types/tag";
import { ActivateTagDialog } from "../activate-tag-dialog";
import { ArchiveTagDialog } from "../archive-tag-dialog";
import { DeleteTagDialog } from "../delete-tag-dialog";

type TagsTableActionsProps = {
  tag: TagResponse;
};

export function TagsTableActions({ tag }: TagsTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    tagPermissions.update.resource,
    tagPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    tagPermissions.archive.resource,
    tagPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    tagPermissions.delete.resource,
    tagPermissions.delete.action,
  );
  const canView = canAccessPermission(
    tagPermissions.view.resource,
    tagPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/tours/labels/tags/${tag.id}`;
  const label = tagDisplayName(tag) ?? "palabra clave sin nombre";

  function handlePrefetch() {
    prefetch.tag(tag.id);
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
            {canArchive && tag.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !tag.isActive ? (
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

      <ArchiveTagDialog
        tag={tag}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateTagDialog
        tag={tag}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteTagDialog
        tag={tag}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
