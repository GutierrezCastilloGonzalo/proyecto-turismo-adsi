"use client";

import { EyeIcon, EyeOffIcon } from "lucide-react";
import { useEffect, useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { cn } from "@/lib/utils";
import { useDockStore } from "@/stores/dock-store";

export function DockVisibilityToggle() {
  const [mounted, setMounted] = useState(false);
  const isVisible = useDockStore((state) => state.isVisible);
  const toggleVisibility = useDockStore((state) => state.toggleVisibility);
  const { preferences, updateDockVisibility } = useAccountPreferences();

  useEffect(() => {
    setMounted(true);
  }, []);

  if (!mounted) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        className="size-8 rounded-lg text-muted-foreground opacity-50"
        disabled
        aria-label="Cargando visibilidad del dock"
      >
        <EyeIcon className="size-4" />
      </Button>
    );
  }

  const handleToggle = () => {
    const nextState = !isVisible;
    toggleVisibility();
    updateDockVisibility(nextState);
    if (nextState && !preferences?.pinnedDockAppIds?.length) {
      toast.info("Fija al menos una aplicación para verla en el Dock.");
    }
  };

  return (
    <Tooltip>
      <TooltipTrigger
        render={
          <Button
            type="button"
            variant="outline"
            size="icon"
            onClick={handleToggle}
            className={cn(
              "size-8 rounded-xl border-border/60 shadow-2xs transition-all",
              isVisible
                ? "bg-background text-primary hover:bg-muted/80 hover:text-primary"
                : "bg-muted/40 text-muted-foreground hover:bg-muted/80 hover:text-foreground",
            )}
            aria-label={
              isVisible
                ? "Ocultar dock de aplicaciones"
                : "Mostrar dock de aplicaciones"
            }
          >
            {isVisible ? (
              <EyeIcon className="size-4 transition-transform duration-200 hover:scale-110" />
            ) : (
              <EyeOffIcon className="size-4 transition-transform duration-200 hover:scale-110" />
            )}
          </Button>
        }
      />
      <TooltipContent side="bottom">
        {isVisible ? "Ocultar barra Dock" : "Mostrar barra Dock"}
      </TooltipContent>
    </Tooltip>
  );
}
