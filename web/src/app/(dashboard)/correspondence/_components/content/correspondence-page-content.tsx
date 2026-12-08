"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useState } from "react";
import { BetaBanner } from "@/components/common/beta-banner";
import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { CORRESPONDENCE_TABS_HELP } from "@/lib/help/content/communications";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { correspondencePermissions } from "../../_constants/correspondence-permissions";
import {
  useMailbox,
  useThreadMessages,
  useThreads,
} from "../../_hooks/correspondence-hooks";
import type { EmailCategory } from "../../_types/correspondence.types";
import {
  parseCorrespondenceQuery,
  updateCorrespondenceQuery,
} from "../../_utils/correspondence-query";
import { ConversationPane } from "../conversation/conversation-pane";
import { ThreadList } from "../list/thread-list";
import { NewThreadDialog } from "../overlays/new-thread-dialog";
import { CorrespondenceNoMailbox } from "./correspondence-no-mailbox";
import { CorrespondenceUnauthorized } from "./correspondence-unauthorized";

const CATEGORY_TABS: { value: EmailCategory; label: string }[] = [
  { value: "Primary", label: "Principal" },
  { value: "Social", label: "Social" },
  { value: "Promotions", label: "Promociones" },
  { value: "Updates", label: "Actualizaciones" },
];

export function CorrespondencePageContent() {
  return (
    <QueryPageErrorBoundary label="la correspondencia">
      <CorrespondencePageBody />
    </QueryPageErrorBoundary>
  );
}

function CorrespondencePageBody() {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canManage = canAccessPermission(
    correspondencePermissions.manageOwn.resource,
    correspondencePermissions.manageOwn.action,
  );
  const state = parseCorrespondenceQuery(searchParams);
  const [newThreadOpen, setNewThreadOpen] = useState(false);

  const mailbox = useMailbox();
  const threads = useThreads(canManage, state.category);
  const messages = useThreadMessages(state.thread);

  useHelpTabs({
    id: "correspondence",
    title: "Categorías del buzón",
    tabs: CATEGORY_TABS,
    active: state.category,
    help: CORRESPONDENCE_TABS_HELP,
  });

  const replaceQuery = useCallback(
    (updates: Parameters<typeof updateCorrespondenceQuery>[1]) => {
      const next = updateCorrespondenceQuery(searchParams, updates);
      const query = next.toString();
      router.replace(query ? `${pathname}?${query}` : pathname, {
        scroll: false,
      });
    },
    [pathname, router, searchParams],
  );

  if (authLoading || mailbox.isLoading) {
    return (
      <PageContainer isLoading pageTitle="Correspondencia">
        {null}
      </PageContainer>
    );
  }

  if (!canManage) {
    return (
      <PageContainer pageTitle="Correspondencia">
        <CorrespondenceUnauthorized />
      </PageContainer>
    );
  }

  if (!mailbox.data || mailbox.data.status !== "Active") {
    return (
      <PageContainer
        pageTitle="Correspondencia"
        pageDescription="Chatea con tus clientes por correo real, sin salir de la app."
      >
        <CorrespondenceNoMailbox />
      </PageContainer>
    );
  }

  const activeThread = threads.items.find(
    (thread) => thread.id === state.thread,
  );

  return (
    <>
      <PageContainer
        pageTitle="Correspondencia"
        pageDescription="Chatea con tus clientes por correo real, sin salir de la app."
      >
        <BetaBanner />
        {/* Alto fijo relativo al viewport (encabezado + título de página descontados) para que
            la bandeja y la conversación scrolleen por dentro — el botón de enviar de ReplyBox
            queda siempre a la vista, sin tener que scrollear la página entera para encontrarlo.
            Los tabs vivan dentro del mismo flex-col para no tener que adivinar su alto exacto:
            toman su tamaño natural (shrink-0) y la grilla se lleva el resto (flex-1). */}
        <div className="flex min-h-0 flex-col gap-3 md:h-[calc(100dvh-15rem)]">
          <Tabs
            value={state.category}
            onValueChange={(value) => {
              if (typeof value !== "string") return;
              replaceQuery({
                category: value as EmailCategory,
                thread: undefined,
              });
            }}
            className="shrink-0"
          >
            <TabsList variant="line">
              {CATEGORY_TABS.map((tab) => (
                <TabsTrigger key={tab.value} value={tab.value}>
                  {tab.label}
                </TabsTrigger>
              ))}
            </TabsList>
          </Tabs>

          <div className="grid min-h-0 min-w-0 flex-1 gap-4 md:grid-cols-[320px_minmax(0,1fr)]">
            <ThreadList
              threads={threads.items}
              activeThreadId={state.thread}
              isLoading={threads.isLoading}
              isError={threads.isError}
              hasNextPage={threads.hasNextPage}
              isFetchingNextPage={threads.isFetchingNextPage}
              onLoadMore={threads.fetchNextPage}
              onSelect={(id) => replaceQuery({ thread: id })}
              onNewThread={() => setNewThreadOpen(true)}
            />
            <ConversationPane
              activeThread={activeThread}
              messages={messages.data ?? []}
              isLoading={messages.isLoading}
              isError={messages.isError}
              onClose={() => replaceQuery({ thread: undefined })}
            />
          </div>
        </div>
      </PageContainer>

      <NewThreadDialog
        open={newThreadOpen}
        onOpenChange={setNewThreadOpen}
        onCreated={(threadId) => replaceQuery({ thread: threadId })}
      />
    </>
  );
}
