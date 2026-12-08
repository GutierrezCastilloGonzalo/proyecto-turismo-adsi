"use client";

import { CheckSquare, ChevronDown, ChevronUp, PlusCircle } from "lucide-react";
import * as React from "react";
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
import { cn } from "@/lib/utils";

export type ServerMultiOption = {
  label: string;
  value: string;
  icon?: React.ComponentType<{ className?: string }>;
};

interface ServerMultiFacetedFilterProps {
  icon?: React.ComponentType<{ className?: string }>;
  title: string;
  options: ServerMultiOption[];
  values?: string[];
  onChange: (values: string[] | undefined) => void;
  variant?: "button" | "inline";
}

export function ServerMultiFacetedFilter({
  title,
  options,
  values,
  onChange,
  icon: Icon,
  variant = "button",
}: ServerMultiFacetedFilterProps) {
  const [open, setOpen] = React.useState(false);
  const selectedSet = React.useMemo(() => new Set(values ?? []), [values]);

  const inlineLabel = React.useMemo(() => {
    if (selectedSet.size === 0) return title;
    if (selectedSet.size > 2) return `${selectedSet.size} seleccionados`;
    return options
      .filter((o) => selectedSet.has(o.value))
      .map((o) => o.label)
      .join(", ");
  }, [selectedSet, options, title]);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger
        render={
          variant === "inline" ? (
            <button
              type="button"
              className={cn(
                "flex h-full w-full items-center gap-1.5 px-3 text-sm whitespace-nowrap outline-none",
                "text-muted-foreground transition-colors hover:text-foreground",
                "data-[state=open]:text-foreground",
                selectedSet.size > 0 && "text-foreground",
              )}
            />
          ) : (
            <Button
              variant="outline"
              size="sm"
              className={cn(
                "h-8 border-dashed",
                values && "border-emerald-500",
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
            {selectedSet.size > 0 &&
            selectedSet.size <= 2 &&
            options.some((o) => selectedSet.has(o.value) && o.icon) ? (
              <span className="flex shrink-0 items-center gap-0.5">
                {options
                  .filter((o) => selectedSet.has(o.value) && o.icon)
                  .map((o) => {
                    const OptIcon = o.icon;
                    if (!OptIcon) return null;
                    return (
                      <OptIcon
                        key={o.value}
                        className="h-3.5 w-3.5 shrink-0 text-muted-foreground"
                      />
                    );
                  })}
              </span>
            ) : null}
            <span className="truncate">{inlineLabel}</span>
            {open ? (
              <ChevronUp className="ml-auto h-4 w-4 shrink-0 opacity-50" />
            ) : (
              <ChevronDown className="ml-auto h-4 w-4 shrink-0 opacity-50" />
            )}
          </>
        ) : (
          <>
            {Icon ? (
              <Icon className="mr-2 h-4 w-4" />
            ) : (
              <PlusCircle className="mr-2 h-4 w-4" />
            )}
            {title}
            {selectedSet.size > 0 && (
              <>
                <Separator orientation="vertical" className="mx-2 h-4" />
                <Badge
                  variant="secondary"
                  className="rounded-sm px-1 font-normal lg:hidden"
                >
                  {selectedSet.size}
                </Badge>
                <div className="hidden space-x-1 lg:flex">
                  {selectedSet.size > 2 ? (
                    <Badge
                      variant="secondary"
                      className="rounded-sm px-1 font-normal"
                    >
                      {selectedSet.size} seleccionados
                    </Badge>
                  ) : (
                    options
                      .filter((o) => selectedSet.has(o.value))
                      .map((o) => (
                        <Badge
                          key={o.value}
                          variant="secondary"
                          className="rounded-sm px-1 font-normal"
                        >
                          {o.label}
                        </Badge>
                      ))
                  )}
                </div>
              </>
            )}
          </>
        )}
      </PopoverTrigger>
      <PopoverContent className="w-[240px] p-0" align="start">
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
                    onSelect={() => {
                      const next = new Set(selectedSet);
                      if (isSelected) next.delete(option.value);
                      else next.add(option.value);
                      const arr = Array.from(next);
                      onChange(arr.length ? arr : undefined);
                    }}
                  >
                    <div
                      className={cn(
                        "mr-2 flex h-4 w-4 items-center justify-center rounded-sm border border-primary",
                        isSelected ? "" : "opacity-50 [&_svg]:invisible",
                      )}
                    >
                      <CheckSquare className={cn("h-4 w-4 text-primary")} />
                    </div>
                    {option.icon && (
                      <option.icon className="mr-2 h-4 w-4 text-muted-foreground" />
                    )}
                    <span>{option.label}</span>
                  </CommandItem>
                );
              })}
            </CommandGroup>
            {selectedSet.size > 0 && (
              <>
                <CommandSeparator />
                <CommandGroup>
                  <CommandItem
                    onSelect={() => {
                      onChange(undefined);
                      setOpen(false);
                    }}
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

export default ServerMultiFacetedFilter;
