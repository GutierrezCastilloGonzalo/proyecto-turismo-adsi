"use client";

import { ThemeProvider } from "next-themes";
import type { ReactNode } from "react";

import { QueryProvider } from "@/components/providers/query-provider";
import { PwaProvider } from "@/components/pwa/pwa-context";
import { ToasterPortal } from "@/components/ui/toaster-portal";
import { TooltipProvider } from "@/components/ui/tooltip";

export function AppProviders({ children }: { children: ReactNode }) {
  return (
    <ThemeProvider attribute="class" defaultTheme="light" enableSystem>
      <QueryProvider>
        <PwaProvider>
          <TooltipProvider>
            {children}
            <ToasterPortal />
          </TooltipProvider>
        </PwaProvider>
      </QueryProvider>
    </ThemeProvider>
  );
}
