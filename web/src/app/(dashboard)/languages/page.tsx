import type { Metadata } from "next";

import { LanguagesListView } from "./_components/languages-list-view";

export const metadata: Metadata = {
  title: "Idiomas",
  description: "Gestión del catálogo de idiomas",
};

export default function LanguagesPage() {
  return <LanguagesListView />;
}
