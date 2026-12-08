"use client";

import { RefreshCwIcon, SlidersHorizontalIcon } from "lucide-react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { useDebouncedCallback } from "use-debounce";
import { BetaBanner } from "@/components/common/beta-banner";
import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet";
import { useAuthorization } from "@/hooks/use-authorization";
import { emailDeliveryPermissions } from "../../_constants/email-delivery-permissions";
import {
  useEmailDeliveryDetail,
  useEmailDeliveryInboxSummary,
  useEmailDeliveryList,
} from "../../_hooks/email-deliveries-hooks";
import type { EmailDeliveryView } from "../../_types/email-deliveries.types";
import {
  parseEmailDeliveryQuery,
  updateEmailDeliveryQuery,
} from "../../_utils/email-deliveries";
import { EmailDeliveryDetail } from "../detail/email-delivery-detail";
import { EmailDeliveriesList } from "../list/email-deliveries-list";
import { EmailDeliveriesDialogs } from "../overlays/email-deliveries-dialogs";
import { EmailDeliveriesSidebar } from "../sidebar/email-deliveries-sidebar";
import { EmailDeliveriesUnauthorized } from "./email-deliveries-unauthorized";

export function EmailDeliveriesPageContent() {
  return (
    <QueryPageErrorBoundary label="las entregas de correo">
      <EmailDeliveriesPageBody />
    </QueryPageErrorBoundary>
  );
}

function EmailDeliveriesPageBody() {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canView = canAccessPermission(
    emailDeliveryPermissions.view.resource,
    emailDeliveryPermissions.view.action,
  );
  const canRetry = canAccessPermission(
    emailDeliveryPermissions.retry.resource,
    emailDeliveryPermissions.retry.action,
  );
  const state = parseEmailDeliveryQuery(searchParams);
  const [searchInput, setSearchInput] = useState(state.search ?? "");
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);
  const [retryId, setRetryId] = useState<string>();
  const sentinelRef = useRef<HTMLDivElement>(null);

  const list = useEmailDeliveryList(state, canView);
  const summary = useEmailDeliveryInboxSummary(canView);
  const detail = useEmailDeliveryDetail(state.delivery, canView, true);

  const replaceQuery = useCallback(
    (updates: Parameters<typeof updateEmailDeliveryQuery>[1]) => {
      const next = updateEmailDeliveryQuery(searchParams, updates);
      const query = next.toString();
      router.replace(query ? `${pathname}?${query}` : pathname, {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  const debouncedSearch = useDebouncedCallback((value: string) => {
    replaceQuery({ search: value, delivery: undefined });
  }, 350);

  useEffect(() => {
    setSearchInput(state.search ?? "");
  }, [state.search]);

  useEffect(() => {
    const element = sentinelRef.current;
    if (!element) return;
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting) list.fetchNextPage();
      },
      { rootMargin: "320px" },
    );
    observer.observe(element);
    return () => observer.disconnect();
  }, [list.fetchNextPage]);

  const refresh = useCallback(async () => {
    await Promise.all([list.refetch(), summary.refetch()]);
  }, [list.refetch, summary.refetch]);

  const selectView = useCallback(
    (view: EmailDeliveryView) => {
      replaceQuery({ view, delivery: undefined });
      setMobileFiltersOpen(false);
    },
    [replaceQuery],
  );

  const selectType = useCallback(
    (type: string | undefined) => {
      replaceQuery({ type, delivery: undefined });
      setMobileFiltersOpen(false);
    },
    [replaceQuery],
  );

  if (authLoading) {
    return (
      <PageContainer isLoading pageTitle="Entregas de correo">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Entregas de correo">
        <EmailDeliveriesUnauthorized />
      </PageContainer>
    );
  }

  const totalCount = Number(summary.data?.totalCount ?? 0);

  return (
    <>
      <PageContainer
        pageTitle="Entregas de correo"
        pageDescription="Confirma qué mensajes salieron y resuelve entregas que requieren atención."
        pageHeaderAction={
          <Button
            variant="outline"
            size="sm"
            onClick={() => void refresh()}
            disabled={list.query.isFetching || summary.isFetching}
          >
            <RefreshCwIcon
              className={list.query.isFetching ? "animate-spin" : undefined}
            />
            Actualizar
          </Button>
        }
      >
        <BetaBanner />
        <div className="flex flex-col gap-4">
          <div className="xl:hidden">
            <Sheet open={mobileFiltersOpen} onOpenChange={setMobileFiltersOpen}>
              <SheetTrigger
                render={
                  <Button variant="outline" size="sm" className="gap-2" />
                }
              >
                <SlidersHorizontalIcon />
                Filtros y vistas
              </SheetTrigger>
              <SheetContent side="left" className="w-[min(88vw,320px)] p-0">
                <SheetHeader className="border-b px-4 py-4">
                  <SheetTitle>Filtrar entregas</SheetTitle>
                  <SheetDescription className="sr-only">
                    Elige una vista o un tipo de correo.
                  </SheetDescription>
                </SheetHeader>
                <div className="overflow-y-auto p-2">
                  <EmailDeliveriesSidebar
                    state={state}
                    summary={summary.data}
                    onViewChange={selectView}
                    onTypeChange={selectType}
                  />
                </div>
              </SheetContent>
            </Sheet>
          </div>

          <div className="grid min-w-0 gap-4 xl:grid-cols-[224px_minmax(0,1fr)_minmax(320px,0.72fr)]">
            <div className="sticky top-20 hidden self-start xl:block">
              <EmailDeliveriesSidebar
                state={state}
                summary={summary.data}
                onViewChange={selectView}
                onTypeChange={selectType}
              />
            </div>
            <EmailDeliveriesList
              state={{ ...state, search: searchInput }}
              items={list.items}
              isLoading={list.isLoading || summary.isLoading}
              isError={list.isError}
              isFetchingNextPage={list.isFetchingNextPage}
              totalCount={totalCount}
              canRetry={canRetry}
              sentinelRef={sentinelRef}
              onSearchChange={(value) => {
                setSearchInput(value);
                debouncedSearch(value);
              }}
              onOpen={(id) => replaceQuery({ delivery: id })}
              onRetry={setRetryId}
            />
            <EmailDeliveryDetail
              deliveryId={state.delivery}
              detail={detail.data}
              isLoading={detail.isLoading}
              isError={detail.isError}
              onRetry={() => void detail.refetch()}
              onClose={() => replaceQuery({ delivery: undefined })}
            />
          </div>
        </div>
      </PageContainer>
      <EmailDeliveriesDialogs
        retryId={retryId}
        onRetryClose={() => setRetryId(undefined)}
      />
    </>
  );
}
