"use client";

import { DownloadIcon, ShareIcon } from "lucide-react";

import { usePwaInstall } from "@/components/pwa/pwa-context";
import { Button } from "@/components/ui/button";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";

export function InstallAppButton() {
  const { canInstall, isIosSafari, isStandalone, promptInstall } =
    usePwaInstall();

  if (isStandalone || (!canInstall && !isIosSafari)) {
    return null;
  }

  if (canInstall) {
    return (
      <Button
        type="button"
        variant="outline"
        size="sm"
        onClick={() => void promptInstall()}
        className="h-8 gap-1.5 rounded-lg border-primary/30 text-xs font-medium text-foreground hover:border-primary/50 hover:bg-primary/10"
        title="Instalar Tourism Hub en tu dispositivo"
      >
        <DownloadIcon className="size-3.5 text-primary" />
        <span className="hidden md:inline">Instalar app</span>
      </Button>
    );
  }

  return (
    <Popover>
      <PopoverTrigger
        render={
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="h-8 gap-1.5 rounded-lg border-primary/30 text-xs font-medium text-foreground hover:border-primary/50 hover:bg-primary/10"
            title="Instalar Tourism Hub en iOS"
          />
        }
      >
        <DownloadIcon className="size-3.5 text-primary" />
        <span className="hidden md:inline">Instalar app</span>
      </PopoverTrigger>
      <PopoverContent align="end" sideOffset={8} className="w-72 space-y-2 p-3">
        <p className="font-heading text-sm font-semibold text-foreground">
          Instalar Tourism Hub
        </p>
        <p className="text-xs leading-relaxed text-muted-foreground">
          En Safari, toca el botón{" "}
          <span className="inline-flex items-center gap-0.5 font-medium text-foreground">
            Compartir <ShareIcon className="size-3" />
          </span>{" "}
          y luego selecciona{" "}
          <span className="font-medium text-foreground">
            «Agregar a inicio»
          </span>
          .
        </p>
      </PopoverContent>
    </Popover>
  );
}
