"use client";

import { useMemo } from "react";

import { EntitySearchField } from "@/components/common/entity-search-field";
import {
  type CurrencySearchItem,
  useCurrencySearch,
} from "@/hooks/use-currency-search";

type CurrencySearchFieldProps = {
  value?: string | null;
  onValueChange: (
    currencyId: string | undefined,
    item?: CurrencySearchItem,
  ) => void;
  label?: string;
  noLabel?: boolean;
  placeholder?: string;
  disabled?: boolean;
  className?: string;
};

/**
 * Selector de moneda con búsqueda server-side paginada. El catálogo ISO 4217
 * tiene ~180 entradas tras el sync — un <Select> con todas cargadas de una no
 * escala, por eso todo selector de moneda usa este componente en vez de un
 * dropdown simple.
 */
export function CurrencySearchField({
  value,
  onValueChange,
  label = "Moneda",
  noLabel,
  placeholder = "Selecciona una moneda",
  disabled,
  className,
}: CurrencySearchFieldProps) {
  const preselectedIds = useMemo(() => (value ? [value] : undefined), [value]);
  // `disabled` sólo debe bloquear la interacción (buscar/elegir), no la resolución del label del
  // valor actual — si no, un picker deshabilitado con un value ya seteado (p. ej. la ficha de una
  // reserva confirmada) nunca aprende qué mostrar y queda en el placeholder.
  const search = useCurrencySearch({ preselectedIds, enabled: true });

  return (
    <EntitySearchField<CurrencySearchItem>
      value={value}
      onValueChange={onValueChange}
      allItems={search.allItems}
      handleSearchChange={search.handleSearchChange}
      handleLoadMore={search.handleLoadMore}
      isLoading={search.isLoading}
      isError={search.isError}
      refetch={search.refetch}
      label={label}
      noLabel={noLabel}
      placeholder={placeholder}
      searchPlaceholder="Buscar por código o nombre..."
      emptyMessage="No se encontraron monedas"
      disabled={disabled}
      className={className}
    />
  );
}
