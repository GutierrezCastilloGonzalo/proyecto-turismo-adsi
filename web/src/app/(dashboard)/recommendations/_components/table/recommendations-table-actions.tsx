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

import { recommendationPermissions } from "../../_constants/recommendation-permissions";
import {
  type RecommendationResponse,
  recommendationDisplayName,
} from "../../_types/recommendation";
import { ActivateRecommendationDialog } from "../activate-recommendation-dialog";
import { ArchiveRecommendationDialog } from "../archive-recommendation-dialog";
import { DeleteRecommendationDialog } from "../delete-recommendation-dialog";

type RecommendationsTableActionsProps = {
  recommendation: RecommendationResponse;
};

export function RecommendationsTableActions({
  recommendation,
}: RecommendationsTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    recommendationPermissions.update.resource,
    recommendationPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    recommendationPermissions.archive.resource,
    recommendationPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    recommendationPermissions.delete.resource,
    recommendationPermissions.delete.action,
  );
  const canView = canAccessPermission(
    recommendationPermissions.view.resource,
    recommendationPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/recommendations/${recommendation.id}`;
  const label =
    recommendationDisplayName(recommendation) ?? "recomendación sin nombre";

  function handlePrefetch() {
    prefetch.recommendation(recommendation.id);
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
            {canArchive && recommendation.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !recommendation.isActive ? (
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

      <ArchiveRecommendationDialog
        recommendation={recommendation}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateRecommendationDialog
        recommendation={recommendation}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteRecommendationDialog
        recommendation={recommendation}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
