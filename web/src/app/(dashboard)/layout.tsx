"use client";

import { Loader2Icon } from "lucide-react";
import { usePathname, useRouter } from "next/navigation";
import { type ReactNode, useEffect } from "react";
import { AssistantChatWidget } from "@/components/assistant/assistant-chat-widget";
import { PageHelpPopover } from "@/components/common/help-popover";
import { AppDock } from "@/components/layout/dock/app-dock";
import { Header } from "@/components/layout/header/header";
import { RealtimeBridge } from "@/components/providers/realtime-bridge";
import { useSession } from "@/hooks/use-auth";
import { HelpTabsProvider } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";
import { useAssistantPanelStore } from "@/stores/assistant-panel-store";
import { useDockStore } from "@/stores/dock-store";

export default function DashboardLayout({ children }: { children: ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { data: session, isLoading, isError } = useSession();
  const isDockVisible = useDockStore((state) => state.isVisible);
  const isAssistantOpen = useAssistantPanelStore((state) => state.isOpen);
  const isLauncher = pathname === "/";

  useEffect(() => {
    if (!isLoading && isError) {
      router.replace("/login");
    }
  }, [isLoading, isError, router]);

  if (isLoading) {
    return (
      <div className="flex min-h-svh items-center justify-center gap-2 text-sm text-muted-foreground">
        <Loader2Icon className="size-4 animate-spin text-primary" />
        Cargando sesión...
      </div>
    );
  }

  if (isError || !session) {
    return (
      <div className="flex min-h-svh items-center justify-center gap-2 text-sm text-muted-foreground">
        <Loader2Icon className="size-4 animate-spin text-primary" />
        Redirigiendo...
      </div>
    );
  }

  return (
    <HelpTabsProvider>
      <div
        className={cn(
          "flex min-h-screen flex-col bg-background transition-[padding] duration-300 ease-out",
          isAssistantOpen && "lg:pr-[480px]",
        )}
      >
        <RealtimeBridge />
        <Header />
        <main
          id="main-content"
          className={cn(
            // `clip` recorta igual que `hidden`, pero no convierte el <main> en
            // contenedor de scroll, que anulaba el `sticky` de las guías laterales.
            "flex flex-1 flex-col overflow-x-clip transition-[padding] duration-300 ease-out",
            isLauncher
              ? "p-0 pb-[calc(5.5rem+env(safe-area-inset-bottom,0px))] lg:pb-20"
              : isDockVisible
                ? "pb-[calc(8.5rem+env(safe-area-inset-bottom,0px))] lg:pb-28"
                : "pb-[calc(5.5rem+env(safe-area-inset-bottom,0px))] lg:pb-24",
          )}
          tabIndex={-1}
        >
          {children}
        </main>
        <PageHelpPopover />
        <AppDock />
        <AssistantChatWidget />
      </div>
    </HelpTabsProvider>
  );
}
