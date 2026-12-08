"use client";

import {
  ArrowRightIcon,
  CheckIcon,
  ChevronDownIcon,
  RouteIcon,
} from "lucide-react";
import { useState } from "react";

import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import { cn } from "@/lib/utils";

import { tariffPermissions } from "../_constants/pricing-permissions";
import { useTourAttributeLines } from "../_hooks/use-tour-attribute-lines";
import { useTourBookingReadiness } from "../_hooks/use-tour-booking-readiness";
import { useTourTariff } from "../_hooks/use-tour-tariff";
import { type TourResponse, tourDisplayName } from "../_types/tour";
import { variantGeneratingLines } from "./pricing/combination-picker";
import { TABS, type TabValue } from "./tour-detail-tabs";

type Props = {
  tour: TourResponse;
  activeTab: TabValue;
  activeSubtab?: string | null;
  onNavigateToTab: (tab: TabValue, subtab?: "costs" | "tariff") => void;
};

/**
 * Una parada de la hoja de ruta: una por pestaña, en el orden de la ficha.
 * `notes` es lo que hay cargado (o lo que falta) dicho con datos reales, no
 * con un "incompleto" genérico.
 */
type Waypoint = {
  tab: TabValue;
  subtab?: "costs" | "tariff";
  done: boolean;
  optional?: boolean;
  notes: string[];
};

function plural(n: number, one: string, many: string) {
  return `${n} ${n === 1 ? one : many}`;
}

function listNames(names: string[], max = 3) {
  if (names.length <= max) return names.join(", ");
  return `${names.slice(0, max).join(", ")} +${names.length - max}`;
}

/** Números de día que faltan entre 1 y `days`. */
function missingDays(loaded: number[], days: number) {
  const present = new Set(loaded);
  const gaps: number[] = [];
  for (let day = 1; day <= days; day++) {
    if (!present.has(day)) gaps.push(day);
  }
  return gaps;
}

export function TourBookingReadiness({
  tour,
  activeTab,
  activeSubtab,
  onNavigateToTab,
}: Props) {
  const { canAccessPermission } = useAuthorization();
  const canViewTariff = canAccessPermission(
    tariffPermissions.view.resource,
    tariffPermissions.view.action,
  );

  const days = Number(tour.days);
  const readiness = useTourBookingReadiness(tour.id);
  const tariff = useTourTariff(tour.id, canViewTariff);
  const attributeLines = useTourAttributeLines(tour.id, canViewTariff);

  const [collapsed, setCollapsed] = useState(false);

  const stillLoading =
    readiness.isLoading ||
    (canViewTariff && (tariff.isLoading || attributeLines.isLoading));

  if (stillLoading || !readiness.data) return <RouteSkeleton />;

  const summary = readiness.data;

  // ── Datos ──────────────────────────────────────────────────────────────
  const name = tourDisplayName(tour);
  const datos: Waypoint = {
    tab: "details",
    done: Boolean(name) && days > 0,
    notes: [
      name ?? "Sin nombre en español",
      `${plural(days, "día", "días")} / ${plural(Number(tour.nights), "noche", "noches")}`,
    ],
  };

  // int32 llega como number | string desde el generador de OpenAPI; se normaliza una sola vez
  // acá en vez de envolver cada uso con Number(...) más abajo.
  const photoCount = Number(summary.photoCount);
  const includedServiceCount = Number(summary.includedServiceCount);
  const excludedServiceCount = Number(summary.excludedServiceCount);
  const recommendationCount = Number(summary.recommendationCount);

  // ── Itinerario ─────────────────────────────────────────────────────────
  const loadedDays = summary.itineraryDayNumbers.map(Number);
  const gaps = missingDays(loadedDays, days);
  const itinerario: Waypoint = {
    tab: "itinerary",
    done: gaps.length === 0 && loadedDays.length === days,
    notes:
      gaps.length === 0
        ? [`${loadedDays.length}/${days} días con relato`]
        : [
            `${loadedDays.length}/${days} días cargados`,
            `Falta${gaps.length === 1 ? "" : "n"} ${gaps.length === 1 ? "el día" : "los días"} ${listNames(gaps.map(String), 4)}`,
          ],
  };

  // ── Galería ────────────────────────────────────────────────────────────
  const galeria: Waypoint = {
    tab: "gallery",
    done: photoCount >= 1,
    notes:
      photoCount === 0
        ? ["Sin fotos todavía"]
        : [
            plural(photoCount, "foto", "fotos"),
            summary.hasCoverPhoto ? "Portada elegida" : "Sin portada marcada",
          ],
  };

  // ── Servicios ──────────────────────────────────────────────────────────
  const servicios: Waypoint = {
    tab: "services",
    done: includedServiceCount >= 1,
    notes:
      includedServiceCount === 0
        ? ["Ningún servicio marcado como incluido"]
        : [
            `${plural(includedServiceCount, "incluido", "incluidos")} · ${plural(excludedServiceCount, "no incluido", "no incluidos")}`,
            listNames(summary.includedServiceNames),
          ],
  };

  // ── Recomendaciones ────────────────────────────────────────────────────
  const recomendaciones: Waypoint = {
    tab: "recommendations",
    done: recommendationCount >= 1,
    notes:
      recommendationCount === 0
        ? ["Sin recomendaciones para el viajero"]
        : [
            plural(recommendationCount, "recomendación", "recomendaciones"),
            listNames(summary.recommendationNames),
          ],
  };

  const costeo: Waypoint = {
    tab: "rates",
    subtab: "costs",
    optional: true,
    done: tariff.data?.basePriceSource === "Calculated",
    notes:
      tariff.data?.basePriceSource === "Calculated"
        ? ["Precio base calculado desde los costos"]
        : [
            "Recomendado para sugerir el precio base",
            "También puedes cargarlo manualmente",
          ],
  };

  // ── Precios ────────────────────────────────────────────────────────────
  const waypoints: Waypoint[] = [
    datos,
    itinerario,
    galeria,
    servicios,
    recomendaciones,
  ];
  if (canViewTariff) {
    waypoints.push(costeo);
    const requiredLines = variantGeneratingLines(attributeLines.data ?? []);
    const linesWithoutValues = requiredLines.filter(
      (line) => !line.values.some((v) => v.isActive),
    );
    const notes: string[] = [];
    if (tariff.data) {
      notes.push(
        `Base ${Number(tariff.data.basePrice).toFixed(2)} ${tariff.data.currency}`,
      );
    } else {
      notes.push("Sin tarifario base");
    }
    if (requiredLines.length === 0) {
      notes.push("Sin criterios: precio único");
    }
    for (const line of requiredLines) {
      const active = line.values.filter((v) => v.isActive);
      const label = line.attributeName ?? line.attributeCode;
      notes.push(
        active.length === 0
          ? `${label}: sin opciones activas`
          : `${label}: ${listNames(active.map((v) => v.valueName ?? v.valueCode))}`,
      );
    }
    waypoints.push({
      tab: "rates",
      subtab: "tariff",
      done: Boolean(tariff.data) && linesWithoutValues.length === 0,
      notes,
    });
  }

  const total = waypoints.length;
  const requiredWaypoints = waypoints.filter((w) => !w.optional);
  const doneCount = requiredWaypoints.filter((w) => w.done).length;
  const ready = doneCount === requiredWaypoints.length;
  const nextStop = requiredWaypoints.find((w) => !w.done);

  return (
    <section
      aria-label="Hoja de ruta del tour"
      className="overflow-hidden rounded-xl border border-brand-border bg-card"
    >
      {/* Cabecera: micro-etiqueta + estado + anillo de avance */}
      <button
        type="button"
        onClick={() => setCollapsed((prev) => !prev)}
        aria-expanded={!collapsed}
        className="flex w-full items-center gap-3 px-4 py-3 text-left transition-colors hover:bg-muted/40"
      >
        <ProgressRing value={doneCount} max={total} />
        <div className="min-w-0 flex-1">
          <span className="flex items-center gap-1.5 text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
            <RouteIcon className="size-3.5 shrink-0" />
            Hoja de ruta
          </span>
          <p className="mt-0.5 truncate font-heading text-base font-semibold text-foreground">
            {ready
              ? "Listo para vender"
              : `${plural(total - doneCount, "parada pendiente", "paradas pendientes")}`}
          </p>
        </div>
        <ChevronDownIcon
          className={cn(
            "size-4 shrink-0 text-muted-foreground transition-transform duration-200",
            collapsed ? "-rotate-90" : "",
          )}
        />
      </button>

      {collapsed ? null : (
        <>
          <ol className="border-t border-brand-border px-4 pt-4 pb-2">
            {waypoints.map((waypoint, index) => (
              <WaypointRow
                key={`${waypoint.tab}-${waypoint.subtab ?? "default"}`}
                index={index + 1}
                waypoint={waypoint}
                isLast={index === waypoints.length - 1}
                isCurrent={
                  activeTab === waypoint.tab &&
                  (!waypoint.subtab || waypoint.subtab === activeSubtab)
                }
                isNext={nextStop === waypoint}
                onGo={() => onNavigateToTab(waypoint.tab, waypoint.subtab)}
              />
            ))}
          </ol>

          {ready ? (
            <div className="flex justify-end px-4 pt-1 pb-4">
              <ReadyStamp />
            </div>
          ) : null}
        </>
      )}
    </section>
  );
}

function tabLabel(tab: TabValue, subtab?: Waypoint["subtab"]) {
  if (tab === "rates" && subtab === "costs") return "Precios · Costeo";
  if (tab === "rates" && subtab === "tariff") return "Precios · Tarifario";
  return TABS.find((t) => t.value === tab)?.label ?? tab;
}

function WaypointRow({
  index,
  waypoint,
  isLast,
  isCurrent,
  isNext,
  onGo,
}: {
  index: number;
  waypoint: Waypoint;
  isLast: boolean;
  isCurrent: boolean;
  isNext: boolean;
  onGo: () => void;
}) {
  const { done, tab, optional, subtab, notes } = waypoint;
  return (
    <li className="relative flex gap-3 pb-4">
      {/* El sendero: línea vertical que une paradas. Sólida hasta la última
          parada hecha, punteada de ahí en adelante. */}
      {isLast ? null : (
        <span
          aria-hidden
          className={cn(
            "absolute top-7 bottom-0 left-[13px] w-px",
            done
              ? "bg-primary/60"
              : "border-l border-dashed border-muted-foreground/40",
          )}
        />
      )}

      <span
        aria-hidden
        className={cn(
          "relative z-10 flex size-7 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold tabular-nums transition-colors",
          done
            ? "bg-primary text-primary-foreground"
            : "border border-dashed border-muted-foreground/60 bg-card text-muted-foreground",
          isNext && !done ? "border-solid border-primary text-primary" : "",
          isCurrent
            ? "ring-2 ring-primary/25 ring-offset-2 ring-offset-card"
            : "",
        )}
      >
        {done ? <CheckIcon className="size-3.5" strokeWidth={3} /> : index}
      </span>

      <div className="min-w-0 flex-1 pt-0.5">
        <div className="flex items-center justify-between gap-2">
          <button
            type="button"
            onClick={onGo}
            className="truncate text-left text-sm font-medium text-foreground hover:underline"
          >
            {tabLabel(tab, subtab)}
          </button>
          {isCurrent ? (
            <span className="shrink-0 rounded bg-muted px-1.5 py-0.5 text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
              Estás aquí
            </span>
          ) : isNext ? (
            <button
              type="button"
              onClick={onGo}
              className="inline-flex shrink-0 items-center gap-1 rounded bg-primary/10 px-1.5 py-0.5 text-[10px] font-medium tracking-wide text-primary uppercase transition-colors hover:bg-primary hover:text-primary-foreground"
            >
              Siguiente
              <ArrowRightIcon className="size-3" />
            </button>
          ) : null}
        </div>
        {optional ? (
          <span className="mt-0.5 inline-flex rounded bg-amber-500/10 px-1.5 py-0.5 text-[10px] font-medium tracking-wide text-amber-700 uppercase dark:text-amber-300">
            Recomendado
          </span>
        ) : null}
        <ul className="mt-0.5 space-y-0.5 text-xs text-muted-foreground">
          {notes.map((note) => (
            <li key={note} className="truncate" title={note}>
              {note}
            </li>
          ))}
        </ul>
      </div>
    </li>
  );
}

/** Anillo de avance: paradas hechas sobre el total, sin porcentaje. */
function ProgressRing({ value, max }: { value: number; max: number }) {
  const radius = 17;
  const circumference = 2 * Math.PI * radius;
  const fraction = max === 0 ? 0 : value / max;
  return (
    <span className="relative flex size-11 shrink-0 items-center justify-center">
      <svg
        viewBox="0 0 44 44"
        className="absolute inset-0 size-full -rotate-90"
        role="img"
        aria-label={`${value} de ${max} paradas completas`}
      >
        <title>{`${value} de ${max} paradas completas`}</title>
        <circle
          cx="22"
          cy="22"
          r={radius}
          fill="none"
          strokeWidth="3"
          className="stroke-muted"
        />
        <circle
          cx="22"
          cy="22"
          r={radius}
          fill="none"
          strokeWidth="3"
          strokeLinecap="round"
          strokeDasharray={circumference}
          strokeDashoffset={circumference * (1 - fraction)}
          className="stroke-primary transition-[stroke-dashoffset] duration-500 ease-out"
        />
      </svg>
      <span className="font-mono text-[11px] font-semibold tabular-nums text-foreground">
        {value}/{max}
      </span>
    </span>
  );
}

/** Sello de aprobación: el remate de la hoja cuando no falta nada. */
function ReadyStamp() {
  return (
    <span
      aria-hidden
      className="inline-block -rotate-6 rounded-md border-2 border-primary px-2.5 py-1 font-heading text-[11px] font-bold tracking-[0.25em] text-primary uppercase shadow-[inset_0_0_0_2px_var(--card),inset_0_0_0_3px_var(--primary)]"
    >
      Apto para venta
    </span>
  );
}

function RouteSkeleton() {
  return (
    <div className="rounded-xl border border-brand-border bg-card p-4">
      <div className="flex items-center gap-3">
        <Skeleton className="size-11 rounded-full" />
        <div className="flex-1 space-y-2">
          <Skeleton className="h-2.5 w-20" />
          <Skeleton className="h-4 w-36" />
        </div>
      </div>
      <div className="mt-5 space-y-4">
        {TABS.map((tab) => (
          <div key={tab.value} className="flex gap-3">
            <Skeleton className="size-7 rounded-full" />
            <div className="flex-1 space-y-1.5">
              <Skeleton className="h-3.5 w-24" />
              <Skeleton className="h-3 w-40" />
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
