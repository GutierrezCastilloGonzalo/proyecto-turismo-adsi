import { HELP_GUIDES, type HelpKey } from "./registry";

export type HelpRoute<K extends string = HelpKey> = {
  /** Patrón con la misma sintaxis que las carpetas de Next ("/tours/[tourId]"). */
  route: string;
  key: K;
};

/**
 * Una fila por `page.tsx`. `routes.test.ts` falla si aparece una página sin
 * fila, si una fila apunta a una ruta que ya no existe o si una guía queda
 * sin usar.
 */
export const HELP_ROUTES = [
  { route: "/", key: "launcher" },
  { route: "/dashboard", key: "dashboard" },

  { route: "/bookings", key: "bookings.list" },
  { route: "/bookings/new", key: "bookings.new" },
  { route: "/bookings/[bookingId]", key: "bookings.detail" },

  { route: "/tours", key: "tours.list" },
  { route: "/tours/new", key: "tours.new" },
  { route: "/tours/[tourId]", key: "tours.detail" },
  { route: "/tours/labels/categories", key: "tours.labels.categories.list" },
  {
    route: "/tours/labels/categories/new",
    key: "tours.labels.categories.form",
  },
  {
    route: "/tours/labels/categories/[tourCategoryId]",
    key: "tours.labels.categories.form",
  },
  {
    route: "/tours/labels/destinations",
    key: "tours.labels.destinations.list",
  },
  {
    route: "/tours/labels/destinations/new",
    key: "tours.labels.destinations.form",
  },
  {
    route: "/tours/labels/destinations/[destinationId]",
    key: "tours.labels.destinations.form",
  },
  { route: "/tours/labels/tags", key: "tours.labels.tags.list" },
  { route: "/tours/labels/tags/new", key: "tours.labels.tags.form" },
  { route: "/tours/labels/tags/[tagId]", key: "tours.labels.tags.form" },

  { route: "/services", key: "services.list" },
  { route: "/services/new", key: "services.form" },
  { route: "/services/[serviceId]", key: "services.form" },
  { route: "/recommendations", key: "recommendations.list" },
  { route: "/recommendations/new", key: "recommendations.form" },
  { route: "/recommendations/[recommendationId]", key: "recommendations.form" },
  { route: "/variant-attributes", key: "variant-attributes.list" },
  { route: "/variant-attributes/new", key: "variant-attributes.new" },
  {
    route: "/variant-attributes/[attributeId]",
    key: "variant-attributes.detail",
  },
  {
    route: "/variant-attributes/[attributeId]/values/new",
    key: "variant-attributes.value.form",
  },
  {
    route: "/variant-attributes/[attributeId]/values/[valueId]",
    key: "variant-attributes.value.form",
  },

  { route: "/customers", key: "customers.list" },
  { route: "/customers/new", key: "customers.form" },
  { route: "/customers/[customerId]", key: "customers.form" },
  { route: "/customers/[customerId]/edit", key: "customers.form" },
  { route: "/sellers", key: "sellers.list" },
  { route: "/sellers/new", key: "sellers.form" },
  { route: "/sellers/[sellerId]", key: "sellers.form" },
  { route: "/sellers/[sellerId]/edit", key: "sellers.form" },

  { route: "/billing", key: "billing" },

  { route: "/purchase-orders/[orderId]", key: "purchase-orders.detail" },
  { route: "/payables", key: "payables.list" },

  { route: "/suppliers", key: "suppliers.list" },
  { route: "/suppliers/new", key: "suppliers.form" },
  { route: "/suppliers/[supplierId]", key: "suppliers.form" },
  { route: "/suppliers/[supplierId]/edit", key: "suppliers.form" },
  { route: "/suppliers/categories", key: "suppliers.categories.list" },
  { route: "/suppliers/categories/new", key: "suppliers.categories.form" },
  {
    route: "/suppliers/categories/[supplierCategoryId]",
    key: "suppliers.categories.form",
  },
  {
    route: "/suppliers/categories/[supplierCategoryId]/edit",
    key: "suppliers.categories.form",
  },
  { route: "/supplier-categories", key: "suppliers.categories.list" },
  { route: "/supplier-categories/new", key: "suppliers.categories.form" },
  {
    route: "/supplier-categories/[supplierCategoryId]",
    key: "suppliers.categories.form",
  },
  {
    route: "/supplier-categories/[supplierCategoryId]/edit",
    key: "suppliers.categories.form",
  },

  { route: "/exchange-rates", key: "exchange-rates.list" },
  { route: "/exchange-rates/new", key: "exchange-rates.form" },
  { route: "/exchange-rates/[exchangeRateId]", key: "exchange-rates.form" },
  {
    route: "/exchange-rates/[exchangeRateId]/edit",
    key: "exchange-rates.form",
  },
  { route: "/exchange-rates/currencies", key: "currencies.list" },
  { route: "/exchange-rates/currencies/new", key: "currencies.form" },
  { route: "/exchange-rates/currencies/[currencyId]", key: "currencies.form" },
  {
    route: "/exchange-rates/currencies/[currencyId]/edit",
    key: "currencies.form",
  },

  { route: "/languages", key: "languages.list" },
  { route: "/languages/new", key: "languages.form" },
  { route: "/languages/[languageId]", key: "languages.form" },
  { route: "/languages/[languageId]/edit", key: "languages.form" },

  { route: "/incidents", key: "incidents" },
  { route: "/correspondence", key: "correspondence" },
  { route: "/email-deliveries", key: "email-deliveries" },
  { route: "/notifications", key: "notifications" },

  { route: "/users", key: "users.list" },
  { route: "/users/new", key: "users.form" },
  { route: "/users/[userId]", key: "users.form" },
  { route: "/users/[userId]/edit", key: "users.form" },
  { route: "/users/roles", key: "roles.list" },
  { route: "/users/roles/new", key: "roles.form" },
  { route: "/users/roles/[roleId]", key: "roles.form" },
  { route: "/users/roles/[roleId]/edit", key: "roles.form" },
  { route: "/roles", key: "roles.list" },
  { route: "/roles/new", key: "roles.form" },
  { route: "/roles/[roleId]", key: "roles.form" },
  { route: "/roles/[roleId]/edit", key: "roles.form" },

  { route: "/account", key: "account.profile" },
  { route: "/account/profile", key: "account.profile" },
  { route: "/account/preferences", key: "account.preferences" },
  { route: "/account/mail-server", key: "account.mail-server" },
  { route: "/account/security", key: "account.security" },
  { route: "/account/sessions", key: "account.sessions" },
] as const satisfies readonly HelpRoute[];

const split = (path: string) => path.split("/").filter(Boolean);
const isDynamic = (segment: string) => /^\[.+\]$/.test(segment);

/**
 * Devuelve la clave de la ruta que coincide. A igual longitud gana la que
 * tiene más segmentos estáticos (`/tours/new` antes que `/tours/[tourId]`).
 */
export function matchHelpRoute<K extends string>(
  pathname: string,
  table: readonly HelpRoute<K>[],
): K | null {
  const parts = split(pathname);
  let best: { key: K; score: number } | null = null;

  for (const { route, key } of table) {
    const pattern = split(route);
    if (pattern.length !== parts.length) continue;

    let score = 0;
    const matches = pattern.every((seg, i) => {
      if (isDynamic(seg)) return true;
      score += 1;
      return seg === parts[i];
    });

    if (matches && (!best || score > best.score)) best = { key, score };
  }

  return best?.key ?? null;
}

export function resolveHelpKey(pathname: string): HelpKey | null {
  const key = matchHelpRoute(pathname, HELP_ROUTES);
  return key && key in HELP_GUIDES ? key : null;
}
