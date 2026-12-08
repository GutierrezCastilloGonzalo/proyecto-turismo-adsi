import { describe, expect, it } from "vitest";

import {
  appendCacheBuster,
  ensurePdfBlob,
  extractFilenameFromDisposition,
  parsePdfErrorMessage,
  slugifyFilenamePart,
} from "./pdf-fetch";

describe("slugifyFilenamePart", () => {
  it("normalizes accents, spaces, and punctuation", () => {
    expect(slugifyFilenamePart("Camino Inca Clásico 4D/3N!")).toBe(
      "camino-inca-clasico-4d-3n",
    );
  });

  it("trims leading and trailing hyphens", () => {
    expect(slugifyFilenamePart("  --Cusco--  ")).toBe("cusco");
  });
});

describe("extractFilenameFromDisposition", () => {
  it("prioritizes UTF-8 RFC 5987 filename*", () => {
    const header =
      "attachment; filename=\"fallback.pdf\"; filename*=UTF-8''Cotizaci%C3%B3n-R001.pdf";
    expect(extractFilenameFromDisposition(header)).toBe("Cotización-R001.pdf");
  });

  it("extracts standard quoted filename", () => {
    expect(
      extractFilenameFromDisposition('attachment; filename="Guia-Tour-ES.pdf"'),
    ).toBe("Guia-Tour-ES.pdf");
  });

  it("extracts unquoted filename and sanitizes path separators", () => {
    expect(
      extractFilenameFromDisposition("attachment; filename=dir/voucher.pdf"),
    ).toBe("dir-voucher.pdf");
  });

  it("falls back safely when filename* contains malformed percent encoding", () => {
    expect(
      extractFilenameFromDisposition(
        "attachment; filename*=UTF-8''100%bad.pdf",
      ),
    ).toBe("100%bad.pdf");
  });

  it("returns null when header is missing or empty", () => {
    expect(extractFilenameFromDisposition(null)).toBeNull();
    expect(extractFilenameFromDisposition("")).toBeNull();
  });
});

describe("appendCacheBuster", () => {
  it("appends with ? when url has no query string", () => {
    expect(appendCacheBuster("https://api.test/pdf", 12345)).toBe(
      "https://api.test/pdf?_t=12345",
    );
  });

  it("appends with & when url already has query params", () => {
    expect(
      appendCacheBuster("/api/bookings/1/itinerary-pdf?locale=es", 99),
    ).toBe("/api/bookings/1/itinerary-pdf?locale=es&_t=99");
  });
});

describe("ensurePdfBlob", () => {
  it("keeps application/pdf blobs intact", () => {
    const blob = new Blob(["%PDF-1.7"], { type: "application/pdf" });
    expect(ensurePdfBlob(blob, "application/pdf")).toBe(blob);
  });

  it("normalizes application/octet-stream blobs to application/pdf", () => {
    const blob = new Blob(["%PDF-1.7"], { type: "application/octet-stream" });
    const normalized = ensurePdfBlob(blob, "application/octet-stream");
    expect(normalized.type).toBe("application/pdf");
    expect(normalized.size).toBe(blob.size);
  });

  it("rejects empty blobs", () => {
    const empty = new Blob([], { type: "application/pdf" });
    expect(() => ensurePdfBlob(empty, "application/pdf")).toThrow(/vacío/i);
  });

  it("rejects explicitly non-PDF content types", () => {
    const html = new Blob(["<html>error</html>"], { type: "text/html" });
    expect(() => ensurePdfBlob(html, "text/html; charset=utf-8")).toThrow(
      /no corresponde/i,
    );
  });
});

describe("parsePdfErrorMessage", () => {
  it("reads ProblemDetails detail field", async () => {
    const response = new Response(
      JSON.stringify({
        title: "Regla de negocio",
        detail: "Agrega al menos un tour.",
      }),
      { status: 422, headers: { "Content-Type": "application/problem+json" } },
    );

    await expect(parsePdfErrorMessage(response, "Fallback")).resolves.toBe(
      "Agrega al menos un tour.",
    );
  });

  it("falls back to default message when response is not JSON", async () => {
    const response = new Response("Internal Server Error", { status: 500 });
    await expect(parsePdfErrorMessage(response, "Fallback")).resolves.toBe(
      "Fallback",
    );
  });
});
