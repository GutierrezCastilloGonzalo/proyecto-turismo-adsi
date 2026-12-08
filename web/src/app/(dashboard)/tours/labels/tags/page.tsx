import type { Metadata } from "next";

import { TagsListView } from "./_components/tags-list-view";

export const metadata: Metadata = {
  title: "Palabras clave",
  description: "Gestión del catálogo de palabras clave",
};

export default function TagsPage() {
  return <TagsListView />;
}
