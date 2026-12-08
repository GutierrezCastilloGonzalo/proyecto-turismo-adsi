import type { Metadata } from "next";

import { TagCreateView } from "../_components/tag-create-view";

export const metadata: Metadata = {
  title: "Nueva palabra clave",
  description: "Crear una palabra clave del catálogo",
};

export default function NewTagPage() {
  return <TagCreateView />;
}
