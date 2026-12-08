import createFetchClient from "openapi-fetch";
import createClient from "openapi-react-query";

import type { paths } from "@/lib/api-schema.d";

export type ApiPath = keyof paths;

// ─── CSRF ──────────────────────────────────────────────────────────────────────

let _csrfToken: string | null = null;

export function setCsrfToken(token: string | null | undefined): void {
  _csrfToken = token ?? null;
}

export function getCsrfToken(): string | null {
  if (_csrfToken) return _csrfToken;
  if (typeof document === "undefined") return null;

  const match = document.cookie
    .split("; ")
    .find((row) => row.startsWith("tourism-hub.csrf="));

  return match ? decodeURIComponent(match.split("=")[1]) : null;
}

// ─── Backend URL ──────────────────────────────────────────────────────────────

export function getBackendUrl(): string {
  const url = process.env.NEXT_PUBLIC_BACKEND_URL;
  if (!url) throw new Error("NEXT_PUBLIC_BACKEND_URL is not defined");
  return url;
}

// ─── ProblemDetails error shape ───────────────────────────────────────────────

export interface FetchErrorResponse {
  status: number;
  message: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

function toProblemError(status: number, body: unknown): FetchErrorResponse {
  if (body && typeof body === "object") {
    const pd = body as Record<string, unknown>;
    const message =
      (typeof pd.detail === "string" ? pd.detail : null) ??
      (typeof pd.message === "string" ? pd.message : null) ??
      (typeof pd.title === "string" ? pd.title : null) ??
      `Error ${status}`;
    const errors =
      pd.errors && typeof pd.errors === "object"
        ? (pd.errors as Record<string, string[]>)
        : undefined;
    return { status, message, errors };
  }
  return { status, message: `Error ${status}` };
}

// ─── Lookup timeout ─────────────────────────────────────────────────────────
// El backend resuelve DNI/RUC contra servicios externos (API Peru, SUNAT,
// scraping) con 15 s por intento y varios intentos en serie ante fallos: una
// consulta lenta puede tardar 30-60 s. Sin límite propio, el formulario se
// queda con el spinner indefinidamente y sin forma de reintentar.
export const LOOKUP_TIMEOUT_MS = 30_000;

function isLookupRequest(input: Request | string | URL): boolean {
  const url = input instanceof Request ? input.url : String(input);
  return url.includes("/api/identity-lookup/");
}

function withLookupTimeout(
  signal: AbortSignal | null | undefined,
): AbortSignal {
  const timeout = AbortSignal.timeout(LOOKUP_TIMEOUT_MS);
  if (!signal) return timeout;
  if (signal.aborted) return signal;
  return AbortSignal.any([signal, timeout]);
}

// ─── Enhanced fetch ───────────────────────────────────────────────────────────

async function enhancedFetch(
  input: Request | string | URL,
  init?: RequestInit,
): Promise<Response> {
  const csrf = getCsrfToken();

  // openapi-fetch llama fetch(Request, undefined): con multipart, el Content-Type y su boundary
  // viajan en el Request, no en init. Pisarlo deja al servidor sin boundary y el upload llega
  // como 415 aunque el cuerpo sea multipart perfectamente formado.
  const requestContentType =
    input instanceof Request ? input.headers.get("Content-Type") : null;
  const isMultipart =
    requestContentType?.startsWith("multipart/") === true ||
    init?.body instanceof FormData;

  const headers = new Headers(init?.headers);
  if (isMultipart) {
    // Se reinyecta tal cual, con el boundary que puso el navegador.
    if (requestContentType) headers.set("Content-Type", requestContentType);
    else headers.delete("Content-Type");
  } else {
    headers.set("Content-Type", "application/json");
  }
  if (csrf) headers.set("X-CSRF-Token", csrf);

  const response = await fetch(input, {
    ...init,
    credentials: "include",
    headers,
    // Solo los lookups llevan timeout propio: es lo único que cuelga de
    // servicios externos. El resto de endpoints conserva su señal tal cual
    // (uploads largos, reportes, etc.).
    ...(isLookupRequest(input)
      ? {
          signal: withLookupTimeout(
            init?.signal ??
              (input instanceof Request ? input.signal : undefined),
          ),
        }
      : {}),
  });

  if (response.status === 401 && typeof window !== "undefined") {
    const returnUrl = encodeURIComponent(
      window.location.pathname + window.location.search,
    );
    window.location.replace(`/login?returnUrl=${returnUrl}`);
    return response;
  }

  if (!response.ok) {
    let body: unknown;
    try {
      body = await response.clone().json();
    } catch {
      body = null;
    }
    const err = toProblemError(response.status, body);
    return Promise.reject(err);
  }

  return response;
}

// ─── Clients ──────────────────────────────────────────────────────────────────

export const fetchClient = createFetchClient<paths>({
  baseUrl: typeof window !== "undefined" ? getBackendUrl() : "",
  fetch: enhancedFetch,
});

export const backendFetch = fetchClient;
export const backend = createClient(fetchClient);

export { getErrorMessage } from "./api-error";
