"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { toast } from "sonner";

import { fetchPdfDocument, triggerBlobDownload } from "@/lib/pdf-fetch";

export interface PdfPreviewSource {
  /** Ruta relativa (`/api/...`) o URL completa al endpoint que genera el PDF. */
  endpoint: string;
  /** Nombre de archivo de respaldo si el servidor no envía `Content-Disposition`. */
  fallbackFileName: string;
  /** Mensaje de error amigable si falla la generación del documento. */
  errorMessage?: string;
}

export type PdfPreviewStatus = "idle" | "loading" | "ready" | "error";

export interface UsePdfPreviewOptions {
  /** Cuando es `true` y `source` está definido, carga el PDF automáticamente. */
  open: boolean;
  source: PdfPreviewSource | null;
  /** Toast opcional al ejecutar la descarga desde el diálogo. */
  downloadSuccessMessage?: string;
}

export interface UsePdfPreviewResult {
  status: PdfPreviewStatus;
  isLoading: boolean;
  blobUrl: string | null;
  fileName: string;
  error: string | null;
  reload: () => void;
  download: () => void;
  openInNewTab: () => void;
}

/**
 * Gestiona la descarga en memoria, cancelación (`AbortController`) y ciclo de
 * vida seguro de `blob:` URLs para previsualizar documentos PDF autenticados.
 */
export function usePdfPreview({
  open,
  source,
  downloadSuccessMessage,
}: UsePdfPreviewOptions): UsePdfPreviewResult {
  const endpoint = source?.endpoint ?? null;
  const fallbackFileName = source?.fallbackFileName ?? "documento.pdf";
  const errorMessage = source?.errorMessage;

  const [status, setStatus] = useState<PdfPreviewStatus>("idle");
  const [blobUrl, setBlobUrl] = useState<string | null>(null);
  const [fileName, setFileName] = useState<string>(fallbackFileName);
  const [error, setError] = useState<string | null>(null);

  const blobUrlRef = useRef<string | null>(null);
  const abortControllerRef = useRef<AbortController | null>(null);
  const requestSeqRef = useRef(0);

  const revokeCurrentBlob = useCallback(() => {
    if (blobUrlRef.current) {
      URL.revokeObjectURL(blobUrlRef.current);
      blobUrlRef.current = null;
    }
  }, []);

  const abortCurrentRequest = useCallback(() => {
    abortControllerRef.current?.abort();
    abortControllerRef.current = null;
  }, []);

  const loadPdf = useCallback(
    async (target: PdfPreviewSource) => {
      abortCurrentRequest();

      const controller = new AbortController();
      abortControllerRef.current = controller;
      const requestSeq = ++requestSeqRef.current;

      revokeCurrentBlob();
      setBlobUrl(null);
      setError(null);
      setFileName(target.fallbackFileName);
      setStatus("loading");

      try {
        const result = await fetchPdfDocument({
          endpoint: target.endpoint,
          fallbackFileName: target.fallbackFileName,
          errorMessage: target.errorMessage,
          signal: controller.signal,
        });

        if (controller.signal.aborted || requestSeq !== requestSeqRef.current) {
          return;
        }

        const nextObjectUrl = URL.createObjectURL(result.blob);
        blobUrlRef.current = nextObjectUrl;
        setBlobUrl(nextObjectUrl);
        setFileName(result.fileName);
        setStatus("ready");
      } catch (err) {
        if (
          controller.signal.aborted ||
          (err instanceof DOMException && err.name === "AbortError") ||
          requestSeq !== requestSeqRef.current
        ) {
          return;
        }

        setBlobUrl(null);
        setError(
          err instanceof Error
            ? err.message
            : (target.errorMessage ?? "No se pudo generar el documento PDF."),
        );
        setStatus("error");
      }
    },
    [abortCurrentRequest, revokeCurrentBlob],
  );

  useEffect(() => {
    if (!open || !endpoint) {
      requestSeqRef.current += 1;
      abortCurrentRequest();
      revokeCurrentBlob();
      setBlobUrl(null);
      setError(null);
      setStatus("idle");
      return;
    }

    void loadPdf({
      endpoint,
      fallbackFileName,
      errorMessage,
    });

    return () => {
      requestSeqRef.current += 1;
      abortCurrentRequest();
      revokeCurrentBlob();
    };
  }, [
    open,
    endpoint,
    fallbackFileName,
    errorMessage,
    loadPdf,
    abortCurrentRequest,
    revokeCurrentBlob,
  ]);

  const reload = useCallback(() => {
    if (!open || !endpoint) return;
    void loadPdf({
      endpoint,
      fallbackFileName,
      errorMessage,
    });
  }, [open, endpoint, fallbackFileName, errorMessage, loadPdf]);

  const download = useCallback(() => {
    const activeUrl = blobUrlRef.current;
    if (!activeUrl) return;

    triggerBlobDownload(activeUrl, fileName);
    if (downloadSuccessMessage) {
      toast.success(downloadSuccessMessage);
    }
  }, [fileName, downloadSuccessMessage]);

  const openInNewTab = useCallback(() => {
    const activeUrl = blobUrlRef.current;
    if (!activeUrl) return;
    window.open(activeUrl, "_blank", "noopener,noreferrer");
  }, []);

  return {
    status,
    isLoading: status === "loading",
    blobUrl,
    fileName,
    error,
    reload,
    download,
    openInNewTab,
  };
}
