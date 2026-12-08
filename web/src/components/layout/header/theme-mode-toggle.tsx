"use client";

import { MoonIcon, SunIcon } from "lucide-react";
import { useTheme } from "next-themes";

import { Button } from "@/components/ui/button";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useHydrated } from "@/hooks/use-hydrated";

export function ThemeModeToggle() {
  const { resolvedTheme, setTheme } = useTheme();
  const { updateTheme } = useAccountPreferences();
  const hydrated = useHydrated();

  if (!hydrated) {
    return (
      <Button
        variant="outline"
        size="icon"
        className="size-9 rounded-2xl border-border/60"
        disabled
      />
    );
  }

  const isDark = resolvedTheme === "dark";

  const handleToggle = () => {
    const nextTheme = isDark ? "light" : "dark";
    setTheme(nextTheme);
    updateTheme(nextTheme);
  };

  return (
    <Button
      type="button"
      variant="outline"
      size="icon"
      className="size-9 rounded-2xl border-border/60 bg-background/60 hover:bg-muted/80 transition-colors shadow-2xs"
      onClick={handleToggle}
      aria-label={isDark ? "Activar tema claro" : "Activar tema oscuro"}
    >
      {isDark ? (
        <SunIcon className="size-4" />
      ) : (
        <MoonIcon className="size-4" />
      )}
    </Button>
  );
}
