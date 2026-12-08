"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ACCOUNT_TABS_HELP } from "@/lib/help/content/account";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";

const ACCOUNT_TABS = [
  { value: "profile", label: "Perfil", href: "/account/profile" },
  { value: "preferences", label: "Preferencias", href: "/account/preferences" },
  {
    value: "mail-server",
    label: "Servidor de correos",
    href: "/account/mail-server",
  },
  { value: "security", label: "Seguridad", href: "/account/security" },
  { value: "sessions", label: "Sesiones", href: "/account/sessions" },
] as const;

export function AccountTabs() {
  const pathname = usePathname();
  const active =
    ACCOUNT_TABS.find((tab) => pathname.startsWith(tab.href))?.value ??
    "profile";

  useHelpTabs({
    id: "account",
    title: "Secciones de Mi cuenta",
    level: 0,
    tabs: ACCOUNT_TABS,
    active,
    help: ACCOUNT_TABS_HELP,
  });

  return (
    <Tabs value={active} className="w-full gap-0">
      <TabsList
        variant="line"
        className="h-auto w-full justify-start gap-0 overflow-x-auto"
      >
        {ACCOUNT_TABS.map((tab) => (
          <TabsTrigger
            key={tab.value}
            value={tab.value}
            nativeButton={false}
            render={<Link href={tab.href} prefetch={false} />}
            className={cn("shrink-0 px-3")}
          >
            {tab.label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
