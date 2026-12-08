"use client";

import {
  BookOpenIcon,
  CheckCircle2Icon,
  CircleHelpIcon,
  CompassIcon,
  InfoIcon,
  LayersIcon,
  LightbulbIcon,
} from "lucide-react";
import { usePathname } from "next/navigation";
import { type ReactNode, useState } from "react";

import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { useRegisteredTabGroups } from "@/lib/help/help-tabs-context";
import { getHelpGuide } from "@/lib/help/registry";
import { resolveHelpKey } from "@/lib/help/routes";
import { SECTION_HELP, type SectionHelpKey } from "@/lib/help/sections";
import { buildTabGroups, type TabGroup } from "@/lib/help/tab-groups";
import type { HelpSection } from "@/lib/help/types";
import { cn } from "@/lib/utils";
import { useDockStore } from "@/stores/dock-store";

// ---------------------------------------------------------------------------
// Piezas compartidas
// ---------------------------------------------------------------------------

function SectionLabel({
  icon,
  children,
}: {
  icon: ReactNode;
  children: ReactNode;
}) {
  return (
    <span className="flex items-center gap-1.5 font-mono text-[10px] tracking-wider text-muted-foreground uppercase">
      {icon}
      {children}
    </span>
  );
}

function HelpTip({ children }: { children: ReactNode }) {
  return (
    <div className="flex items-start gap-1.5 rounded-lg border border-amber-500/30 bg-amber-500/5 p-2 text-[11px] text-foreground">
      <LightbulbIcon className="mt-0.5 size-3.5 shrink-0 text-amber-600 dark:text-amber-400" />
      <span>{children}</span>
    </div>
  );
}

function CheckList({ items }: { items: readonly string[] }) {
  return (
    <ul className="space-y-1 text-[11px] text-muted-foreground">
      {items.map((item) => (
        <li key={item} className="flex items-start gap-1.5">
          <CheckCircle2Icon className="mt-0.5 size-3 shrink-0 text-primary" />
          <span>{item}</span>
        </li>
      ))}
    </ul>
  );
}

// ---------------------------------------------------------------------------
// Pestañas: lo que anuncian las barras montadas en la pantalla
// ---------------------------------------------------------------------------

function TabGroupHelp({ group }: { group: TabGroup }) {
  const [inspected, setInspected] = useState<string | null>(null);
  const shown =
    group.tabs.find((t) => t.value === (inspected ?? group.active)) ??
    group.tabs[0];
  const activeLabel = group.tabs.find((t) => t.value === group.active)?.label;

  return (
    <div className="space-y-2.5 rounded-xl border border-brand-border bg-muted/30 p-3">
      <div className="flex items-center justify-between gap-2">
        <SectionLabel icon={<LayersIcon className="size-3 text-primary" />}>
          {group.title}
        </SectionLabel>
        {activeLabel ? (
          <span className="rounded bg-primary/10 px-1.5 py-0.5 text-[10px] font-medium text-primary">
            Actual: {activeLabel}
          </span>
        ) : null}
      </div>

      {group.tabs.length > 1 ? (
        <div className="flex flex-wrap gap-1">
          {group.tabs.map((tab) => (
            <button
              key={tab.value}
              type="button"
              aria-pressed={tab.value === shown.value}
              onClick={() => setInspected(tab.value)}
              className={cn(
                "rounded-md px-2 py-1 text-[11px] font-medium transition-colors",
                tab.value === shown.value
                  ? "bg-primary text-primary-foreground shadow-2xs"
                  : "bg-card text-muted-foreground hover:bg-muted hover:text-foreground",
              )}
            >
              {tab.label}
            </button>
          ))}
        </div>
      ) : null}

      <div className="space-y-1.5 pt-1 text-xs">
        <p className="font-medium text-foreground">Pestaña «{shown.label}»</p>
        {shown.content ? (
          <>
            <p className="text-[11px] leading-relaxed text-muted-foreground">
              {shown.content.summary}
            </p>
            {shown.content.steps?.length ? (
              <CheckList items={shown.content.steps} />
            ) : null}
            {shown.content.tip ? <HelpTip>{shown.content.tip}</HelpTip> : null}
          </>
        ) : (
          <p className="text-[11px] text-muted-foreground">
            Aún no hay guía para esta pestaña.
          </p>
        )}
      </div>
    </div>
  );
}

// ---------------------------------------------------------------------------
// Guía flotante (única guía de pantalla, abajo a la izquierda en toda la app)
// ---------------------------------------------------------------------------

export function PageHelpPopover({ className }: { className?: string }) {
  const pathname = usePathname();
  const registrations = useRegisteredTabGroups();
  const isDockVisible = useDockStore((state) => state.isVisible);
  const isDockActive = isDockVisible && pathname !== "/";

  const key = resolveHelpKey(pathname);
  if (!key) return null;

  const guide = getHelpGuide(key);
  const groups = buildTabGroups(registrations);

  return (
    <Popover>
      <PopoverTrigger
        type="button"
        aria-label={`Guía de ayuda: ${guide.title}`}
        title="Ver guía paso a paso de esta vista"
        className={cn(
          "fixed left-4 z-40 inline-flex items-center gap-2 rounded-full border border-brand-border bg-card p-2.5 text-sm font-medium text-foreground shadow-xl transition-all duration-300 ease-out hover:border-primary/40 hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary sm:left-6 sm:px-4 sm:py-2.5",
          isDockActive
            ? "bottom-[calc(4.75rem+env(safe-area-inset-bottom,0px))] lg:bottom-[max(1.25rem,env(safe-area-inset-bottom,0px))]"
            : "bottom-[max(1rem,env(safe-area-inset-bottom,0px))] sm:bottom-6",
          className,
        )}
      >
        <CircleHelpIcon className="size-5 text-primary" />
        <span className="hidden sm:inline">Guía</span>
      </PopoverTrigger>

      <PopoverContent
        align="start"
        side="top"
        sideOffset={8}
        className="max-h-[82vh] w-[min(92vw,420px)] space-y-3 overflow-y-auto rounded-2xl border border-brand-border bg-popover p-4 text-popover-foreground shadow-lg"
      >
        <div className="space-y-1 border-b border-brand-border pb-3">
          <div className="flex items-center gap-1.5 font-mono text-[10px] tracking-wider text-primary uppercase">
            <CompassIcon className="size-3 shrink-0" />
            <span>{guide.module}</span>
          </div>
          <h3 className="text-sm font-semibold text-foreground">
            {guide.title}
          </h3>
          <p className="text-xs leading-relaxed text-muted-foreground">
            {guide.summary}
          </p>
        </div>

        {groups.map((group) => (
          // `key` con la activa: al cambiar de pestaña se reinicia la inspección.
          <TabGroupHelp key={`${group.id}:${group.active}`} group={group} />
        ))}

        <div className="space-y-2">
          <SectionLabel icon={<BookOpenIcon className="size-3 text-primary" />}>
            ¿Cómo usar esta pantalla?
          </SectionLabel>
          <ol className="space-y-2 text-xs">
            {guide.steps.map((step, idx) => (
              <li key={step} className="flex items-start gap-2.5">
                <span className="flex size-5 shrink-0 items-center justify-center rounded-full border border-primary/40 bg-primary/10 font-mono text-[10px] font-semibold text-primary">
                  {idx + 1}
                </span>
                <span className="pt-0.5 text-[11px] leading-relaxed text-foreground/90">
                  {step}
                </span>
              </li>
            ))}
          </ol>
        </div>

        {guide.rules?.length ? (
          <div className="space-y-1.5 border-t border-brand-border pt-3">
            <SectionLabel icon={<InfoIcon className="size-3 text-primary" />}>
              Ten en cuenta
            </SectionLabel>
            <ul className="space-y-1 text-[11px] text-muted-foreground">
              {guide.rules.map((rule) => (
                <li key={rule} className="flex items-start gap-1.5">
                  <span className="text-primary">•</span>
                  <span>{rule}</span>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </PopoverContent>
    </Popover>
  );
}

// ---------------------------------------------------------------------------
// "?" de secciones de formulario (FormSection / FormBand)
// ---------------------------------------------------------------------------

export type SectionHelpProp = SectionHelpKey | HelpSection;

export function SectionHelpPopover({
  help,
  className,
}: {
  help: SectionHelpProp;
  className?: string;
}) {
  const section: HelpSection =
    typeof help === "string" ? SECTION_HELP[help] : help;

  return (
    <Popover>
      <PopoverTrigger
        type="button"
        aria-label={`Ayuda: ${section.title}`}
        title={`Ayuda: ${section.title}`}
        className={cn(
          "inline-flex size-5 shrink-0 items-center justify-center rounded-full text-muted-foreground transition-colors hover:bg-muted hover:text-primary focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none",
          className,
        )}
      >
        <CircleHelpIcon className="size-3.5" />
      </PopoverTrigger>

      <PopoverContent
        align="start"
        side="top"
        sideOffset={6}
        className="w-80 space-y-1.5 rounded-xl border border-brand-border bg-popover p-3.5 text-xs text-popover-foreground shadow-lg"
      >
        <h4 className="font-semibold text-foreground">{section.title}</h4>
        <p className="text-[11px] leading-relaxed text-muted-foreground">
          {section.summary}
        </p>
        {section.steps?.length ? <CheckList items={section.steps} /> : null}
        {section.tip ? <HelpTip>{section.tip}</HelpTip> : null}
      </PopoverContent>
    </Popover>
  );
}
