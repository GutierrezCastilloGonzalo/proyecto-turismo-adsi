import { getBackendUrl } from "@/lib/api";

export interface FetchPdfOptions {
  /** Ruta relativa (`/api/...`) o URL completa del endpoint PDF. */
  endpoint: string;
  /** Nombre de archivo de respaldo si el servidor no envía `Content-Disposition`. */
  fallbackFileName: string;
  /** Mensaje amigable cuando la respuesta falla sin detalle en `ProblemDetails`. */
  errorMessage?: string;
  /** Señal de cancelación para abortar la petición en curso. */
  signal?: AbortSignal;
}

export interface FetchedPdfDocument {
  blob: Blob;
  fileName: string;
}

const DEFAULT_ERROR_MESSAGE = "No se pudo generar el documento PDF.";
const EMPTY_BLOB_ERROR_MESSAGE = "El documento PDF recibido está vacío.";
const INVALID_TYPE_ERROR_MESSAGE =
  "La respuesta del servidor no corresponde a un documento PDF válido.";

/** Normaliza un fragmento de texto para usarlo como parte de un nombre de archivo. */
export function slugifyFilenamePart(text: string): string {
  return text
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

function sanitizeFileName(raw: string): string | null {
  const cleaned = raw
    .trim()
    .replace(/^["']+|["']+$/g, "")
    .replace(/[/\\]+/g, "-");
  return cleaned.length > 0 ? cleaned : null;
}

/**
 * Extrae el nombre de archivo de la cabecera HTTP `Content-Disposition`,
 * priorizando el parámetro RFC 5987 (`filename*=UTF-8''...`).
 */
export function extractFilenameFromDisposition(
  disposition: string | null,
): string | null {
  if (!disposition) return null;

  const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
  if (utf8Match?.[1]) {
    const raw = utf8Match[1].trim();
    try {
      return sanitizeFileName(decodeURIComponent(raw));
    } catch {
      return sanitizeFileName(raw);
    }
  }

  const standardMatch = disposition.match(/filename="?([^";]+)"?/i);
  if (standardMatch?.[1]) {
    return sanitizeFileName(standardMatch[1]);
  }

  return null;
}

/** Agrega un parámetro anti-caché `_t` preservando los query params existentes. */
export function appendCacheBuster(url: string, timestamp = Date.now()): string {
  const separator = url.includes("?") ? "&" : "?";
  return `${url}${separator}_t=${timestamp}`;
}

/** Resuelve una ruta relativa contra `NEXT_PUBLIC_BACKEND_URL`. */
export function resolveBackendRequestUrl(endpoint: string): string {
  if (/^https?:\/\//i.test(endpoint)) {
    return endpoint;
  }
  const baseUrl = getBackendUrl().replace(/\/$/, "");
  const normalizedPath = endpoint.startsWith("/") ? endpoint : `/${endpoint}`;
  return `${baseUrl}${normalizedPath}`;
}

/** Extrae un mensaje legible de una respuesta HTTP fallida (`ProblemDetails`). */
export async function parsePdfErrorMessage(
  response: Response,
  fallbackMessage = DEFAULT_ERROR_MESSAGE,
): Promise<string> {
  try {
    const body = (await response.clone().json()) as Record<string, unknown>;
    if (body && typeof body === "object") {
      const candidate =
        (typeof body.detail === "string" ? body.detail : null) ??
        (typeof body.message === "string" ? body.message : null) ??
        (typeof body.title === "string" ? body.title : null);
      if (candidate && candidate.trim().length > 0) {
        return candidate.trim();
      }
    }
  } catch {
    // La respuesta no contenía JSON; se usa el mensaje de respaldo.
  }

  return fallbackMessage;
}

/**
 * Valida que el `Blob` recibido no esté vacío ni sea HTML/JSON accidental, y
 * garantiza el MIME `application/pdf` para que el visor embebido lo renderice.
 */
export function ensurePdfBlob(
  blob: Blob,
  contentTypeHeader: string | null,
): Blob {
  if (blob.size <= 0) {
    throw new Error(EMPTY_BLOB_ERROR_MESSAGE);
  }

  const normalizedType = (contentTypeHeader ?? blob.type ?? "")
    .split(";")[0]
    .trim()
    .toLowerCase();

  const isExplicitlyNonPdf =
    normalizedType.length > 0 &&
    normalizedType !== "application/pdf" &&
    normalizedType !== "application/octet-stream";

  if (isExplicitlyNonPdf) {
    throw new Error(INVALID_TYPE_ERROR_MESSAGE);
  }

  if (blob.type === "application/pdf") {
    return blob;
  }

  return new Blob([blob], { type: "application/pdf" });
}

/** Descarga un documento PDF autenticado en memoria y devuelve su `Blob` y nombre. */
export async function fetchPdfDocument({
  endpoint,
  fallbackFileName,
  errorMessage = DEFAULT_ERROR_MESSAGE,
  signal,
}: FetchPdfOptions): Promise<FetchedPdfDocument> {
  const requestUrl = appendCacheBuster(resolveBackendRequestUrl(endpoint));

  const response = await fetch(requestUrl, {
    method: "GET",
    credentials: "include",
    cache: "no-store",
    signal,
    headers: {
      Accept: "application/pdf, application/json",
    },
  });

  if (response.status === 401 && typeof window !== "undefined") {
    const returnUrl = encodeURIComponent(
      window.location.pathname + window.location.search,
    );
    window.location.replace(`/login?returnUrl=${returnUrl}`);
    throw new Error("Sesión expirada. Redirigiendo al inicio de sesión...");
  }

  if (!response.ok) {
    const message = await parsePdfErrorMessage(response, errorMessage);
    throw new Error(message);
  }

  const fileName =
    extractFilenameFromDisposition(
      response.headers.get("Content-Disposition"),
    ) ?? fallbackFileName;

  const rawBlob = await response.blob();
  const blob = ensurePdfBlob(rawBlob, response.headers.get("Content-Type"));

  return { blob, fileName };
}

/** Dispara la descarga en navegador de un `blob:` URL existente. */
export function triggerBlobDownload(blobUrl: string, fileName: string): void {
  const link = document.createElement("a");
  link.href = blobUrl;
  link.download = fileName;
  link.rel = "noopener";
  document.body.appendChild(link);
  link.click();
  link.remove();
}
