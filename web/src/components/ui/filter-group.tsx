import { Search, X } from "lucide-react";
import type * as React from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { cn } from "@/lib/utils";

function FilterGroup({
  className,
  children,
  ...props
}: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="filter-group"
      className={cn(
        "border-border flex h-9 min-w-0 items-stretch overflow-x-auto rounded-md border bg-muted/50",
        "divide-x divide-border",
        "**:data-[slot=input]:h-full **:data-[slot=input]:rounded-none **:data-[slot=input]:border-0 **:data-[slot=input]:bg-transparent **:data-[slot=input]:shadow-none **:data-[slot=input]:focus-visible:ring-0 **:data-[slot=input]:focus-visible:border-0",
        "**:data-[slot=select-trigger]:h-full **:data-[slot=select-trigger]:w-full **:data-[slot=select-trigger]:rounded-none **:data-[slot=select-trigger]:border-0 **:data-[slot=select-trigger]:bg-transparent **:data-[slot=select-trigger]:shadow-none **:data-[slot=select-trigger]:focus-visible:ring-0 **:data-[slot=select-trigger]:focus-visible:border-0",
        className,
      )}
      {...props}
    >
      {children}
    </div>
  );
}

function FilterGroupItem({
  className,
  children,
  ...props
}: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="filter-group-item"
      className={cn("flex items-center", className)}
      {...props}
    >
      {children}
    </div>
  );
}

interface FilterGroupSearchProps
  extends Omit<React.ComponentProps<"input">, "onChange"> {
  value: string;
  onValueChange: (value: string) => void;
}

function FilterGroupSearch({
  className,
  value,
  onValueChange,
  placeholder = "Buscar...",
  ...props
}: FilterGroupSearchProps) {
  return (
    <FilterGroupItem className={cn("relative flex-1", className)}>
      <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
      <Input
        placeholder={placeholder}
        value={value}
        onChange={(e) => onValueChange(e.target.value)}
        className="h-full border-0 bg-transparent pl-9 shadow-none focus-visible:ring-0"
        {...props}
      />
    </FilterGroupItem>
  );
}

function FilterGroupClearButton({ onClick }: { onClick: () => void }) {
  return (
    <FilterGroupItem className="shrink-0">
      <Button
        type="button"
        variant="ghost"
        onClick={onClick}
        className="flex h-full items-center gap-2 rounded-none px-2 lg:px-3"
      >
        <span className="hidden sm:inline">Limpiar</span>
        <X className="h-4 w-4" />
      </Button>
    </FilterGroupItem>
  );
}

export {
  FilterGroup,
  FilterGroupClearButton,
  FilterGroupItem,
  FilterGroupSearch,
};
