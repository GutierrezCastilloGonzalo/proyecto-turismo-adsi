"use client";

import { backend } from "@/lib/api";
import { identityLookupQueryOptions } from "@/lib/identity-lookup";

/**
 * Trae el nombre de RENIEC por DNI. Sólo corre cuando se pide explícitamente —
 * no al tipear— porque es una llamada a un servicio externo y el asesor suele
 * escribir el número de a poco.
 *
 * <p>Devuelve el nombre compuesto, que es justo lo que un pasajero necesita: el
 * manifiesto tiene que decir el nombre <b>como figura en el documento</b>, no
 * como lo escribió alguien de memoria.</p>
 */
export function usePassengerDniLookup(dni: string, enabled: boolean) {
  const normalized = dni.replace(/\D/g, "");

  return backend.useQuery(
    "get",
    "/api/identity-lookup/by-dni/{dni}",
    { params: { path: { dni: normalized } } },
    {
      ...identityLookupQueryOptions,
      enabled: enabled && normalized.length === 8,
    },
  );
}

/** Un DNI peruano válido para consultar: exactamente 8 dígitos. */
export function isLookupableDni(documentType: string, documentNumber: string) {
  return (
    documentType === "DNI" && documentNumber.replace(/\D/g, "").length === 8
  );
}
