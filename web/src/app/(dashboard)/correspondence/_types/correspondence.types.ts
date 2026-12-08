import type { components } from "@/lib/api-types";

export type MailboxResponse = components["schemas"]["MailboxResponse"];
export type ThreadListItem = components["schemas"]["ThreadListItemResponse"];
export type ThreadMessage = components["schemas"]["ThreadMessageResponse"];
export type EmailCategory = components["schemas"]["EmailCategory"];

export type CorrespondenceQueryState = {
  thread?: string;
  category: EmailCategory;
};
