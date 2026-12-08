import type { Metadata } from "next";

import { CorrespondencePageContent } from "./_components/content/correspondence-page-content";

export const metadata: Metadata = {
  title: "Correspondencia",
};

export default function CorrespondencePage() {
  return <CorrespondencePageContent />;
}
