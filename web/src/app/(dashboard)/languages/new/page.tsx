import type { Metadata } from "next";

import { LanguageCreateView } from "../_components/language-create-view";

export const metadata: Metadata = {
  title: "Nuevo idioma",
  description: "Crear un nuevo idioma del catálogo",
};

export default function NewLanguagePage() {
  return <LanguageCreateView />;
}
