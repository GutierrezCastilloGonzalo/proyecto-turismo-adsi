const TYPES = [
  "feat",
  "fix",
  "docs",
  "style",
  "refactor",
  "perf",
  "test",
  "build",
  "ci",
  "chore",
  "revert",
];

/** Explicaciones claras por regla de commitlint. */
const RULE_HELP = {
  "type-empty": `Falta el tipo del commit. Debe empezar con uno de: ${TYPES.join(", ")}`,
  "type-enum": `Tipo no válido. Usa uno de: ${TYPES.join(", ")}`,
  "type-case": "El tipo debe ir en minúsculas (ej: feat, no Feat).",
  "subject-empty":
    "Falta la descripción después de los dos puntos. Ejemplo: feat: agregar login",
  "subject-full-stop": "La descripción no debe terminar con punto.",
  "subject-case":
    "La descripción no debe empezar en Mayúsculas/Title Case. Usa minúscula: «agregar login».",
  "header-max-length":
    "La primera línea es demasiado larga. Acórtala (máx. 100 caracteres).",
  "body-max-line-length":
    "Alguna línea del cuerpo supera 200 caracteres. Divide el texto.",
  "scope-case": "El scope debe ir en minúsculas. Ejemplo: feat(auth): ...",
};

function explain(problem) {
  return RULE_HELP[problem.name] ?? problem.message;
}

function formatInput(result) {
  const { input = "", errors = [], warnings = [] } = result;
  if (!input) return [];
  if (!errors.length && !warnings.length) return [];
  return ["⧗   --- Mensaje enviado ---", input, ""];
}

function formatProblems(result) {
  const { errors = [], warnings = [] } = result;
  return [...errors, ...warnings].map((problem) => {
    const sign = problem.level === 2 ? "✖" : "⚠";
    return `${sign}   ${explain(problem)} [${problem.name}]`;
  });
}

function formatGuide() {
  return [
    "",
    "ⓘ   Formato esperado: <tipo>(scope opcional): <descripción>",
    "     Ejemplos válidos:",
    "       feat: agregar recuperación de contraseña",
    "       fix(auth): corregir redirect tras login",
    "       chore: configurar husky y pre-commit",
    `     Tipos: ${TYPES.join(", ")}`,
    "",
  ];
}

/**
 * Formatter de commitlint en español, con ejemplos.
 * @param {{ results?: Array }} report
 * @param {{ helpUrl?: string, verbose?: boolean }} options
 */
export default function format(report = {}, options = {}) {
  const { results = [] } = report;

  const lines = results.flatMap((result) => {
    const errors = result.errors ?? [];
    const warnings = result.warnings ?? [];
    const hasProblems = errors.length > 0 || warnings.length > 0;
    if (!hasProblems && !options.verbose) return [];

    const summarySign = errors.length ? "✖" : warnings.length ? "⚠" : "✔";
    const summary = `${summarySign}   ${errors.length} error(es), ${warnings.length} advertencia(s)`;

    return [
      ...formatInput(result),
      ...formatProblems(result),
      ...(hasProblems ? formatGuide() : []),
      summary,
      hasProblems && options.helpUrl
        ? `ⓘ   Más info: ${options.helpUrl}`
        : undefined,
      "",
    ].filter((line) => typeof line === "string");
  });

  return lines.join("\n");
}
