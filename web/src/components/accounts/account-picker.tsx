"use client";

import { useMemo } from "react";

import { AsyncSearchPicker } from "@/components/common/async-search-picker";
import { useAccountsSearch } from "@/hooks/use-accounts-search";
import { useAuthorization } from "@/hooks/use-authorization";

type Props = {
  value: string | null;
  onValueChange: (accountId: string | null, label?: string | null) => void;
  selectedLabel?: string | null;
  disabled?: boolean;
  placeholder?: string;
  allowClear?: boolean;
  className?: string;
  triggerClassName?: string;
};

/** Select de cuentas/usuarios: búsqueda server-side paginada. */
export function AccountPicker({
  value,
  onValueChange,
  selectedLabel,
  disabled,
  placeholder = "Buscar persona…",
  allowClear = true,
  className,
  triggerClassName,
}: Props) {
  const { canAccessPermission } = useAuthorization();
  const canListUsers = canAccessPermission("Account", "ViewResource");

  const preselectedIds = useMemo(() => (value ? [value] : undefined), [value]);

  const {
    allItems,
    handleSearchChange,
    handleLoadMore,
    isLoading,
    isFetchingNextPage,
    hasNextPage,
  } = useAccountsSearch({
    preselectedIds,
    enabled: canListUsers && !disabled,
  });

  const items = useMemo(
    () =>
      allItems.map((item) => ({
        id: item.id,
        label: item.label,
        sublabel: item.email !== item.label ? item.email : null,
      })),
    [allItems],
  );

  if (!canListUsers) {
    return (
      <span className="text-xs text-muted-foreground">
        {selectedLabel ?? (value ? "Asignada" : "Sin asignar")}
      </span>
    );
  }

  return (
    <AsyncSearchPicker
      value={value}
      onValueChange={(id, item) => onValueChange(id, item?.label ?? null)}
      items={items}
      onSearchChange={handleSearchChange}
      onLoadMore={handleLoadMore}
      hasNextPage={hasNextPage}
      isLoading={isLoading}
      isFetchingNextPage={isFetchingNextPage}
      selectedLabel={selectedLabel}
      disabled={disabled}
      placeholder={placeholder}
      emptyTitle="Sin personas"
      allowClear={allowClear}
      className={className}
      triggerClassName={triggerClassName}
    />
  );
}
