import { describe, expect, it } from "vitest";

import { buildTabGroups, type TabGroupRegistration } from "./tab-groups";

const reg = (
  over: Partial<TabGroupRegistration> = {},
): TabGroupRegistration => ({
  id: "tour",
  title: "Pestañas del tour",
  level: 0,
  active: "details",
  tabs: [
    { value: "details", label: "Datos" },
    { value: "rates", label: "Precios" },
  ],
  help: {
    details: { summary: "Ficha" },
    rates: { summary: "Precios" },
    gallery: { summary: "Galería" },
  },
  ...over,
});

describe("buildTabGroups", () => {
  it("muestra solo las pestañas que la barra realmente dibuja, con su label", () => {
    const [group] = buildTabGroups([reg()]);
    expect(group.tabs.map((t) => [t.value, t.label])).toEqual([
      ["details", "Datos"],
      ["rates", "Precios"],
    ]);
    expect(group.tabs[0].content?.summary).toBe("Ficha");
  });

  it("marca la pestaña activa y cae a la primera si no coincide", () => {
    expect(buildTabGroups([reg({ active: "rates" })])[0].active).toBe("rates");
    expect(buildTabGroups([reg({ active: "nope" })])[0].active).toBe("details");
  });

  it("ordena por nivel: barra principal antes que sub-pestañas", () => {
    const groups = buildTabGroups([
      reg({ id: "sub", level: 1 }),
      reg({ id: "main", level: 0 }),
    ]);
    expect(groups.map((g) => g.id)).toEqual(["main", "sub"]);
  });

  it("descarta barras sin pestañas visibles", () => {
    expect(buildTabGroups([reg({ tabs: [] })])).toEqual([]);
  });
});
