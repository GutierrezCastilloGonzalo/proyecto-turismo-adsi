import {
  buildAcceptAttribute,
  formatConfigCaption,
  getFileConfig,
  validateAgainstConfig,
} from "@/lib/file-configs";

/**
 * La config que el back declara en `PassengerDocument.File`: de acá salen el
 * tope de tamaño y los MIME aceptados, en vez de repetirlos a mano y que se
 * desincronicen en silencio (misma lección que tour-image-schema.ts).
 */
const PASSENGER_DOCUMENT_CONFIG = getFileConfig("PassengerDocument.File");

export const ACCEPTED_DOCUMENT_TYPES_ATTRIBUTE = buildAcceptAttribute(
  PASSENGER_DOCUMENT_CONFIG,
);

export const DOCUMENT_TYPES_CAPTION = formatConfigCaption(
  PASSENGER_DOCUMENT_CONFIG,
);

/** Validación de cortesía: el servidor es quien manda, esto sólo evita un viaje de ida y vuelta. */
export function validateDocumentFile(file: File): string | null {
  return validateAgainstConfig(file, PASSENGER_DOCUMENT_CONFIG);
}

export const PASSENGER_DOCUMENT_TYPES = [
  { value: "Passport", label: "Pasaporte" },
  { value: "Dni", label: "DNI" },
  { value: "StudentCard", label: "Carnet de estudiante" },
  { value: "Insurance", label: "Seguro de viaje" },
  { value: "MinorAuthorization", label: "Autorización de menor" },
  { value: "Other", label: "Otro" },
] as const;

export function passengerDocumentTypeLabel(value: string): string {
  return (
    PASSENGER_DOCUMENT_TYPES.find((type) => type.value === value)?.label ??
    value
  );
}

/** true si el documento vence antes del día de viaje: es la alerta que le importa a operaciones. */
export function isExpiredBeforeTravel(
  expirationDate: string | null | undefined,
  travelDate: string | null | undefined,
): boolean {
  if (!expirationDate || !travelDate) return false;
  return expirationDate < travelDate;
}
