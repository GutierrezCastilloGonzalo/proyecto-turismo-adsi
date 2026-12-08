"use client";

import { useMemo, useState } from "react";
import { ComposableMap, Geographies, Geography } from "react-simple-maps";

import { cn } from "@/lib/utils";
import { getCountryName, getIso2FromGeo } from "./countries-iso";

// Archivo TopoJSON a escala 50m (241 países y territorios completos con fronteras precisas)
const GEO_URL = "/geo/countries-50m.json";

interface WorldHeatmapProps {
  nationalities: { country: string; paxCount: number | string }[];
  className?: string;
}

export function WorldHeatmap({ nationalities, className }: WorldHeatmapProps) {
  const [hovered, setHovered] = useState<{
    name: string;
    code: string;
    count: number;
    x: number;
    y: number;
  } | null>(null);

  // Mapeo rápido de código ISO-2 a cantidad de pasajeros
  const countsByIso2 = useMemo(() => {
    const map = new Map<string, number>();
    for (const item of nationalities) {
      if (item.country) {
        map.set(item.country.toUpperCase(), Number(item.paxCount ?? 0));
      }
    }
    return map;
  }, [nationalities]);

  // Total de pasajeros y valor máximo para calcular la intensidad del color
  const maxPax = useMemo(() => {
    let max = 0;
    for (const count of countsByIso2.values()) {
      if (count > max) max = count;
    }
    return Math.max(max, 1);
  }, [countsByIso2]);

  return (
    <div
      className={cn("relative w-full overflow-hidden select-none", className)}
    >
      {/* Tooltip flotante en hover */}
      {hovered && (
        <div
          className="pointer-events-none absolute z-20 -translate-x-1/2 -translate-y-full rounded-md border border-border/80 bg-background/95 px-2.5 py-1 text-xs shadow-md backdrop-blur-xs transition-transform"
          style={{
            left: `${hovered.x}px`,
            top: `${hovered.y - 8}px`,
          }}
        >
          <div className="flex items-center gap-1.5 font-medium text-foreground">
            {hovered.code && hovered.code !== "—" && (
              <span className="font-mono text-[10px] text-muted-foreground">
                {hovered.code}
              </span>
            )}
            <span>{hovered.name}</span>
          </div>
          <div className="text-[11px] font-semibold text-primary">
            {hovered.count} {hovered.count === 1 ? "pasajero" : "pasajeros"}
          </div>
        </div>
      )}

      <ComposableMap
        projection="geoMercator"
        projectionConfig={{
          scale: 115,
          center: [0, 20],
        }}
        width={800}
        height={400}
        className="size-full max-h-[380px] lg:max-h-[440px]"
      >
        <Geographies geography={GEO_URL}>
          {({ geographies }) =>
            geographies.map((geo) => {
              // Omitir Antártida para centrar el mapa en los continentes habitados
              if (geo.properties?.name === "Antarctica" || geo.id === "010") {
                return null;
              }

              const numericId = String(geo.id);
              const iso2 = getIso2FromGeo(numericId, geo.properties?.name);
              const count = iso2 ? (countsByIso2.get(iso2) ?? 0) : 0;
              const hasPax = count > 0;
              const countryName = getCountryName(
                iso2 || geo.properties?.name || "País",
              );

              // Intensidad del color primario (0.35 a 1.0)
              const ratio = count / maxPax;
              const opacity = Math.min(Math.max(0.35 + ratio * 0.65, 0.35), 1);
              const fill = hasPax
                ? `color-mix(in srgb, var(--primary) ${Math.round(opacity * 100)}%, transparent)`
                : "var(--muted)";

              return (
                <Geography
                  key={geo.rsmKey}
                  geography={geo}
                  fill={fill}
                  stroke="var(--border)"
                  strokeWidth={hasPax ? 0.8 : 0.4}
                  className={cn(
                    "outline-none transition-colors",
                    hasPax
                      ? "cursor-pointer hover:stroke-primary hover:brightness-110"
                      : "hover:fill-accent hover:stroke-foreground/30",
                  )}
                  onMouseEnter={(evt) => {
                    const rect = evt.currentTarget
                      .closest("div")
                      ?.getBoundingClientRect();
                    if (rect) {
                      setHovered({
                        name: countryName,
                        code: iso2 || "—",
                        count,
                        x: evt.clientX - rect.left,
                        y: evt.clientY - rect.top,
                      });
                    }
                  }}
                  onMouseLeave={() => setHovered(null)}
                />
              );
            })
          }
        </Geographies>
      </ComposableMap>

      {/* Leyenda sutil al pie del mapa */}
      <div className="mt-1 flex items-center justify-between px-2 text-[11px] text-muted-foreground">
        <div className="flex items-center gap-2">
          <span>Intensidad:</span>
          <div className="flex items-center gap-1">
            <span className="size-2.5 rounded-xs bg-muted border border-border" />
            <span>0</span>
            <span className="h-2 w-12 rounded-xs bg-gradient-to-r from-primary/30 to-primary" />
            <span className="font-semibold text-foreground">{maxPax} Pax</span>
          </div>
        </div>
        <span className="hidden sm:inline text-[10px]">
          Pasa el cursor sobre un país para ver el detalle
        </span>
      </div>
    </div>
  );
}
