import { readdirSync, statSync } from "node:fs";
import { join, relative, sep } from "node:path";

import { describe, expect, it } from "vitest";

import { HELP_GUIDES } from "./registry";
import { HELP_ROUTES, matchHelpRoute, resolveHelpKey } from "./routes";

const DASHBOARD_DIR = join(process.cwd(), "src/app/(dashboard)");

/** Rutas reales del admin, en formato de patrón de Next ("/tours/[tourId]"). */
function collectPageRoutes(dir: string): string[] {
  const routes: string[] = [];
  for (const entry of readdirSync(dir)) {
    const full = join(dir, entry);
    if (statSync(full).isDirectory()) {
      if (!entry.startsWith("_")) routes.push(...collectPageRoutes(full));
    } else if (entry === "page.tsx") {
      const rel = relative(DASHBOARD_DIR, dir).split(sep).join("/");
      routes.push(`/${rel}`.replace(/\/\([^)]+\)/g, "") || "/");
    }
  }
  return routes;
}

describe("matchHelpRoute", () => {
  const table = [
    { route: "/tours/[tourId]", key: "detail" },
    { route: "/tours/new", key: "new" },
    { route: "/tours", key: "list" },
  ] as const;

  it("prioriza el segmento estático sobre el dinámico", () => {
    expect(matchHelpRoute("/tours/new", table)).toBe("new");
    expect(matchHelpRoute("/tours/123", table)).toBe("detail");
  });

  it("ignora la barra final y no confunde prefijos", () => {
    expect(matchHelpRoute("/tours/", table)).toBe("list");
    expect(matchHelpRoute("/toursx", table)).toBeNull();
    expect(matchHelpRoute("/tours/1/extra", table)).toBeNull();
  });
});

describe("HELP_ROUTES", () => {
  const pages = collectPageRoutes(DASHBOARD_DIR);

  it.each(pages)("la página %s tiene guía", (route) => {
    const sample = route.replace(/\[[^\]]+\]/g, "abc-123");
    expect(resolveHelpKey(sample)).not.toBeNull();
  });

  it("no declara rutas que ya no existen", () => {
    const stale = HELP_ROUTES.map((r) => r.route).filter(
      (r) => !pages.includes(r),
    );
    expect(stale).toEqual([]);
  });

  it("toda guía del registro está enlazada a alguna ruta", () => {
    const used = new Set(HELP_ROUTES.map((r) => r.key));
    const orphans = Object.keys(HELP_GUIDES).filter(
      (k) => !used.has(k as never),
    );
    expect(orphans).toEqual([]);
  });
});
