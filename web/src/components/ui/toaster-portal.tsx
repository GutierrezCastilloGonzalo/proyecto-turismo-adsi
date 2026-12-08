"use client";

import { useEffect, useState } from "react";
import { createPortal } from "react-dom";

import { Toaster } from "@/components/ui/sonner";

/**
 * El Toaster va en un portal directo a document.body con z-index propio.
 * Sin esto, la regla `body > * { position: relative; z-index: 1 }` de
 * globals.css lo encierra en el stacking context de la app y los overlays
 * de diálogos (montados después, también z-index: 1) pintan encima:
 * el toast quedaba debajo del blur y sin clics mientras un diálogo
 * seguía abierto (típico: toast de error con el diálogo aún visible).
 */
export function ToasterPortal() {
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    setMounted(true);
  }, []);

  if (!mounted) return null;

  return createPortal(
    <Toaster richColors closeButton position="top-right" />,
    document.body,
  );
}
