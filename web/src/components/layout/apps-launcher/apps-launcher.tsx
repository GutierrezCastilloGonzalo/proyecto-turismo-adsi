"use client";

import {
  closestCenter,
  DndContext,
  type DragEndEvent,
  DragOverlay,
  type DragStartEvent,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import {
  arrayMove,
  rectSortingStrategy,
  SortableContext,
  sortableKeyboardCoordinates,
  useSortable,
} from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";
import Link from "next/link";
import { useEffect, useMemo, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useAuthorization } from "@/hooks/use-authorization";
import {
  APPS_CATALOG,
  APPS_ORDER_STORAGE_KEY,
  type AppDefinition,
} from "@/lib/apps-config";
import { cn } from "@/lib/utils";

interface AppCardVisualProps {
  app: AppDefinition;
  isDragging?: boolean;
}

function AppCardVisual({ app, isDragging = false }: AppCardVisualProps) {
  const Icon = app.icon;

  return (
    <div className="flex flex-col items-center gap-2 select-none sm:gap-3">
      <div
        className={cn(
          "relative flex size-18 items-center justify-center rounded-2xl transition-all duration-200 sm:size-24 md:size-28 sm:rounded-3xl",
          app.bgClass,
          isDragging
            ? "scale-105 shadow-[0_20px_35px_rgba(0,0,0,0.2)] ring-2 ring-primary/40"
            : "shadow-[0_4px_16px_rgba(0,0,0,0.03)] group-hover:-translate-y-1 group-hover:shadow-[0_8px_20px_rgba(0,0,0,0.06)]",
        )}
      >
        <Icon
          strokeWidth={1.5}
          className={cn(
            "size-8 transition-transform duration-200 sm:size-10 md:size-11",
            !isDragging && "group-hover:scale-105",
            app.iconColorClass,
          )}
        />
        {app.beta ? (
          <Badge
            variant="warning"
            className="absolute -top-1.5 -right-1.5 sm:-top-2 sm:-right-2"
          >
            Beta
          </Badge>
        ) : null}
      </div>

      <span className="line-clamp-2 max-w-[84px] text-center font-sans text-xs font-medium tracking-tight text-foreground leading-tight transition-colors sm:max-w-[110px] sm:text-sm md:max-w-[130px] md:text-base group-hover:text-foreground/80">
        {app.title}
      </span>
    </div>
  );
}

interface SortableAppCardProps {
  app: AppDefinition;
  isAnyDragging: boolean;
}

function SortableAppCard({ app, isAnyDragging }: SortableAppCardProps) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({
    id: app.id,
  });

  const style = {
    transform: CSS.Translate.toString(transform),
    transition,
    opacity: isDragging ? 0.2 : 1,
  };

  const handleClick = (e: React.MouseEvent) => {
    if (isDragging || isAnyDragging) {
      e.preventDefault();
      e.stopPropagation();
    }
  };

  return (
    <div
      ref={setNodeRef}
      style={style}
      {...attributes}
      {...listeners}
      className="flex justify-center touch-manipulation"
    >
      <Link
        href={app.href}
        onClick={handleClick}
        draggable={false}
        className={cn(
          "group flex flex-col items-center gap-2 rounded-2xl outline-none focus-visible:ring-2 focus-visible:ring-primary sm:gap-3",
          isAnyDragging && !isDragging && "animate-jiggle",
        )}
      >
        <AppCardVisual app={app} isDragging={false} />
      </Link>
    </div>
  );
}

export function AppsLauncher() {
  const { preferences, updateLauncherOrder } = useAccountPreferences();
  const [items, setItems] = useState<AppDefinition[]>(APPS_CATALOG);
  const [activeApp, setActiveApp] = useState<AppDefinition | null>(null);
  const { canAccessPermission, isSuperAdmin } = useAuthorization();

  const sensors = useSensors(
    useSensor(MouseSensor, {
      activationConstraint: {
        distance: 10,
      },
    }),
    useSensor(TouchSensor, {
      activationConstraint: {
        delay: 250,
        tolerance: 8,
      },
    }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  );

  // Sincronizar orden desde preferencias del backend (con fallback a local/default)
  useEffect(() => {
    const savedOrder = preferences?.launcherAppOrder?.length
      ? preferences.launcherAppOrder
      : (() => {
          try {
            const raw = localStorage.getItem(APPS_ORDER_STORAGE_KEY);
            return raw ? JSON.parse(raw) : null;
          } catch {
            return null;
          }
        })();

    if (savedOrder && Array.isArray(savedOrder)) {
      const ordered = [...APPS_CATALOG].sort((a, b) => {
        const idxA = savedOrder.indexOf(a.id);
        const idxB = savedOrder.indexOf(b.id);
        if (idxA === -1 && idxB === -1) return 0;
        if (idxA === -1) return 1;
        if (idxB === -1) return -1;
        return idxA - idxB;
      });
      setItems(ordered);
    }
  }, [preferences?.launcherAppOrder]);

  const handleDragStart = (event: DragStartEvent) => {
    const found = items.find((i) => i.id === event.active.id) ?? null;
    setActiveApp(found);
  };

  const handleDragOver = (event: DragEndEvent) => {
    const { active, over } = event;
    if (!over || active.id === over.id) return;

    setItems((currentItems) => {
      const oldIndex = currentItems.findIndex((i) => i.id === active.id);
      const newIndex = currentItems.findIndex((i) => i.id === over.id);
      if (oldIndex === -1 || newIndex === -1) return currentItems;
      return arrayMove(currentItems, oldIndex, newIndex);
    });
  };

  const handleDragEnd = (_event: DragEndEvent) => {
    setTimeout(() => {
      setActiveApp(null);
    }, 50);

    // Guardar estado final reordenado
    setItems((currentItems) => {
      const updatedIds = currentItems.map((i) => i.id);
      try {
        localStorage.setItem(
          APPS_ORDER_STORAGE_KEY,
          JSON.stringify(updatedIds),
        );
      } catch {
        // Ignore
      }
      updateLauncherOrder(updatedIds);
      return currentItems;
    });
  };

  const handleDragCancel = () => {
    setTimeout(() => {
      setActiveApp(null);
    }, 50);
  };

  const visibleApps = useMemo(() => {
    return items.filter((app) => {
      if (!app.permission || isSuperAdmin) return true;
      const [res, act] = app.permission.split(":");
      return canAccessPermission(res, act || "ViewResource");
    });
  }, [items, canAccessPermission, isSuperAdmin]);

  return (
    <div className="flex flex-1 flex-col items-center justify-center p-6 sm:p-12">
      <DndContext
        sensors={sensors}
        collisionDetection={closestCenter}
        onDragStart={handleDragStart}
        onDragOver={handleDragOver}
        onDragEnd={handleDragEnd}
        onDragCancel={handleDragCancel}
      >
        <SortableContext
          items={visibleApps.map((a) => a.id)}
          strategy={rectSortingStrategy}
        >
          <div className="grid w-full max-w-xs grid-cols-3 justify-items-center gap-x-3 gap-y-6 sm:max-w-2xl sm:grid-cols-4 sm:gap-8 md:max-w-3xl md:grid-cols-5">
            {visibleApps.map((app) => (
              <SortableAppCard
                key={app.id}
                app={app}
                isAnyDragging={Boolean(activeApp)}
              />
            ))}
          </div>
        </SortableContext>

        <DragOverlay dropAnimation={null}>
          {activeApp ? (
            <div className="cursor-grabbing">
              <AppCardVisual app={activeApp} isDragging />
            </div>
          ) : null}
        </DragOverlay>
      </DndContext>
    </div>
  );
}
