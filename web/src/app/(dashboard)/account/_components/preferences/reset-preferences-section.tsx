"use client";

import { RotateCcwIcon } from "lucide-react";
import { useTheme } from "next-themes";
import { useState } from "react";
import { toast } from "sonner";

import { FormBand } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { DEFAULT_DOCK_TRANSPARENCY } from "@/lib/dock-glass";
import { useDockStore } from "@/stores/dock-store";

export function ResetPreferencesSection() {
  const [open, setOpen] = useState(false);
  const [isPending, setIsPending] = useState(false);
  const {
    updateDockPins,
    updateTheme,
    updateDockVisibility,
    updateDockTransparency,
  } = useAccountPreferences();
  const { theme, setTheme } = useTheme();
  const isDockVisible = useDockStore((state) => state.isVisible);
  const transparency = useDockStore((state) => state.transparency);
  const setDockVisibility = useDockStore((state) => state.setVisibility);
  const setTransparency = useDockStore((state) => state.setTransparency);

  const handleReset = async () => {
    const previousTheme = theme || "light";
    const previousDock = isDockVisible;
    const previousGlass = transparency;

    setIsPending(true);
    setTheme("light");
    setDockVisibility(false);
    setTransparency(DEFAULT_DOCK_TRANSPARENCY);

    try {
      await Promise.all([
        updateDockPins([]),
        updateTheme("light"),
        updateDockVisibility(false),
        updateDockTransparency(DEFAULT_DOCK_TRANSPARENCY),
      ]);
      toast.success("Preferencias restablecidas por defecto");
      setOpen(false);
    } catch {
      setTheme(previousTheme);
      setDockVisibility(previousDock);
      setTransparency(previousGlass);
      toast.error("No se pudieron restablecer las preferencias");
    } finally {
      setIsPending(false);
    }
  };

  return (
    <>
      <FormBand
        title="Restablecer preferencias"
        description="Vuelve a tema claro, Dock oculto, cristal por defecto y sin apps fijadas. El orden del lanzador no se modifica."
      >
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => setOpen(true)}
          className="w-fit gap-1.5 rounded-lg text-muted-foreground hover:text-foreground"
        >
          <RotateCcwIcon className="size-3.5" />
          Restablecer a valores por defecto
        </Button>
      </FormBand>

      <ConfirmDialog
        open={open}
        onOpenChange={setOpen}
        title="¿Restablecer preferencias?"
        description="Se restablecerán el tema, la visibilidad y el cristal del Dock, y las apps fijadas. El orden del lanzador se conserva."
        confirmLabel="Restablecer"
        isPending={isPending}
        onConfirm={handleReset}
      />
    </>
  );
}
