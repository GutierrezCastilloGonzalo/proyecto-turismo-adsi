"use client";

import { CheckIcon, LaptopIcon } from "lucide-react";
import { useTheme } from "next-themes";
import { toast } from "sonner";

import { FormSection } from "@/components/layout/form-layout";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useHydrated } from "@/hooks/use-hydrated";
import { cn } from "@/lib/utils";

type ThemeOption = "light" | "dark" | "system";

const THEME_OPTIONS: {
  id: ThemeOption;
  title: string;
  description: string;
}[] = [
  {
    id: "light",
    title: "Tema claro",
    description: "Paleta cálida y luminosa",
  },
  {
    id: "dark",
    title: "Tema oscuro",
    description: "Alto contraste y descanso visual",
  },
  {
    id: "system",
    title: "Automático",
    description: "Sigue la preferencia del sistema",
  },
];

function ThemePreview({ theme }: { theme: ThemeOption }) {
  if (theme === "system") {
    return (
      <div className="relative mb-3.5 flex h-24 w-full items-center justify-center overflow-hidden rounded-xl border border-border/80 bg-linear-to-r from-[#ebe6de] to-[#141211] shadow-inner">
        <LaptopIcon className="size-7 text-foreground/80 drop-shadow-sm" />
      </div>
    );
  }

  const isLight = theme === "light";

  return (
    <div
      className={cn(
        "relative mb-3.5 flex h-24 w-full items-center justify-center overflow-hidden rounded-xl border shadow-inner",
        isLight
          ? "border-zinc-200 bg-[#ebe6de]"
          : "border-zinc-800 bg-[#141211]",
      )}
    >
      <div
        className={cn(
          "flex h-16 w-36 flex-col rounded-lg border p-2 shadow-xs",
          isLight
            ? "border-zinc-300/80 bg-[#f7f3ec]"
            : "border-zinc-800 bg-[#1c1917]",
        )}
      >
        <div
          className={cn(
            "flex items-center gap-1.5 border-b pb-1.5",
            isLight ? "border-zinc-200/80" : "border-zinc-800",
          )}
        >
          <div
            className={cn(
              "size-2 rounded-full",
              isLight ? "bg-zinc-300" : "bg-zinc-700",
            )}
          />
          <div
            className={cn(
              "h-1.5 w-12 rounded-full",
              isLight ? "bg-zinc-300" : "bg-zinc-700",
            )}
          />
        </div>
        <div className="mt-2 flex gap-1.5">
          <div
            className={cn(
              "size-5 rounded-md",
              isLight ? "bg-[#3f5d4a]/20" : "bg-[#6f9479]/30",
            )}
          />
          <div className="flex-1 space-y-1 py-0.5">
            <div
              className={cn(
                "h-1.5 w-full rounded-full",
                isLight ? "bg-zinc-300/80" : "bg-zinc-700",
              )}
            />
            <div
              className={cn(
                "h-1 w-2/3 rounded-full",
                isLight ? "bg-zinc-300/60" : "bg-zinc-800",
              )}
            />
          </div>
        </div>
      </div>
    </div>
  );
}

export function AppearanceSection() {
  const { updateTheme } = useAccountPreferences();
  const { theme, setTheme } = useTheme();
  const hydrated = useHydrated();
  const activeTheme = (hydrated ? theme || "light" : "light") as ThemeOption;

  const handleSelectTheme = async (newTheme: ThemeOption) => {
    const previous = activeTheme;
    setTheme(newTheme);
    try {
      await updateTheme(newTheme);
      toast.success(
        newTheme === "light"
          ? "Tema claro activado"
          : newTheme === "dark"
            ? "Tema oscuro activado"
            : "Tema automático activado",
      );
    } catch {
      setTheme(previous);
      toast.error("No se pudo guardar el tema");
    }
  };

  return (
    <FormSection
      title="Apariencia"
      description="Elige cómo se ve la interfaz. Se guarda en tu perfil."
    >
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        {THEME_OPTIONS.map((option) => {
          const selected = activeTheme === option.id;
          return (
            <button
              key={option.id}
              type="button"
              aria-pressed={selected}
              onClick={() => handleSelectTheme(option.id)}
              className={cn(
                "group relative flex flex-col rounded-2xl border p-4 text-left outline-none transition-all",
                selected
                  ? "border-primary bg-primary/5 shadow-xs ring-2 ring-primary/30"
                  : "border-border/70 bg-card hover:border-border hover:bg-muted/30",
              )}
            >
              <ThemePreview theme={option.id} />
              <div className="flex items-center justify-between gap-2">
                <div>
                  <p className="text-sm font-semibold text-foreground">
                    {option.title}
                  </p>
                  <p className="text-xs text-muted-foreground">
                    {option.description}
                  </p>
                </div>
                {selected ? (
                  <div className="flex size-5 shrink-0 items-center justify-center rounded-full bg-primary text-primary-foreground">
                    <CheckIcon className="size-3 stroke-[3]" />
                  </div>
                ) : null}
              </div>
            </button>
          );
        })}
      </div>
    </FormSection>
  );
}
