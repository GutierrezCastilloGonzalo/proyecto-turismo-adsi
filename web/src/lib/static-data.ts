/**
 * Datos que el backend declara y el panel necesita conocer.
 *
 * Dos mitades con distinto origen, y conviene no confundirlas:
 *
 *   - `STATIC_DATA` sale del pool que sirve el back en `/static-data.json` y
 *     que `pnpm generate` baja a `generated/static-data.json`. La forma la
 *     tipa OpenAPI; las claves literales salen del JSON commiteado. Cero
 *     llamadas de red en runtime.
 *
 *   - `PERMISSION_MODULES_CATALOG` sigue escrito a mano. En el
 *     base-backend-template lo genera un builder `[StaticTypedData]`; acá ese
 *     camino todavía no existe, así que este catálogo hay que sincronizarlo a
 *     mano con la API cuando cambia (ya pasó una vez).
 *
 * Los helpers para leer `STATIC_DATA` viven en `@/lib/file-configs`.
 */

import type { components } from "./api-types";
import staticDataJson from "./generated/static-data.json";

export type FileConfigsCatalog = components["schemas"]["FileConfigsCatalog"];
export type FileContentTypesCatalog =
  components["schemas"]["FileContentTypesCatalog"];

export type StaticData = {
  FileConfigsCatalog: FileConfigsCatalog;
  FileContentTypesCatalog: FileContentTypesCatalog;
};

/** Forma literal inferida del JSON commiteado: las claves exactas del back. */
export type StaticDataLiteral = typeof staticDataJson;

/**
 * La intersección es lo que hace que las dos cosas convivan: `StaticData` da
 * los tipos de los valores (los que declara OpenAPI) y `StaticDataLiteral` las
 * claves como literales, que es lo que permite derivar `FileConfigKey` sin
 * escribirla a mano.
 */
export const STATIC_DATA = staticDataJson as StaticData & StaticDataLiteral;

export const PERMISSION_MODULES_CATALOG = {
  modules: [
    {
      id: "Auth",
      label: "Acceso y seguridad",
      description: "Cuentas del panel, roles y permisos",
      order: 10,
      iconKey: "shield",
      routeKey: "users",
      resources: ["Account", "Role"],
    },
    {
      id: "Catalog",
      label: "Catálogo",
      description: "Catálogos maestros de la oferta turística.",
      order: 20,
      iconKey: "book-open",
      routeKey: "catalog",
      resources: ["Currency", "Language", "Recommendation", "Service", "Tour"],
    },
    {
      id: "Pricing",
      label: "Tarifas",
      description: "Tarifas de venta y tipos de cambio.",
      order: 22,
      iconKey: "badge-dollar-sign",
      routeKey: null,
      resources: ["RateSupplement"],
    },
    {
      id: "People",
      label: "Personas",
      description: "Ficha civil (natural / jurídica), direcciones y contactos.",
      order: 25,
      iconKey: "users",
      routeKey: null,
      resources: ["Person"],
    },
    {
      id: "Suppliers",
      label: "Proveedores",
      description: "Directorio de proveedores y categorías.",
      order: 30,
      iconKey: "truck",
      routeKey: "suppliers",
      resources: ["Supplier", "SupplierCategory", "SupplierService"],
    },
    {
      id: "Sales",
      label: "Comercial",
      description: "Clientes (quien paga) y asesores de venta.",
      order: 40,
      iconKey: "handshake",
      routeKey: "customers",
      resources: ["Customer", "Seller"],
    },
    {
      id: "Pricing",
      label: "Tarifas y Precios",
      description:
        "Gestión de tipos de cambio diarios, tarifas de tours y suplementos.",
      order: 40,
      iconKey: "calculator",
      routeKey: "pricing",
      resources: ["ExchangeRate"],
    },
    {
      id: "I18n",
      label: "Traducciones",
      description: "Textos multi-idioma de los catálogos.",
      order: 40,
      iconKey: "translate",
      routeKey: "translations",
      resources: ["EntityTranslation"],
    },
    {
      id: "EmailDelivery",
      label: "Entrega de correos",
      description: "Supervisión y recuperación de correos transaccionales.",
      order: 90,
      iconKey: "mail",
      routeKey: "email-deliveries",
      resources: ["EmailDelivery"],
    },
  ],
};
