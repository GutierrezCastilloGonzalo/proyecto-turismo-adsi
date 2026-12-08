"use client";

import {
  closestCenter,
  DndContext,
  type DragEndEvent,
  KeyboardSensor,
  PointerSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import {
  arrayMove,
  SortableContext,
  sortableKeyboardCoordinates,
  useSortable,
  verticalListSortingStrategy,
} from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";
import { CheckIcon, GripVerticalIcon, PinIcon, PinOffIcon } from "lucide-react";
import { useMemo } from "react";
import { toast } from "sonner";

import {
  FormBand,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Skeleton } from "@/components/ui/skeleton";
import { Slider } from "@/components/ui/slider";
import { Switch } from "@/components/ui/switch";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useAuthorization } from "@/hooks/use-authorization";
import { APPS_CATALOG, type AppDefinition } from "@/lib/apps-config";
import { cn } from "@/lib/utils";
import { useDockStore } from "@/stores/dock-store";

function SortablePinnedApp({
  app,
  disabled,
  onUnpin,
}: {
  app: AppDefinition;
  disabled: boolean;
  onUnpin: (appId: string) => void;
}) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: app.id, disabled });

  const Icon = app.icon;
  const style = {
    transform: CSS.Translate.toString(transform),
    transition,
  };

  return (
    <div
      ref={setNodeRef}
      style={style}
      className={cn(
        "flex items-center gap-2 rounded-xl border border-primary/40 bg-primary/5 p-2.5 shadow-2xs dark:bg-primary/10",
        isDragging && "z-10 opacity-90 shadow-md ring-2 ring-primary/30",
      )}
    >
      <button
        type="button"
        className={cn(
          "flex size-8 shrink-0 touch-none items-center justify-center rounded-lg text-muted-foreground outline-none hover:bg-muted/60 hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring",
          disabled && "pointer-events-none opacity-40",
        )}
        aria-label={`Reordenar ${app.title}`}
        disabled={disabled}
        {...attributes}
        {...listeners}
      >
        <GripVerticalIcon className="size-4" />
      </button>

      <div
        className={cn(
          "flex size-10 shrink-0 items-center justify-center rounded-lg",
          app.bgClass,
        )}
      >
        <Icon size={20} className={app.iconColorClass} />
      </div>

      <p className="min-w-0 flex-1 truncate text-sm font-medium text-foreground">
        {app.title}
      </p>

      <Button
        type="button"
        variant="ghost"
        size="xs"
        onClick={() => onUnpin(app.id)}
        disabled={disabled}
        className="shrink-0 gap-1.5 rounded-lg text-muted-foreground hover:text-foreground"
      >
        <PinOffIcon className="size-3.5" />
        Quitar
      </Button>
    </div>
  );
}

function useDockSection() {
  const {
    preferences,
    isLoading,
    updateDockPins,
    updateDockVisibility,
    updateDockTransparency,
    isUpdatingPins,
    isUpdatingDockVisibility,
  } = useAccountPreferences();
  const isDockVisible = useDockStore((state) => state.isVisible);
  const transparency = useDockStore((state) => state.transparency);
  const setDockVisibility = useDockStore((state) => state.setVisibility);
  const setTransparency = useDockStore((state) => state.setTransparency);
  const { canAccessPermission, isSuperAdmin } = useAuthorization();

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 6 } }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  );

  const allowedApps = useMemo(() => {
    return APPS_CATALOG.filter((app) => {
      if (!app.permission || isSuperAdmin) return true;
      const [res, act] = app.permission.split(":");
      return canAccessPermission(res, act || "ViewResource");
    });
  }, [canAccessPermission, isSuperAdmin]);

  const maxPins = Number(preferences?.maxPinnedDockApps ?? 8);
  const pinnedIds = preferences?.pinnedDockAppIds ?? [];

  const pinnedApps = useMemo(() => {
    const byId = new Map(allowedApps.map((app) => [app.id, app]));
    return pinnedIds
      .map((id) => byId.get(id))
      .filter((app): app is AppDefinition => Boolean(app));
  }, [allowedApps, pinnedIds]);

  const availableApps = useMemo(() => {
    const pinned = new Set(pinnedIds);
    return allowedApps.filter((app) => !pinned.has(app.id));
  }, [allowedApps, pinnedIds]);

  const handleTransparency = async (nextVal: number) => {
    const previous = transparency;
    setTransparency(nextVal);
    try {
      await updateDockTransparency(nextVal);
    } catch {
      setTransparency(previous);
      toast.error("No se pudo guardar el cristal del Dock");
    }
  };

  const handleToggleDock = async (nextVal: boolean) => {
    const previous = isDockVisible;
    setDockVisibility(nextVal);
    try {
      await updateDockVisibility(nextVal);
      if (nextVal && pinnedIds.length === 0) {
        toast.info("Fija al menos una aplicación para verla en el Dock.");
      } else {
        toast.success(nextVal ? "Barra Dock activada" : "Barra Dock oculta");
      }
    } catch {
      setDockVisibility(previous);
      toast.error("No se pudo actualizar la visibilidad del Dock");
    }
  };

  const handlePin = async (appId: string) => {
    if (!isDockVisible) return;
    if (pinnedIds.length >= maxPins) {
      toast.error(`Solo puedes fijar un máximo de ${maxPins} aplicaciones.`);
      return;
    }
    try {
      await updateDockPins([...pinnedIds, appId]);
      toast.success("Aplicación fijada en el Dock");
    } catch {
      toast.error("No se pudo fijar la aplicación");
    }
  };

  const handleUnpin = async (appId: string) => {
    try {
      await updateDockPins(pinnedIds.filter((id) => id !== appId));
      toast.success("Aplicación retirada del Dock");
    } catch {
      toast.error("No se pudo quitar la aplicación");
    }
  };

  const handleClearPins = async () => {
    if (pinnedIds.length === 0) return;
    try {
      await updateDockPins([]);
      toast.success("Se quitaron todas las aplicaciones fijadas");
    } catch {
      toast.error("No se pudieron quitar las aplicaciones fijadas");
    }
  };

  const handleDragEnd = async (event: DragEndEvent) => {
    const { active, over } = event;
    if (!over || active.id === over.id) return;

    const oldIndex = pinnedIds.indexOf(String(active.id));
    const newIndex = pinnedIds.indexOf(String(over.id));
    if (oldIndex < 0 || newIndex < 0) return;

    const next = arrayMove(pinnedIds, oldIndex, newIndex);
    try {
      await updateDockPins(next);
    } catch {
      toast.error("No se pudo guardar el orden del Dock");
    }
  };

  const pinsDisabled = isUpdatingPins || !isDockVisible;

  return {
    isLoading,
    isDockVisible,
    transparency,
    isUpdatingDockVisibility,
    handleToggleDock,
    handleTransparency,
    setTransparency,
    maxPins,
    pinnedIds,
    pinnedApps,
    availableApps,
    pinsDisabled,
    sensors,
    handleDragEnd,
    handleUnpin,
    handleClearPins,
    handlePin,
  };
}

export function DockVisibilitySection() {
  const {
    isDockVisible,
    transparency,
    isUpdatingDockVisibility,
    handleToggleDock,
    handleTransparency,
    setTransparency,
  } = useDockSection();

  return (
    <FormSection
      title="Barra Dock"
      description="Accesos rápidos entre módulos. El cristal en 20% es el aspecto por defecto."
    >
      <div className="flex flex-wrap items-center gap-3">
        <div className="flex min-w-40 flex-1 items-center gap-2.5">
          <Label className="shrink-0 text-xs text-muted-foreground">
            Cristal
          </Label>
          <Slider
            className="max-w-40"
            min={0}
            max={100}
            step={1}
            value={transparency}
            onValueChange={(value) => {
              const next = typeof value === "number" ? value : value[0];
              if (typeof next === "number") setTransparency(next);
            }}
            onValueCommitted={(value) => {
              const next = typeof value === "number" ? value : value[0];
              if (typeof next === "number") void handleTransparency(next);
            }}
            aria-label="Transparencia del Dock"
          />
          <span className="w-8 text-right text-xs tabular-nums text-muted-foreground">
            {transparency}
          </span>
        </div>
        <div className="flex items-center gap-2.5">
          <Label
            htmlFor="dock-visibility"
            className="text-xs text-muted-foreground"
          >
            {isDockVisible ? "Visible" : "Oculta"}
          </Label>
          <Switch
            id="dock-visibility"
            checked={isDockVisible}
            disabled={isUpdatingDockVisibility}
            onCheckedChange={handleToggleDock}
          />
        </div>
      </div>
    </FormSection>
  );
}

export function DockPinsSection() {
  const {
    isLoading,
    isDockVisible,
    maxPins,
    pinnedIds,
    pinnedApps,
    availableApps,
    pinsDisabled,
    sensors,
    handleDragEnd,
    handleUnpin,
    handleClearPins,
    handlePin,
  } = useDockSection();

  return (
    <FormBand
      description={`Hasta ${maxPins} apps fijadas. Arrastra el asa para cambiar el orden en el Dock.${
        !isDockVisible ? " Activa el Dock para usar estas fijaciones." : ""
      }`}
    >
      <div className={cn(!isDockVisible && "pointer-events-none opacity-55")}>
        {isLoading ? (
          <FormRow>
            <div className="space-y-2">
              {Array.from({ length: 3 }).map((_, i) => (
                <Skeleton key={`pin-${i}`} className="h-14 rounded-xl" />
              ))}
            </div>
            <div className="space-y-2">
              {Array.from({ length: 3 }).map((_, i) => (
                <Skeleton key={`avail-${i}`} className="h-14 rounded-xl" />
              ))}
            </div>
          </FormRow>
        ) : (
          <FormRow>
            <FormSection
              title="Aplicaciones fijadas"
              description={`${pinnedIds.length} / ${maxPins}`}
            >
              {pinnedApps.length === 0 ? (
                <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
                  Ninguna app fijada. El Dock solo mostrará el acceso al
                  lanzador hasta que fijes al menos una.
                </p>
              ) : (
                <DndContext
                  sensors={sensors}
                  collisionDetection={closestCenter}
                  onDragEnd={handleDragEnd}
                >
                  <SortableContext
                    items={pinnedIds}
                    strategy={verticalListSortingStrategy}
                  >
                    <div className="space-y-2">
                      {pinnedApps.map((app) => (
                        <SortablePinnedApp
                          key={app.id}
                          app={app}
                          disabled={pinsDisabled}
                          onUnpin={handleUnpin}
                        />
                      ))}
                    </div>
                  </SortableContext>
                </DndContext>
              )}

              {pinnedIds.length > 0 ? (
                <div className="flex justify-end">
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    onClick={handleClearPins}
                    disabled={pinsDisabled}
                    className="text-muted-foreground hover:text-foreground"
                  >
                    Quitar todas las fijadas
                  </Button>
                </div>
              ) : null}
            </FormSection>
            <FormSection
              title="Disponibles para fijar"
              description="Seleccione alguna para fijar en el dock."
            >
              {availableApps.length > 0 ? (
                <div className="space-y-2">
                  {availableApps.map((app) => {
                    const Icon = app.icon;
                    return (
                      <div
                        key={app.id}
                        className="flex items-center justify-between rounded-xl border border-border/60 bg-card p-3.5 transition-all hover:border-border hover:bg-muted/40"
                      >
                        <div className="flex min-w-0 items-center gap-3">
                          <div
                            className={cn(
                              "flex size-10 shrink-0 items-center justify-center rounded-lg",
                              app.bgClass,
                            )}
                          >
                            <Icon size={20} className={app.iconColorClass} />
                          </div>
                          <p className="truncate text-sm font-medium text-foreground">
                            {app.title}
                          </p>
                        </div>
                        <Button
                          type="button"
                          variant="outline"
                          size="xs"
                          onClick={() => handlePin(app.id)}
                          disabled={pinsDisabled}
                          className="shrink-0 gap-1.5 rounded-lg"
                        >
                          <PinIcon className="size-3.5 text-muted-foreground" />
                          Fijar
                        </Button>
                      </div>
                    );
                  })}
                </div>
              ) : pinnedApps.length > 0 ? (
                <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
                  <CheckIcon className="size-3.5" />
                  Todas las apps disponibles están fijadas
                </p>
              ) : (
                <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
                  No hay más apps para fijar.
                </p>
              )}
            </FormSection>
          </FormRow>
        )}
      </div>
    </FormBand>
  );
}
