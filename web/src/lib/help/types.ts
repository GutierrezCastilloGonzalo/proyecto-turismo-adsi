/** Guía de una pantalla: qué es, cómo se usa y qué reglas aplican. */
export type HelpGuide = {
  /** Módulo al que pertenece la vista (ej. "Reservas"). */
  module: string;
  title: string;
  /** Propósito de la pantalla en 1–2 oraciones. */
  summary: string;
  /** Pasos accionables para operar sin instructor. */
  steps: string[];
  /** Reglas de negocio, bloqueos o permisos. */
  rules?: string[];
};

/** Ayuda de una pestaña. El label NO va aquí: lo aporta la barra real. */
export type HelpTabContent = {
  summary: string;
  steps?: string[];
  tip?: string;
};

/** Ayuda de todas las pestañas de una barra, indexada por `value`. */
export type TabsHelp<V extends string = string> = Record<V, HelpTabContent>;

/** Ayuda compacta de una sección de formulario. */
export type HelpSection = {
  title: string;
  summary: string;
  steps?: readonly string[];
  tip?: string;
};
