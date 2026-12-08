"use client";

import { useEffect, useRef, useState } from "react";
import type { PanelImperativeHandle } from "react-resizable-panels";
import {
  ResizableHandle,
  ResizablePanel,
  ResizablePanelGroup,
} from "@/components/ui/resizable";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { cn } from "@/lib/utils";

/**
 * Hook genérico para matchMedia. Devuelve `false` en SSR/primer render
 * para evitar layout shifts y se actualiza al montarse.
 */
function useMatchMedia(query: string): boolean {
  const [matches, setMatches] = useState(false);
  useEffect(() => {
    const mql = window.matchMedia(query);
    const onChange = () => setMatches(mql.matches);
    setMatches(mql.matches);
    mql.addEventListener("change", onChange);
    return () => mql.removeEventListener("change", onChange);
  }, [query]);
  return matches;
}

export interface TableWithSidePanelProps {
  /** Contenido de la tabla (ya envuelta por `<DataTable .../>`). */
  table: React.ReactNode;
  /**
   * Contenido del panel lateral. Renderízalo como `null` cuando no hay
   * selección — internamente decide si mostrar split, sheet o nada.
   */
  panel?: React.ReactNode | null;
  /** Callback al solicitar cerrar el panel (X, overlay, swipe). */
  onClose: () => void;
  /** Default % del split horizontal (lg+). @default 40 */
  defaultSize?: number;
  /** Mínimo % del panel de detalle (derecha). @default 28 */
  minSize?: number;
  /** Máximo % del panel de detalle (derecha). @default 85 */
  maxSize?: number;
  /**
   * Mínimo % del panel de la tabla (izquierda). Por defecto bajo para poder
   * arrastrar el separador y dar casi todo el ancho al detalle (la tabla hace scroll horizontal).
   * @default 15
   */
  tableMinSize?: number;
  /** Mostrar el grip del handle de resize. @default true */
  showHandle?: boolean;
  /** Clase opcional del contenedor raíz. */
  className?: string;
}

/**
 * Layout responsive que muestra una tabla y un panel lateral con detalle.
 *
 * - `lg+` (≥1024px): split horizontal con `ResizablePanelGroup`. La tabla
 *   se encoge a la izquierda; el panel a la derecha es colapsable y
 *   redimensionable.
 * - `md` (768–1023px) y `<md`: el panel se muestra en un `Sheet` derecho
 *   por encima de la tabla (con overlay). En pantallas pequeñas ocupa casi
 *   toda la pantalla.
 */
export function TableWithSidePanel({
  table,
  panel,
  onClose,
  defaultSize = 40,
  minSize = 28,
  maxSize = 85,
  tableMinSize = 15,
  showHandle = true,
  className,
}: TableWithSidePanelProps) {
  const isDesktop = useMatchMedia("(min-width: 1124px)");
  const panelRef = useRef<PanelImperativeHandle>(null);
  const isOpen = !!panel;

  // Re-expand panel cuando vuelve a haber selección tras un colapso manual.
  // react-resizable-panels v4: los números en resize() son píxeles; usar "%" para porcentaje.
  useEffect(() => {
    if (isOpen && isDesktop) {
      panelRef.current?.resize(`${defaultSize}%`);
    }
  }, [isOpen, isDesktop, defaultSize]);

  // Sin panel: solo la tabla a ancho completo (evita que el grupo resizable
  // deje proporciones “atascadas” al cerrar).
  if (isDesktop && !isOpen) {
    return (
      <div className={cn("h-full w-full min-w-0", className)}>
        <div className="min-w-0 overflow-x-auto">{table}</div>
      </div>
    );
  }

  if (isDesktop) {
    return (
      <div className={cn("h-full min-h-0 w-full", className)}>
        <ResizablePanelGroup
          key="split-open"
          orientation="horizontal"
          className="flex h-full min-h-0 w-full min-w-0"
        >
          {/*
            min-w-0: permite que esta columna sea más angosta que el ancho intrínseco
            de la tabla; el scroll horizontal queda en la tabla y no “roba” todo el ancho
            al panel derecho.
          */}
          <ResizablePanel
            defaultSize={`${100 - defaultSize}%`}
            minSize={`${tableMinSize}%`}
            className="min-h-0"
          >
            <div className="flex h-full min-h-0 min-w-0 flex-col overflow-hidden pr-0 lg:pr-3">
              {table}
            </div>
          </ResizablePanel>
          <ResizableHandle withHandle={showHandle} />
          <ResizablePanel
            panelRef={panelRef}
            defaultSize={`${defaultSize}%`}
            minSize={`${minSize}%`}
            maxSize={`${maxSize}%`}
            collapsible
            collapsedSize="0%"
            className="min-h-0"
            onResize={(size, _id, prevSize) => {
              if (
                size.asPercentage === 0 &&
                prevSize &&
                prevSize.asPercentage > 0
              ) {
                onClose();
              }
            }}
          >
            <div className="h-full min-h-0 min-w-0 overflow-hidden border bg-card pl-3">
              {panel}
            </div>
          </ResizablePanel>
        </ResizablePanelGroup>
      </div>
    );
  }

  // < lg: tabla a ancho completo + Sheet derecho con el panel.
  return (
    <div className={cn("h-full w-full min-w-0", className)}>
      {table}
      <Sheet open={isOpen} onOpenChange={(o) => !o && onClose()}>
        {/*
          SheetHeader/Title deben ir dentro de SheetContent (portal).
          Si quedan como hijos directos de Sheet, se pintan en el flujo de la página
          y pueden verse como una columna estrecha junto a la tabla.
        */}
        <SheetContent
          side="right"
          showCloseButton={false}
          className="w-full max-w-none p-0 sm:max-w-lg md:max-w-xl overflow-hidden"
        >
          <SheetHeader className="sr-only">
            <SheetTitle>Detalle del documento</SheetTitle>
          </SheetHeader>
          {panel}
        </SheetContent>
      </Sheet>
    </div>
  );
}
