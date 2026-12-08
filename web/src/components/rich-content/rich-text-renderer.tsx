"use client";

import { useEffect, useState } from "react";
import { toRichHtml } from "./plain-text-to-html";

type Props = { value: string | null | undefined };

function safeHtml(value: string): string {
  const doc = new DOMParser().parseFromString(value, "text/html");
  const allowed = new Set(["P", "BR", "STRONG", "EM", "UL", "OL", "LI"]);
  doc.body.querySelectorAll("*").forEach((node) => {
    if (!allowed.has(node.tagName))
      node.replaceWith(...Array.from(node.childNodes));
    else {
      Array.from(node.attributes).forEach((attribute) => {
        node.removeAttribute(attribute.name);
      });
    }
  });
  return doc.body.innerHTML;
}

export function RichTextRenderer({ value }: Props) {
  // DOMParser no existe en el servidor: se sanea recién montado y, mientras, se
  // pinta el mismo contenedor vacío en SSR y cliente para no desfasar la hidratación.
  const [html, setHtml] = useState("");
  useEffect(() => {
    setHtml(value?.trim() ? safeHtml(toRichHtml(value)) : "");
  }, [value]);

  if (!value?.trim()) return null;
  return (
    <div
      className="rich-content-renderer"
      // biome-ignore lint/security/noDangerouslySetInnerHtml: sanitized allowlisted HTML
      dangerouslySetInnerHTML={{ __html: html }}
    />
  );
}
