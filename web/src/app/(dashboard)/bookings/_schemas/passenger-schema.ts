import { resolveCountryCode } from "@/components/ui/nationality-picker";
import type { PassengerItem } from "../_hooks/use-passengers";

/**
 * Tipos de documento aceptados para emitir boletos. Van como constantes y no
 * como catálogo del backend porque la lista la fijan las autoridades de turismo,
 * no la agencia.
 */
export const DOCUMENT_TYPES = [
  { value: "DNI", label: "DNI" },
  { value: "PASSPORT", label: "Pasaporte" },
  { value: "CE", label: "Carné ext." },
  { value: "OTHER", label: "Otro" },
] as const;

/**
 * Lo que edita la fila. Todo `string` y nunca `null`: un input controlado con
 * `null` se vuelve no controlado y React pierde el valor a mitad de la carga.
 */
export type PassengerDraft = {
  fullName: string;
  nationality: string;
  documentType: string;
  documentNumber: string;
  birthDate: string;
  pickupLocation: string;
  dietaryRestrictions: string;
  medicalNotes: string;
  emergencyContactName: string;
  emergencyContactPhone: string;
};

export function toDraft(passenger: PassengerItem): PassengerDraft {
  return {
    fullName: passenger.fullName ?? "",
    nationality: passenger.nationality ?? "",
    documentType: passenger.documentType ?? "",
    documentNumber: passenger.documentNumber ?? "",
    birthDate: passenger.birthDate ?? "",
    pickupLocation: passenger.pickupLocation ?? "",
    dietaryRestrictions: passenger.dietaryRestrictions ?? "",
    medicalNotes: passenger.medicalNotes ?? "",
    emergencyContactName: passenger.emergencyContactName ?? "",
    emergencyContactPhone: passenger.emergencyContactPhone ?? "",
  };
}

/**
 * El cuerpo del `PUT`, armado **desde el borrador completo**.
 *
 * El endpoint reemplaza la ficha entera, así que se manda todo junto: armarlo
 * campo por campo sobre la última respuesta del servidor hacía que el segundo
 * envío reviviera los valores viejos y revirtiera lo recién escrito.
 */
export function toPassengerBody(draft: PassengerDraft) {
  const clean = (value: string) => {
    const trimmed = value.trim();
    return trimmed === "" ? null : trimmed;
  };

  return {
    fullName: draft.fullName.trim(),
    nationality: clean(resolveCountryCode(draft.nationality)),
    documentType: clean(draft.documentType),
    documentNumber: clean(draft.documentNumber),
    birthDate: clean(draft.birthDate),
    pickupLocation: clean(draft.pickupLocation),
    dietaryRestrictions: clean(draft.dietaryRestrictions),
    medicalNotes: clean(draft.medicalNotes),
    emergencyContactName: clean(draft.emergencyContactName),
    emergencyContactPhone: clean(draft.emergencyContactPhone),
  };
}

/** Qué le falta a la ficha para servir en un manifiesto. */
export function missingFields(draft: PassengerDraft): string[] {
  const missing: string[] = [];
  if (!draft.nationality.trim()) missing.push("nacionalidad");
  if (!draft.documentType || !draft.documentNumber.trim())
    missing.push("documento");
  if (!draft.birthDate) missing.push("fecha de nacimiento");
  return missing;
}
