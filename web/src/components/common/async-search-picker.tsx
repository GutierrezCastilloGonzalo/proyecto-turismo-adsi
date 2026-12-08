"use client";

import { CheckSquare, ChevronDown, Search } from "lucide-react";
import { useEffect, useRef, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { usePopoverCommandInfiniteLoad } from "@/components/data-table/filters/use-popover-command-infinite-load";
import { Button } from "@/components/ui/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";

export type AsyncPickerItem = {
  id: string;
  label: string;
  sublabel?: string | null;
};

type Props = {
  value: string | null;
  onValueChange: (id: string | null, item?: AsyncPickerItem | null) => void;
  items: AsyncPickerItem[];
  onSearchChange: (query: string) => void;
  onLoadMore?: () => void;
  hasNextPage?: boolean;
  isLoading?: boolean;
  isFetchingNextPage?: boolean;
  selectedLabel?: string | null;
  disabled?: boolean;
  placeholder?: string;
  emptyTitle?: string;
  allowClear?: boolean;
  className?: string;
  triggerClassName?: string;
};

/**
 * Picker asíncrono genérico reutilizable con Command Popover y scroll infinito.
 */
export function AsyncSearchPicker({
  value,
  onValueChange,
  items,
  onSearchChange,
  onLoadMore,
  hasNextPage = false,
  isLoading = false,
  isFetchingNextPage = false,
  selectedLabel,
  disabled,
  placeholder = "Seleccionar…",
  emptyTitle = "Sin resultados",
  allowClear = true,
  className,
  triggerClassName,
}: Props) {
  const [open, setOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState("");
  const [pickedLabel, setPickedLabel] = useState<string | undefined>();
  const scrollRef = useRef<HTMLDivElement>(null);
  const loadSentinelRef = useRef<HTMLDivElement>(null);

  const debouncedSearch = useDebouncedCallback((q: string) => {
    onSearchChange(q);
  }, 300);

  useEffect(() => {
    if (!value) setPickedLabel(undefined);
  }, [value]);

  useEffect(() => {
    if (!open) {
      setSearchTerm("");
      onSearchChange("");
    }
  }, [open, onSearchChange]);

  usePopoverCommandInfiniteLoad({
    open,
    hasNextPage,
    isLoadingMore: isFetchingNextPage,
    onLoadMore,
    scrollRootRef: scrollRef,
    sentinelRef: loadSentinelRef,
    contentVersion: items.length,
  });

  const selectedFromList = items.find((o) => o.id === value);
  const displayLabel =
    selectedFromList?.label || pickedLabel || selectedLabel || undefined;

  const handleSelect = (item: AsyncPickerItem) => {
    setPickedLabel(item.label);
    onValueChange(item.id, item);
    setOpen(false);
  };

  const handleClear = () => {
    setPickedLabel(undefined);
    onValueChange(null, null);
    setOpen(false);
  };

  return (
    <div className={cn("w-full min-w-[10rem]", className)}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger
          render={
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={disabled}
              className={cn(
                "h-8 w-full justify-between font-normal",
                !displayLabel && "text-muted-foreground",
                triggerClassName,
              )}
            />
          }
        >
          <span className="truncate">{displayLabel || placeholder}</span>
          <ChevronDown className="size-4 shrink-0 opacity-50" />
        </PopoverTrigger>
        <PopoverContent
          className="w-(--anchor-width) min-w-72 p-0"
          align="start"
        >
          <Command shouldFilter={false}>
            <CommandInput
              placeholder="Buscar…"
              value={searchTerm}
              disabled={disabled}
              onValueChange={(v) => {
                setSearchTerm(v);
                debouncedSearch(v);
              }}
            />
            <CommandList ref={scrollRef} className="max-h-[240px]">
              {isLoading && items.length === 0 ? (
                <div className="flex items-center justify-center py-6">
                  <Spinner className="h-4 w-4" />
                </div>
              ) : (
                <>
                  <CommandEmpty className="py-6">
                    <Empty className="min-h-0 flex-none gap-3 rounded-none border-0 p-4 shadow-none md:p-4">
                      <EmptyHeader className="max-w-none gap-1.5">
                        <EmptyMedia variant="icon">
                          <Search className="size-5" />
                        </EmptyMedia>
                        <EmptyTitle className="text-sm font-medium">
                          {emptyTitle}
                        </EmptyTitle>
                        <EmptyDescription className="text-xs">
                          {searchTerm.trim()
                            ? `No hay coincidencias con «${searchTerm.trim()}».`
                            : "Escribe para buscar resultados."}
                        </EmptyDescription>
                      </EmptyHeader>
                    </Empty>
                  </CommandEmpty>
                  <CommandGroup>
                    {allowClear ? (
                      <CommandItem value="__clear__" onSelect={handleClear}>
                        <span className="text-muted-foreground">
                          Sin seleccionar
                        </span>
                      </CommandItem>
                    ) : null}
                    {items.map((item) => {
                      const isSelected = item.id === value;
                      return (
                        <CommandItem
                          key={item.id}
                          value={item.id}
                          onSelect={() => handleSelect(item)}
                        >
                          <div
                            className={cn(
                              "mr-2 flex size-4 items-center justify-center rounded-sm border",
                              isSelected
                                ? "border-primary bg-primary text-primary-foreground"
                                : "opacity-50",
                            )}
                          >
                            {isSelected ? (
                              <CheckSquare className="size-3.5" />
                            ) : null}
                          </div>
                          <div className="min-w-0">
                            <div className="truncate">{item.label}</div>
                            {item.sublabel ? (
                              <div className="truncate text-xs text-muted-foreground">
                                {item.sublabel}
                              </div>
                            ) : null}
                          </div>
                        </CommandItem>
                      );
                    })}
                  </CommandGroup>
                  <div ref={loadSentinelRef} className="h-4" />
                  {isFetchingNextPage ? (
                    <div className="flex justify-center py-2">
                      <Spinner className="h-4 w-4" />
                    </div>
                  ) : null}
                </>
              )}
            </CommandList>
          </Command>
        </PopoverContent>
      </Popover>
    </div>
  );
}
