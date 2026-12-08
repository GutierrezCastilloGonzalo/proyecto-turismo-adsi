import { accessGuides } from "./content/access";
import { accountGuides } from "./content/account";
import { billingGuides } from "./content/billing";
import { bookingsGuides } from "./content/bookings";
import { catalogGuides } from "./content/catalog";
import { communicationsGuides } from "./content/communications";
import { customersGuides } from "./content/customers";
import { dashboardGuides } from "./content/dashboard";
import { exchangeRatesGuides } from "./content/exchange-rates";
import { languagesGuides } from "./content/languages";
import { purchasesGuides } from "./content/purchases";
import { suppliersGuides } from "./content/suppliers";
import { toursGuides } from "./content/tours";
import type { HelpGuide } from "./types";

export const HELP_GUIDES = {
  ...dashboardGuides,
  ...bookingsGuides,
  ...toursGuides,
  ...catalogGuides,
  ...customersGuides,
  ...billingGuides,
  ...suppliersGuides,
  ...purchasesGuides,
  ...exchangeRatesGuides,
  ...languagesGuides,
  ...communicationsGuides,
  ...accessGuides,
  ...accountGuides,
} satisfies Record<string, HelpGuide>;

export type HelpKey = keyof typeof HELP_GUIDES;

/**
 * Único punto de lectura del contenido. Si algún día los textos se traducen o
 * se sirven desde el backend, solo cambia esta función.
 */
export function getHelpGuide(key: HelpKey): HelpGuide {
  return HELP_GUIDES[key];
}
