import type { Metadata } from "next";

import { TagEditView } from "../_components/tag-edit-view";

type TagDetailPageProps = {
  params: Promise<{ tagId: string }>;
};

export const metadata: Metadata = {
  title: "Tag",
  description: "Detalle y edición de palabra clave",
};

export default async function TagDetailPage({ params }: TagDetailPageProps) {
  const { tagId } = await params;
  return <TagEditView tagId={tagId} />;
}
