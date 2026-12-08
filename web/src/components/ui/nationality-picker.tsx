"use client";

import { CheckIcon, ChevronDownIcon, GlobeIcon, XIcon } from "lucide-react";
import * as React from "react";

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
import {
  ALL_COUNTRIES,
  getCountryDisplayName,
  getCountryFlagComponent,
  getCountryKeywords,
  PRIORITY_COUNTRIES,
  resolveCountryCode,
} from "@/lib/countries";
import { cn } from "@/lib/utils";

// Re-exportar utilidades desde lib/countries para conveniencia de importación
export { getCountryDisplayName, resolveCountryCode } from "@/lib/countries";

/**
 * Normaliza cadenas quitando tildes y diacríticos para búsqueda permisiva.
 */
function normalizeSearch(str: string): string {
  return str
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .trim();
}

/**
 * Componente de bandera SVG vectorial por código o nombre de país.
 */
export function CountryFlag({
  country,
  countryName,
  className,
}: {
  country?: string | null;
  countryName?: string;
  className?: string;
}) {
  const Flag = getCountryFlagComponent(country);
  const code = resolveCountryCode(country);

  if (!Flag) {
    return (
      <span
        className={cn(
          "flex h-3.5 w-5 shrink-0 items-center justify-center rounded-[2px] bg-muted text-muted-foreground",
          className,
        )}
      >
        <GlobeIcon className="size-3" />
      </span>
    );
  }

  return (
    <span
      className={cn(
        "flex h-3.5 w-5 shrink-0 items-center justify-center overflow-hidden rounded-[2px] bg-foreground/15 shadow-2xs leading-none [&_svg]:block [&_svg]:h-full [&_svg]:w-full [&_svg]:max-w-none",
        className,
      )}
    >
      <Flag title={countryName || code} />
    </span>
  );
}

export type NationalityPickerProps = {
  id?: string;
  value?: string | null;
  onChange?: (iso2: string) => void;
  disabled?: boolean;
  placeholder?: string;
  className?: string;
};

export function NationalityPicker({
  id,
  value,
  onChange,
  disabled = false,
  placeholder = "Elegir nacionalidad…",
  className,
}: NationalityPickerProps) {
  const [open, setOpen] = React.useState(false);
  const [search, setSearch] = React.useState("");

  const selectedIso2 = resolveCountryCode(value);
  const displayName = getCountryDisplayName(selectedIso2);

  const handleSelect = (code: string) => {
    onChange?.(code);
    setOpen(false);
    setSearch("");
  };

  const handleClear = (e: React.MouseEvent) => {
    e.stopPropagation();
    onChange?.("");
  };

  return (
    <div className={cn("relative w-full", className)}>
      <Popover
        open={open}
        onOpenChange={(isOpen) => {
          setOpen(isOpen);
          if (!isOpen) setSearch("");
        }}
      >
        <PopoverTrigger
          render={
            <Button
              id={id}
              type="button"
              variant="outline"
              disabled={disabled}
              className={cn(
                "h-9 w-full justify-between px-3 text-left font-normal",
                !selectedIso2 && "text-muted-foreground",
              )}
            />
          }
        >
          <span className="flex min-w-0 items-center gap-2">
            {selectedIso2 ? (
              <>
                <CountryFlag country={selectedIso2} countryName={displayName} />
                <span className="truncate text-foreground text-sm">
                  {displayName}
                </span>
                <span className="shrink-0 font-mono text-xs text-muted-foreground uppercase">
                  ({selectedIso2})
                </span>
              </>
            ) : (
              <>
                <GlobeIcon className="size-4 shrink-0 text-muted-foreground opacity-60" />
                <span className="truncate text-sm">{placeholder}</span>
              </>
            )}
          </span>

          <span className="ml-auto flex items-center gap-1">
            {selectedIso2 && !disabled ? (
              <span
                role="button"
                tabIndex={0}
                onClick={handleClear}
                onKeyDown={(e) => {
                  if (e.key === "Enter" || e.key === " ") {
                    handleClear(e as unknown as React.MouseEvent);
                  }
                }}
                className="rounded-xs p-0.5 text-muted-foreground hover:bg-muted hover:text-foreground"
                title="Quitar nacionalidad"
              >
                <XIcon className="size-3.5" />
              </span>
            ) : null}
            <ChevronDownIcon className="size-4 shrink-0 opacity-50" />
          </span>
        </PopoverTrigger>

        <PopoverContent
          className="w-(--anchor-width) min-w-[320px] p-0 shadow-lg"
          align="start"
        >
          <Command
            filter={(itemValue, searchKeyword) => {
              const normItem = normalizeSearch(itemValue);
              const normSearch = normalizeSearch(searchKeyword);
              return normItem.includes(normSearch) ? 1 : 0;
            }}
            className="max-h-80"
          >
            <CommandInput
              value={search}
              onValueChange={setSearch}
              placeholder={`Buscar entre ${ALL_COUNTRIES.length} países o códigos (ej: Perú, PE, US)…`}
            />
            <CommandList className="max-h-72">
              <CommandEmpty>No se encontró ningún país.</CommandEmpty>

              {!search.trim() ? (
                <>
                  <CommandGroup heading="Frecuentes en turismo">
                    {PRIORITY_COUNTRIES.map((c) => {
                      const isSelected = c.code === selectedIso2;
                      return (
                        <CommandItem
                          key={`prio-${c.code}`}
                          value={`prio-${c.code} ${c.name} ${getCountryKeywords(c.code)}`}
                          onSelect={() => handleSelect(c.code)}
                          className="flex items-center gap-2"
                        >
                          <CountryFlag country={c.code} countryName={c.name} />
                          <span className="flex-1 truncate">{c.name}</span>
                          <span className="font-mono text-xs text-muted-foreground uppercase">
                            {c.code}
                          </span>
                          {isSelected ? (
                            <CheckIcon className="size-4 text-primary" />
                          ) : null}
                        </CommandItem>
                      );
                    })}
                  </CommandGroup>

                  <CommandSeparator />
                </>
              ) : null}

              <CommandGroup
                heading={
                  search.trim()
                    ? "Resultados de búsqueda"
                    : `Todos los países (${ALL_COUNTRIES.length})`
                }
              >
                {ALL_COUNTRIES.map((c) => {
                  const isSelected = c.code === selectedIso2;
                  return (
                    <CommandItem
                      key={c.code}
                      value={`${c.name} ${c.code} ${getCountryKeywords(c.code)}`}
                      onSelect={() => handleSelect(c.code)}
                      className="flex items-center gap-2"
                    >
                      <CountryFlag country={c.code} countryName={c.name} />
                      <span className="flex-1 truncate">{c.name}</span>
                      <span className="font-mono text-xs text-muted-foreground uppercase">
                        {c.code}
                      </span>
                      {isSelected ? (
                        <CheckIcon className="size-4 text-primary" />
                      ) : null}
                    </CommandItem>
                  );
                })}
              </CommandGroup>
            </CommandList>
          </Command>
        </PopoverContent>
      </Popover>
    </div>
  );
}

// Alias semántico para reutilizar en otros módulos que hablen de "País" en vez de "Nacionalidad"
export const CountryPicker = NationalityPicker;
