import { LOOKUP_TIMEOUT_MS } from "@/lib/api";

export { LOOKUP_TIMEOUT_MS };

/** Stale común para lookups DNI/RUC: el dato civil cambia poco. */
export const IDENTITY_LOOKUP_STALE_MS = 60_000;

/**
 * Opciones base para toda query de identity-lookup (DNI/RUC). Sin reintentos:
 * el backend ya encadena sus propias fuentes (API Peru → scraping) y reintentar
 * un timeout solo multiplica la espera.
 */
export const identityLookupQueryOptions = {
  retry: false,
  staleTime: IDENTITY_LOOKUP_STALE_MS,
  refetchOnWindowFocus: false,
} as const;

/**
 * ¿El lookup falló por servicio no disponible o timeout, en vez de
 * "documento no encontrado"?
 *
 * - AbortError/TimeoutError: el timeout client-side (`LOOKUP_TIMEOUT_MS`) o la
 *   cancelación abortaron el fetch.
 * - 503/504/408: el backend (`GlobalExceptionHandler`) mapea
 *   `ExternalServiceUnavailableException` a 503 cuando RENIEC/API Peru/SUNAT no
 *   responden; 422 en cambio es "no encontrado".
 */
export function isLookupUnavailableError(error: unknown): boolean {
  if (error instanceof DOMException) {
    return error.name === "AbortError" || error.name === "TimeoutError";
  }
  if (error && typeof error === "object") {
    if ("name" in error) {
      const name = (error as { name: unknown }).name;
      if (name === "AbortError" || name === "TimeoutError") return true;
    }
    if ("status" in error) {
      const status = (error as { status: unknown }).status;
      return status === 503 || status === 504 || status === 408;
    }
  }
  return false;
}
