import { redirect } from "next/navigation";

type LegacyEditLanguagePageProps = {
  params: Promise<{ languageId: string }>;
};

export default async function LegacyEditLanguagePage({
  params,
}: LegacyEditLanguagePageProps) {
  const { languageId } = await params;
  redirect(`/languages/${languageId}`);
}
