"use client";

import { Loader2Icon, SearchIcon } from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { Checkbox } from "@/components/ui/checkbox";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

import { useActiveRoles } from "../_hooks/use-active-roles";
import type { RoleDto } from "../_types/user";

type PinnedRole = Pick<RoleDto, "id" | "name"> & {
  description?: string | null;
};

type UserRolesPickerProps = {
  value: string[];
  onChange: (roleIds: string[]) => void;
  /** Roles ya asignados (p. ej. al editar) para mostrarlos aunque no estén en la página actual. */
  pinnedRoles?: PinnedRole[];
  disabled?: boolean;
  "aria-invalid"?: boolean;
};

export function UserRolesPicker({
  value,
  onChange,
  pinnedRoles = [],
  disabled,
  "aria-invalid": ariaInvalid,
}: UserRolesPickerProps) {
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const listRef = useRef<HTMLDivElement>(null);
  const sentinelRef = useRef<HTMLDivElement>(null);
  const selectedMetaRef = useRef<Map<string, PinnedRole>>(new Map());

  const debouncedSetSearch = useDebouncedCallback((next: string) => {
    setSearch(next);
  }, 300);

  const {
    roles,
    isLoading,
    isFetching,
    isFetchingNextPage,
    isError,
    hasNextPage,
    fetchNextPage,
    total,
  } = useActiveRoles({
    search,
    enabled: !disabled,
  });

  // Conserva metadata de roles marcados para chips / pinned.
  useEffect(() => {
    for (const role of [...pinnedRoles, ...roles]) {
      selectedMetaRef.current.set(role.id, {
        id: role.id,
        name: role.name,
        description: role.description,
      });
    }
  }, [pinnedRoles, roles]);

  const selectedSet = useMemo(() => new Set(value), [value]);

  const selectedRoles = useMemo(() => {
    const map = new Map<string, PinnedRole>();
    for (const role of pinnedRoles) {
      map.set(role.id, {
        id: role.id,
        name: role.name,
        description: role.description,
      });
    }
    for (const role of roles) {
      map.set(role.id, {
        id: role.id,
        name: role.name,
        description: role.description,
      });
    }
    for (const [id, role] of selectedMetaRef.current) {
      if (!map.has(id)) map.set(id, role);
    }
    return value
      .map((id) => map.get(id))
      .filter((role): role is PinnedRole => Boolean(role));
  }, [value, pinnedRoles, roles]);

  function toggle(role: PinnedRole, checked: boolean) {
    selectedMetaRef.current.set(role.id, role);
    if (checked) {
      if (selectedSet.has(role.id)) return;
      onChange([...value, role.id]);
      return;
    }
    onChange(value.filter((id) => id !== role.id));
  }

  // Infinite scroll: carga la siguiente página al llegar al final.
  useEffect(() => {
    if (disabled || !hasNextPage || isFetchingNextPage) return;

    const root = listRef.current;
    const sentinel = sentinelRef.current;
    if (!root || !sentinel) return;

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting) {
          void fetchNextPage();
        }
      },
      { root, rootMargin: "0px 0px 120px 0px", threshold: 0 },
    );
    observer.observe(sentinel);
    return () => observer.disconnect();
  }, [disabled, hasNextPage, isFetchingNextPage, fetchNextPage]);

  // Solo la lista carga: el input de búsqueda nunca se desmonta (evita perder foco).
  const isListLoading = isLoading || (isFetching && !isFetchingNextPage);
  const showInitialError = isError && roles.length === 0 && !isFetching;

  return (
    <div
      className={cn(
        "space-y-3 rounded-lg border p-2",
        ariaInvalid && "border-destructive ring-3 ring-destructive/20",
      )}
    >
      <div className="relative">
        <SearchIcon className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input
          value={searchInput}
          disabled={disabled}
          placeholder="Buscar roles..."
          className="pl-8"
          autoComplete="off"
          onChange={(event) => {
            const next = event.target.value;
            setSearchInput(next);
            debouncedSetSearch(next);
          }}
        />
        {isListLoading ? (
          <Loader2Icon className="absolute top-1/2 right-2.5 size-3.5 -translate-y-1/2 animate-spin text-muted-foreground" />
        ) : null}
      </div>

      {selectedRoles.length > 0 ? (
        <div className="space-y-1.5 border-b pb-2">
          <p className="px-1 text-xs text-muted-foreground">
            Seleccionados ({selectedRoles.length})
          </p>
          <div className="max-h-28 space-y-1 overflow-y-auto">
            {selectedRoles.map((role) => (
              <label
                key={`selected-${role.id}`}
                className={cn(
                  "flex cursor-pointer items-start gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-muted/60",
                  disabled && "pointer-events-none opacity-50",
                )}
              >
                <Checkbox
                  checked
                  disabled={disabled}
                  onCheckedChange={(next) => toggle(role, next === true)}
                  className="mt-0.5"
                />
                <span className="min-w-0">
                  <span className="font-medium">{role.name}</span>
                  {role.description ? (
                    <span className="mt-0.5 block text-xs text-muted-foreground">
                      {role.description}
                    </span>
                  ) : null}
                </span>
              </label>
            ))}
          </div>
        </div>
      ) : null}

      <div ref={listRef} className="max-h-56 space-y-1 overflow-y-auto">
        {showInitialError ? (
          <p className="px-2 py-4 text-center text-sm text-destructive">
            No se pudieron cargar los roles.
          </p>
        ) : isLoading && roles.length === 0 ? (
          <div className="space-y-2 p-2">
            <Skeleton className="h-5 w-40" />
            <Skeleton className="h-5 w-48" />
            <Skeleton className="h-5 w-36" />
          </div>
        ) : roles.length === 0 ? (
          <p className="px-2 py-4 text-center text-sm text-muted-foreground">
            {search
              ? "No hay roles que coincidan con la búsqueda."
              : "No hay roles activos disponibles."}
          </p>
        ) : (
          roles.map((role) => {
            const checked = selectedSet.has(role.id);
            // Evita duplicar filas ya listadas arriba como seleccionados.
            if (checked) return null;
            return (
              <label
                key={role.id}
                className={cn(
                  "flex cursor-pointer items-start gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-muted/60",
                  disabled && "pointer-events-none opacity-50",
                )}
              >
                <Checkbox
                  checked={checked}
                  disabled={disabled}
                  onCheckedChange={(next) =>
                    toggle(
                      {
                        id: role.id,
                        name: role.name,
                        description: role.description,
                      },
                      next === true,
                    )
                  }
                  className="mt-0.5"
                />
                <span className="min-w-0">
                  <span className="font-medium">{role.name}</span>
                  {role.description ? (
                    <span className="mt-0.5 block text-xs text-muted-foreground">
                      {role.description}
                    </span>
                  ) : null}
                </span>
              </label>
            );
          })
        )}

        <div ref={sentinelRef} className="h-1" />

        {isFetchingNextPage ? (
          <div className="flex items-center justify-center gap-2 py-2 text-xs text-muted-foreground">
            <Loader2Icon className="size-3.5 animate-spin" />
            Cargando más…
          </div>
        ) : null}

        {!hasNextPage && (roles.length > 0 || total > 0) && !isListLoading ? (
          <p className="px-2 py-1 text-center text-[11px] text-muted-foreground">
            {search
              ? `${roles.length} resultado${roles.length === 1 ? "" : "s"}`
              : `Cargados ${roles.length} de ${total}`}
          </p>
        ) : null}
      </div>
    </div>
  );
}
