"use client";

import { ChevronDownIcon, SearchIcon } from "lucide-react";
import { useMemo, useState } from "react";

import { Checkbox } from "@/components/ui/checkbox";
import {
  Collapsible,
  CollapsibleContent,
  CollapsibleTrigger,
} from "@/components/ui/collapsible";
import { Input } from "@/components/ui/input";
import { ScrollArea } from "@/components/ui/scroll-area";
import { Skeleton } from "@/components/ui/skeleton";
import { PERMISSION_MODULES_CATALOG } from "@/lib/static-data";
import { cn } from "@/lib/utils";

import type {
  PermissionModuleDescriptorDto,
  ResourceDefinitionDto,
  RolePermissionInput,
} from "../_types/role";

type RolePermissionsPickerProps = {
  catalog: ResourceDefinitionDto[] | undefined;
  modulesCatalog: PermissionModuleDescriptorDto[] | undefined;
  value: RolePermissionInput[];
  onChange: (next: RolePermissionInput[]) => void;
  isLoading?: boolean;
  disabled?: boolean;
  className?: string;
};

type PermissionItem = {
  resource: string;
  action: string;
  key: string;
  resourceDisplayName: string;
  resourceDescription: string | null;
  actionDisplayName: string;
  actionDescription: string | null;
};

type ResourceGroup = {
  resource: string;
  displayName: string;
  description: string | null;
  items: PermissionItem[];
};

type ModuleGroup = {
  id: string;
  label: string;
  description: string | null;
  resources: ResourceGroup[];
};

function permissionKey(resource: string, action: string) {
  return `${resource}:${action}`;
}

function normalize(text: string) {
  return text
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLowerCase();
}

function buildPermissionItems(
  catalog: ResourceDefinitionDto[],
): PermissionItem[] {
  return catalog.flatMap((resource) =>
    (resource.actions ?? []).map((action) => ({
      resource: resource.resource,
      action: action.action,
      key: permissionKey(resource.resource, action.action),
      resourceDisplayName: resource.displayName || resource.resource,
      resourceDescription: resource.description,
      actionDisplayName: action.displayName || action.action,
      actionDescription: action.description,
    })),
  );
}

function groupByModules(
  items: PermissionItem[],
  catalogModules: PermissionModuleDescriptorDto[],
): ModuleGroup[] {
  const resourcesMap = new Map<string, ResourceGroup>();

  for (const item of items) {
    const existing = resourcesMap.get(item.resource);
    if (existing) {
      existing.items.push(item);
      continue;
    }
    resourcesMap.set(item.resource, {
      resource: item.resource,
      displayName: item.resourceDisplayName,
      description: item.resourceDescription,
      items: [item],
    });
  }

  const assigned = new Set<string>();
  const modules: ModuleGroup[] = [];

  const sortedCatalogModules = [...catalogModules].sort(
    (a, b) => Number(a.order) - Number(b.order),
  );

  for (const mod of sortedCatalogModules) {
    const resources = mod.resources
      .map((resourceName) => resourcesMap.get(resourceName))
      .filter((group): group is ResourceGroup => Boolean(group));

    for (const resource of resources) {
      assigned.add(resource.resource);
    }

    if (resources.length > 0) {
      modules.push({
        id: mod.id,
        label: mod.label,
        description: mod.description,
        resources,
      });
    }
  }

  const orphans = [...resourcesMap.values()].filter(
    (group) => !assigned.has(group.resource),
  );

  if (orphans.length > 0) {
    modules.push({
      id: "other",
      label: "Otros",
      description: "Permisos sin módulo asignado",
      resources: orphans,
    });
  }

  return modules;
}

function matchesQuery(item: PermissionItem, query: string) {
  if (!query) return true;
  const haystack = normalize(
    [
      item.key,
      item.resource,
      item.action,
      item.resourceDisplayName,
      item.resourceDescription ?? "",
      item.actionDisplayName,
      item.actionDescription ?? "",
    ].join(" "),
  );
  return haystack.includes(query);
}

export function RolePermissionsPicker({
  catalog,
  modulesCatalog,
  value,
  onChange,
  isLoading = false,
  disabled = false,
  className,
}: RolePermissionsPickerProps) {
  const [search, setSearch] = useState("");

  const selectedKeys = useMemo(
    () => new Set(value.map((p) => permissionKey(p.resource, p.action))),
    [value],
  );

  const allItems = useMemo(
    () => buildPermissionItems(catalog ?? []),
    [catalog],
  );

  const filteredItems = useMemo(() => {
    const query = normalize(search.trim());
    return allItems.filter((item) => matchesQuery(item, query));
  }, [allItems, search]);

  const resolvedModules = useMemo((): PermissionModuleDescriptorDto[] => {
    if (modulesCatalog && modulesCatalog.length > 0) {
      return modulesCatalog;
    }
    return PERMISSION_MODULES_CATALOG.modules.map((mod) => ({
      id: mod.id,
      label: mod.label,
      description: mod.description,
      order: mod.order,
      iconKey: null,
      routeKey: null,
      resources: [...mod.resources],
    }));
  }, [modulesCatalog]);

  const modules = useMemo(
    () => groupByModules(filteredItems, resolvedModules),
    [filteredItems, resolvedModules],
  );

  const totalCount = allItems.length;
  const selectedCount = selectedKeys.size;
  const filteredSelectedCount = filteredItems.filter((item) =>
    selectedKeys.has(item.key),
  ).length;

  function setSelected(nextKeys: Set<string>) {
    const next = allItems
      .filter((item) => nextKeys.has(item.key))
      .map((item) => ({ resource: item.resource, action: item.action }));
    onChange(next);
  }

  function togglePermission(item: PermissionItem, checked: boolean) {
    const next = new Set(selectedKeys);
    if (checked) next.add(item.key);
    else next.delete(item.key);
    setSelected(next);
  }

  function toggleResource(group: ResourceGroup, checked: boolean) {
    const next = new Set(selectedKeys);
    for (const item of group.items) {
      if (checked) next.add(item.key);
      else next.delete(item.key);
    }
    setSelected(next);
  }

  function toggleFiltered(checked: boolean) {
    const next = new Set(selectedKeys);
    for (const item of filteredItems) {
      if (checked) next.add(item.key);
      else next.delete(item.key);
    }
    setSelected(next);
  }

  if (isLoading) {
    return (
      <div className={cn("space-y-3 rounded-xl border p-4", className)}>
        <Skeleton className="h-9 w-full" />
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-24 w-full" />
      </div>
    );
  }

  if (!catalog || catalog.length === 0) {
    return (
      <div
        className={cn(
          "rounded-xl border border-dashed p-6 text-center text-sm text-muted-foreground",
          className,
        )}
      >
        No hay permisos disponibles en el catálogo.
      </div>
    );
  }

  const allFilteredSelected =
    filteredItems.length > 0 && filteredSelectedCount === filteredItems.length;
  const someFilteredSelected =
    filteredSelectedCount > 0 && filteredSelectedCount < filteredItems.length;

  return (
    <div className={cn("overflow-hidden rounded-xl border", className)}>
      <div className="space-y-3 border-b bg-muted/30 p-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <p className="text-sm font-medium">Permisos</p>
            <p className="text-xs text-muted-foreground">
              {selectedCount} de {totalCount} seleccionados
              {search.trim()
                ? ` · ${filteredSelectedCount} visibles seleccionados`
                : null}
            </p>
          </div>
          {filteredItems.length > 0 ? (
            <label className="flex cursor-pointer items-center gap-2 text-sm">
              <Checkbox
                checked={allFilteredSelected}
                indeterminate={someFilteredSelected}
                disabled={disabled}
                onCheckedChange={(checked) => toggleFiltered(checked === true)}
              />
              <span>
                {search.trim() ? "Seleccionar visibles" : "Seleccionar todos"}
              </span>
            </label>
          ) : null}
        </div>

        <div className="relative">
          <SearchIcon className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Buscar por recurso, acción o clave…"
            className="pl-8"
            disabled={disabled}
            aria-label="Buscar permisos"
          />
        </div>
      </div>

      <ScrollArea className="h-[min(28rem,55vh)]">
        <div className="space-y-2 p-3">
          {modules.length === 0 ? (
            <p className="px-2 py-8 text-center text-sm text-muted-foreground">
              No hay permisos que coincidan con “{search.trim()}”.
            </p>
          ) : (
            modules.map((mod) => (
              <Collapsible key={mod.id} defaultOpen>
                <div className="rounded-lg border bg-background">
                  <CollapsibleTrigger className="flex w-full items-center justify-between gap-2 px-3 py-2.5 text-left hover:bg-muted/50">
                    <div className="min-w-0">
                      <p className="text-sm font-medium">{mod.label}</p>
                      {mod.description ? (
                        <p className="truncate text-xs text-muted-foreground">
                          {mod.description}
                        </p>
                      ) : null}
                    </div>
                    <ChevronDownIcon className="size-4 shrink-0 text-muted-foreground transition-transform [[data-panel-open]_&]:rotate-180" />
                  </CollapsibleTrigger>
                  <CollapsibleContent>
                    <div className="space-y-3 border-t px-3 py-3">
                      {mod.resources.map((group) => {
                        const selectedInGroup = group.items.filter((item) =>
                          selectedKeys.has(item.key),
                        ).length;
                        const allInGroup =
                          selectedInGroup === group.items.length;
                        const someInGroup =
                          selectedInGroup > 0 &&
                          selectedInGroup < group.items.length;

                        return (
                          <div key={group.resource} className="space-y-2">
                            <label className="flex items-start gap-2 rounded-md px-1 py-1 hover:bg-muted/40">
                              <Checkbox
                                className="mt-0.5"
                                checked={allInGroup}
                                indeterminate={someInGroup}
                                disabled={disabled}
                                onCheckedChange={(checked) =>
                                  toggleResource(group, checked === true)
                                }
                              />
                              <span className="min-w-0">
                                <span className="block text-sm font-medium">
                                  {group.displayName}
                                </span>
                                {group.description ? (
                                  <span className="block text-xs text-muted-foreground">
                                    {group.description}
                                  </span>
                                ) : null}
                                <span className="mt-0.5 block text-xs text-muted-foreground">
                                  {selectedInGroup}/{group.items.length}{" "}
                                  acciones
                                </span>
                              </span>
                            </label>

                            <div className="ml-6 space-y-1 border-l pl-3">
                              {group.items.map((item) => {
                                const checked = selectedKeys.has(item.key);
                                return (
                                  <label
                                    key={item.key}
                                    className="flex cursor-pointer items-start gap-2 rounded-md px-1 py-1.5 hover:bg-muted/40"
                                  >
                                    <Checkbox
                                      className="mt-0.5"
                                      checked={checked}
                                      disabled={disabled}
                                      onCheckedChange={(next) =>
                                        togglePermission(item, next === true)
                                      }
                                    />
                                    <span className="min-w-0">
                                      <span className="block text-sm">
                                        {item.actionDisplayName}
                                      </span>
                                      <span className="block font-mono text-[11px] text-muted-foreground">
                                        {item.key}
                                      </span>
                                      {item.actionDescription ? (
                                        <span className="mt-0.5 block text-xs text-muted-foreground">
                                          {item.actionDescription}
                                        </span>
                                      ) : null}
                                    </span>
                                  </label>
                                );
                              })}
                            </div>
                          </div>
                        );
                      })}
                    </div>
                  </CollapsibleContent>
                </div>
              </Collapsible>
            ))
          )}
        </div>
      </ScrollArea>
    </div>
  );
}
