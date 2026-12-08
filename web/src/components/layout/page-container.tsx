"use client";

import type { ReactNode } from "react";

import { cn } from "@/lib/utils";

type PageContainerProps = {
  children: ReactNode;
  pageTitle?: ReactNode;
  pageDescription?: ReactNode;
  pageHeaderAction?: ReactNode;
  isLoading?: boolean;
  className?: string;
};

function PageSkeleton() {
  return (
    <div className="flex flex-1 animate-pulse flex-col gap-4">
      <div className="space-y-2">
        <div className="h-8 w-48 rounded bg-muted" />
        <div className="h-4 w-96 max-w-full rounded bg-muted" />
      </div>
      <div className="mt-4 h-40 w-full rounded-lg bg-muted" />
      <div className="h-40 w-full rounded-lg bg-muted" />
    </div>
  );
}

export function PageContainer({
  children,
  pageTitle,
  pageDescription,
  pageHeaderAction,
  isLoading = false,
  className,
}: PageContainerProps) {
  const showHeader = Boolean(pageTitle || pageDescription || pageHeaderAction);

  return (
    <div
      className={cn(
        "@container/main flex flex-col gap-4 px-4 py-4 sm:px-6 sm:py-6 lg:px-8 md:gap-6",
        className,
      )}
    >
      {showHeader ? (
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="space-y-1">
            {pageTitle ? (
              <div className="flex flex-wrap items-center gap-2.5">
                <h1 className="font-heading text-2xl font-semibold tracking-tight text-brand-ink sm:text-3xl md:text-4xl">
                  {pageTitle}
                </h1>
              </div>
            ) : null}
            {pageDescription ? (
              <div className="text-sm text-muted-foreground">
                {pageDescription}
              </div>
            ) : null}
          </div>
          {pageHeaderAction ? <div>{pageHeaderAction}</div> : null}
        </div>
      ) : null}
      {isLoading ? <PageSkeleton /> : children}
    </div>
  );
}
