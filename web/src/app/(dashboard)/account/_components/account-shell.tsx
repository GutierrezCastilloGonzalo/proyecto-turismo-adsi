"use client";

import { usePathname } from "next/navigation";
import type { ReactNode } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { useSession } from "@/hooks/use-auth";

import { AccountTabs } from "./account-tabs";
import { MustChangePasswordBanner } from "./must-change-password-banner";

type AccountShellProps = {
  title: string;
  description?: string;
  children: ReactNode;
};

export function AccountShell({
  title,
  description,
  children,
}: AccountShellProps) {
  const { data: session } = useSession();
  const pathname = usePathname();
  const onSecurity = pathname.startsWith("/account/security");
  const showMustChangeBanner =
    Boolean(session?.mustChangePassword) && !onSecurity;

  return (
    <PageContainer pageTitle={title} pageDescription={description}>
      <div className="space-y-6">
        {showMustChangeBanner ? <MustChangePasswordBanner /> : null}
        <AccountTabs />
        {children}
      </div>
    </PageContainer>
  );
}
