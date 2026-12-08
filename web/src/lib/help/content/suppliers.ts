import { defineGuides, defineTabsHelp } from "../define";

export const SUPPLIERS_TABS_HELP = defineTabsHelp({
  directory: {
    summary:
      "Padrón maestro de proveedores turísticos (hoteles, transportistas, guías, restaurantes, operadores locales).",
    steps: [
      "Busca proveedores por razón social, RUC/documento o categoría.",
      "Registra datos de contacto, correo, teléfono y categoría para vincularlos luego en los costos de cada tour.",
    ],
  },
  categories: {
    summary:
      "Rubros de clasificación de proveedores (ej. Alojamiento, Transporte Turístico, Guiado, Alimentación, Entradas).",
    steps: [
      "Crea y mantén organizados los rubros para filtrar rápidamente tu directorio de proveedores.",
    ],
  },
});

export const suppliersGuides = defineGuides({
  "suppliers.list": {
    module: "Proveedores",
    title: "Directorio de Proveedores Operativos",
    summary:
      "Gestión de aliados estratégicos y prestadores de servicios (hoteles, transporte, guías, restaurantes, boletos).",
    steps: [
      "Alterna entre 'Directorio' y 'Categorías' usando las pestañas superiores.",
      "Busca proveedores por nombre comercial, identificación fiscal o categoría.",
      "Da de alta a tus proveedores para poder asignarlos a la estructura de Costos de cada Tour.",
    ],
  },
  "suppliers.form": {
    module: "Proveedores",
    title: "Ficha de Proveedor",
    summary:
      "Datos comerciales, categoría, contacto, teléfono y correo de reservas del proveedor.",
    steps: [
      "Selecciona la categoría del proveedor, ingresa su razón social/nombre, documento fiscal y canales de contacto.",
      "Guarda para habilitarlo en los costos operativos del catálogo de tours.",
    ],
  },
  "suppliers.categories.list": {
    module: "Proveedores · Categorías",
    title: "Categorías de Proveedores",
    summary:
      "Clasificación de proveedores por rubro de servicio (Alojamiento, Transporte, Guiado, etc.).",
    steps: [
      "Crea rubros claros para organizar el directorio de proveedores y estandarizar el registro de costos.",
    ],
  },
  "suppliers.categories.form": {
    module: "Proveedores · Categorías",
    title: "Ficha de Categoría de Proveedor",
    summary: "Creación o edición de un rubro de proveedores.",
    steps: [
      "Ingresa el nombre y descripción de la categoría y guarda los cambios.",
    ],
  },
});
