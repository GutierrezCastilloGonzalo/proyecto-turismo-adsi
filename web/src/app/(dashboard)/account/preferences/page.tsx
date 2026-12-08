"use client";

import { useTheme } from "next-themes";
import { useEffect, useRef } from "react";

import { AccountShell } from "@/app/(dashboard)/account/_components/account-shell";
import { AppearanceSection } from "@/app/(dashboard)/account/_components/preferences/appearance-section";
import {
  DockPinsSection,
  DockVisibilitySection,
} from "@/app/(dashboard)/account/_components/preferences/dock-section";
import { ResetPreferencesSection } from "@/app/(dashboard)/account/_components/preferences/reset-preferences-section";
import { FormLayout, FormRow } from "@/components/layout/form-layout";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useDockStore } from "@/stores/dock-store";

export default function AccountPreferencesPage() {
  const { preferences } = useAccountPreferences();
  const { setTheme } = useTheme();
  const setThemeRef = useRef(setTheme);
  setThemeRef.current = setTheme;
  const lastSyncedThemeRef = useRef<string | null>(null);
  const setDockVisibility = useDockStore((state) => state.setVisibility);
  const setTransparency = useDockStore((state) => state.setTransparency);

  // `setTheme` de next-themes cambia de referencia al cambiar el tema; usar ref evita
  // re-ejecutar el efecto y revertir el tema elegido antes de completar la mutación.
  useEffect(() => {
    if (!preferences) return;
    if (preferences.theme && preferences.theme !== lastSyncedThemeRef.current) {
      lastSyncedThemeRef.current = preferences.theme;
      setThemeRef.current(preferences.theme);
    }
    if (typeof preferences.isDockVisible === "boolean") {
      setDockVisibility(preferences.isDockVisible);
    }
    if (preferences.dockTransparency != null) {
      setTransparency(Number(preferences.dockTransparency));
    }
  }, [preferences, setDockVisibility, setTransparency]);

  return (
    <AccountShell
      title="Preferencias de interfaz"
      description="Personaliza la apariencia, el Dock y los accesos rápidos."
    >
      <FormLayout>
        <FormRow>
          <AppearanceSection />
          <DockVisibilitySection />
        </FormRow>
        <DockPinsSection />
        <ResetPreferencesSection />
      </FormLayout>
    </AccountShell>
  );
}
