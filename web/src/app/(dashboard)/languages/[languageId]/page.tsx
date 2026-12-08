import type { Metadata } from "next";

import { LanguageEditView } from "../_components/language-edit-view";

type LanguageDetailPageProps = {
  params: Promise<{ languageId: string }>;
};

export const metadata: Metadata = {
  title: "Idioma",
  description: "Detalle y edición de idioma",
};

export default async function LanguageDetailPage({
  params,
}: LanguageDetailPageProps) {
  const { languageId } = await params;
  return <LanguageEditView languageId={languageId} />;
}
