import type { components } from "@/lib/api-types";

export type EmailDeliveryStatus = components["schemas"]["EmailDeliveryStatus"];
export type EmailDeliveryStatusInfo =
  components["schemas"]["EmailDeliveryStatusInfo"];
export type EmailDeliveryListItem =
  components["schemas"]["EmailDeliveryListItemResponse"];
export type EmailDeliveryDetail =
  components["schemas"]["EmailDeliveryDetailResponse"];
export type EmailDeliveryContentPreview =
  components["schemas"]["EmailDeliveryContentPreviewResponse"];
export type EmailDeliveryOverview =
  components["schemas"]["EmailDeliveryOverviewResponse"];
export type EmailDeliveryInboxSummary =
  components["schemas"]["EmailDeliveryInboxSummaryResponse"];
export type EmailDeliveryMessageTypeSummary =
  components["schemas"]["EmailDeliveryMessageTypeSummaryResponse"];

export type EmailDeliveryView =
  | "all"
  | "attention"
  | "in-progress"
  | "completed";

export type EmailDeliveryQueryState = {
  view: EmailDeliveryView;
  type?: string;
  search?: string;
  delivery?: string;
};
