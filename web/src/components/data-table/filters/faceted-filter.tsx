"use client";

import { QueryErrorResetBoundary } from "@tanstack/react-query";
import {
  CheckSquare,
  ChevronDown,
  PlusCircle,
  RotateCcw,
  TriangleAlert,
} from "lucide-react";
import * as React from "react";
import { ErrorBoundary, type FallbackProps } from "react-error-boundary";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
} from "@/components/ui/command";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Separator } from "@/components/ui/separator";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

// ── Types ────────────────────────────────────────────────────────────

export type FacetedOption = {
  label: string;
  value: string;
  icon?: React.ComponentType<{ className?: string }>;
};

export type FacetedFilterVariant = "button" | "inline";

// ── FacetedFilter ────────────────────────────────────────────────────
// value is always string[].
// Single select = array with 0 or 1 element.
// Multiple select = array with 0..N elements.
// variant="button" → DataTable toolbar
// variant="inline" → FilterGroup

interface FacetedFilterProps {
  icon?: React.ComponentType<{ className?: string }>;
  title: string;
  options: FacetedOption[];
  value: string[];
  onChange: (value: string[]) => void;
  variant?: FacetedFilterVariant;
  className?: string;
}

export function FacetedFilter({
  title,
  options,
  value,
  onChange,
  icon: Icon,
  variant = "button",
  className,
}: FacetedFilterProps) {
  const [open, setOpen] = React.useState(false);

  const selectedSet = React.useMemo(() => new Set(value), [value]);
  const selectedCount = selectedSet.size;
  const hasSelection = selectedCount > 0;

  const selectedLabels = React.useMemo(
    () => options.filter((o) => selectedSet.has(o.value)).map((o) => o.label),
    [options, selectedSet],
  );

  function handleSelect(optionValue: string) {
    const next = new Set(selectedSet);
    if (next.has(optionValue)) next.delete(optionValue);
    else next.add(optionValue);
    onChange(Array.from(next));
  }

  function handleClear() {
    onChange([]);
    setOpen(false);
  }

  // ── Inline label ─────────────────────────────────────────────────
  const inlineLabel = React.useMemo(() => {
    if (!hasSelection) return title;
    if (selectedCount === 1) return selectedLabels[0];
    return `${selectedCount} seleccionados`;
  }, [title, hasSelection, selectedCount, selectedLabels]);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger
        render={
          variant === "inline" ? (
            <button
              type="button"
              className={cn(
                "flex h-full w-full items-center gap-1.5 px-3 text-sm whitespace-nowrap outline-none",
                "text-muted-foreground data-[state=open]:text-foreground",
                "transition-colors hover:text-foreground",
                hasSelection && "text-foreground",
                className,
              )}
            />
          ) : (
            <Button
              variant="outline"
              size="sm"
              className={cn(
                "h-8 border-dashed",
                hasSelection && "border-emerald-500",
                className,
              )}
            />
          )
        }
      >
        {variant === "inline" ? (
          <>
            {Icon && (
              <Icon className="h-4 w-4 shrink-0 text-muted-foreground" />
            )}
            <span className="truncate">{inlineLabel}</span>
            <ChevronDown className="ml-auto h-4 w-4 shrink-0 opacity-50" />
          </>
        ) : (
          <>
            {Icon ? (
              <Icon className="mr-2 h-4 w-4" />
            ) : (
              <PlusCircle className="mr-2 h-4 w-4" />
            )}
            {title}
            {hasSelection && (
              <>
                <Separator orientation="vertical" className="mx-2 h-4" />
                <Badge
                  variant="secondary"
                  className="rounded-sm px-1 font-normal lg:hidden"
                >
                  {selectedCount}
                </Badge>
                <div className="hidden space-x-1 lg:flex">
                  {selectedCount > 2 ? (
                    <Badge
                      variant="secondary"
                      className="rounded-sm px-1 font-normal"
                    >
                      {selectedCount} seleccionados
                    </Badge>
                  ) : (
                    selectedLabels.map((label) => (
                      <Badge
                        key={label}
                        variant="secondary"
                        className="rounded-sm px-1 font-normal"
                      >
                        {label}
                      </Badge>
                    ))
                  )}
                </div>
              </>
            )}
          </>
        )}
      </PopoverTrigger>
      <PopoverContent className="w-50 p-0" align="start">
        <Command>
          <CommandInput placeholder={title} />
          <CommandList>
            <CommandEmpty>No se encontraron resultados.</CommandEmpty>
            <CommandGroup>
              {options.map((option) => {
                const isSelected = selectedSet.has(option.value);
                return (
                  <CommandItem
                    key={option.value}
                    onSelect={() => handleSelect(option.value)}
                  >
                    <div
                      className={cn(
                        "mr-2 flex h-4 w-4 items-center justify-center rounded-sm border border-primary",
                        isSelected ? "" : "opacity-50 [&_svg]:invisible",
                      )}
                    >
                      <CheckSquare className="h-4 w-4 text-primary" />
                    </div>
                    {option.icon && (
                      <option.icon className="mr-2 h-4 w-4 text-muted-foreground" />
                    )}
                    <span>{option.label}</span>
                  </CommandItem>
                );
              })}
            </CommandGroup>
            {hasSelection && (
              <>
                <CommandSeparator />
                <CommandGroup>
                  <CommandItem
                    onSelect={handleClear}
                    className="justify-center text-center"
                  >
                    Limpiar filtros
                  </CommandItem>
                </CommandGroup>
              </>
            )}
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}

// ── Suspense wrapper ─────────────────────────────────────────────────

interface SuspenseFacetedFilterProps {
  children: React.ReactNode;
  variant?: FacetedFilterVariant;
  errorLabel?: string;
}

function FacetedFilterSkeleton({
  variant = "button",
}: {
  variant?: FacetedFilterVariant;
}) {
  if (variant === "inline") {
    return (
      <div className="flex w-full items-center px-3">
        <Skeleton className="h-4 w-full rounded" />
      </div>
    );
  }
  return <Skeleton className="h-8 w-24 rounded-md" />;
}

function FacetedFilterError({
  variant = "button",
  error,
  resetErrorBoundary,
  label = "filtro",
}: FallbackProps & {
  variant?: FacetedFilterVariant;
  label?: string;
}) {
  return (
    <Popover>
      <PopoverTrigger
        render={
          variant === "inline" ? (
            <button
              type="button"
              className="flex h-full w-full items-center gap-1.5 px-3 text-sm text-destructive"
            />
          ) : (
            <Button
              variant="outline"
              size="sm"
              className="h-8 border-dashed border-destructive/50 text-destructive"
            />
          )
        }
      >
        {variant === "inline" ? (
          <>
            <TriangleAlert className="h-4 w-4 shrink-0" />
            <span className="truncate text-xs">Error</span>
          </>
        ) : (
          <>
            <TriangleAlert className="mr-2 h-4 w-4" />
            {label}
          </>
        )}
      </PopoverTrigger>
      <PopoverContent className="w-60">
        <div className="space-y-3">
          <p className="text-sm text-muted-foreground">
            Error al cargar {label.toLowerCase()}
          </p>
          {error instanceof Error && (
            <p className="font-mono text-xs text-muted-foreground/70">
              {error.message}
            </p>
          )}
          <Button
            size="sm"
            variant="outline"
            onClick={resetErrorBoundary}
            className="w-full"
          >
            <RotateCcw className="h-3.5 w-3.5" />
            Reintentar
          </Button>
        </div>
      </PopoverContent>
    </Popover>
  );
}

export function SuspenseFacetedFilter({
  children,
  variant = "button",
  errorLabel = "filtro",
}: SuspenseFacetedFilterProps) {
  return (
    <QueryErrorResetBoundary>
      {({ reset }) => (
        <ErrorBoundary
          fallbackRender={(props: FallbackProps) => (
            <FacetedFilterError
              {...props}
              variant={variant}
              label={errorLabel}
            />
          )}
          onReset={reset}
        >
          <React.Suspense
            fallback={<FacetedFilterSkeleton variant={variant} />}
          >
            {children}
          </React.Suspense>
        </ErrorBoundary>
      )}
    </QueryErrorResetBoundary>
  );
}

export default FacetedFilter;
