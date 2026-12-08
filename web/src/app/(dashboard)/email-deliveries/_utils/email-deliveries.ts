import { isSameDay, subDays } from "date-fns";

import { nowLocal, parseDateTimeString } from "@/lib/date";

import type {
  EmailDeliveryQueryState,
  EmailDeliveryView,
} from "../_types/email-deliveries.types";

export type EmailDeliveryTimeBucket = "today" | "yesterday" | "earlier";

export const EMAIL_DELIVERY_BUCKETS: readonly EmailDeliveryTimeBucket[] = [
  "today",
  "yesterday",
  "earlier",
];

export function parseEmailDeliveryQuery(
  params: URLSearchParams,
): EmailDeliveryQueryState {
  const rawView = params.get("view");
  const view = isEmailDeliveryView(rawView) ? rawView : "all";
  const type = normalizeQueryValue(params.get("type"));
  const search = normalizeQueryValue(params.get("search"));
  const delivery = normalizeQueryValue(params.get("delivery"));

  return { view, type, search, delivery };
}

function isEmailDeliveryView(value: string | null): value is EmailDeliveryView {
  return (
    value === "all" ||
    value === "attention" ||
    value === "in-progress" ||
    value === "completed"
  );
}

export function updateEmailDeliveryQuery(
  current: URLSearchParams,
  updates: Partial<EmailDeliveryQueryState>,
): URLSearchParams {
  const next = new URLSearchParams(current);

  if (updates.view !== undefined) {
    if (updates.view === "all") next.delete("view");
    else next.set("view", updates.view);
  }
  if ("type" in updates) setOrDelete(next, "type", updates.type);
  if ("search" in updates) setOrDelete(next, "search", updates.search);
  if ("delivery" in updates) setOrDelete(next, "delivery", updates.delivery);

  return next;
}

export function getBucketLabel(bucket: EmailDeliveryTimeBucket): string {
  if (bucket === "today") return "Hoy";
  if (bucket === "yesterday") return "Ayer";
  return "Anteriores";
}

export function getEmailDeliveryTimeBucket(
  value: string,
): EmailDeliveryTimeBucket {
  const date = parseDateTimeString(value);
  const today = nowLocal();
  if (isSameDay(date, today)) return "today";
  if (isSameDay(date, subDays(today, 1))) return "yesterday";
  return "earlier";
}

export function groupEmailDeliveriesByTime<T>(
  items: readonly T[],
  getDate: (item: T) => string,
): Map<EmailDeliveryTimeBucket, T[]> {
  const groups = new Map<EmailDeliveryTimeBucket, T[]>([
    ["today", []],
    ["yesterday", []],
    ["earlier", []],
  ]);

  for (const item of items) {
    groups.get(getEmailDeliveryTimeBucket(getDate(item)))?.push(item);
  }

  return groups;
}

function normalizeQueryValue(value: string | null): string | undefined {
  const normalized = value?.trim();
  return normalized ? normalized.slice(0, 120) : undefined;
}

function setOrDelete(
  params: URLSearchParams,
  key: string,
  value: string | undefined,
): void {
  const normalized = value?.trim();
  if (normalized) params.set(key, normalized);
  else params.delete(key);
}
