import type {
  CorrespondenceQueryState,
  EmailCategory,
} from "../_types/correspondence.types";

const VALID_CATEGORIES: readonly EmailCategory[] = [
  "Primary",
  "Social",
  "Promotions",
  "Updates",
  "Forums",
];

function parseCategory(value: string | null): EmailCategory {
  return VALID_CATEGORIES.includes(value as EmailCategory)
    ? (value as EmailCategory)
    : "Primary";
}

export function parseCorrespondenceQuery(
  params: URLSearchParams,
): CorrespondenceQueryState {
  return {
    thread: normalizeQueryValue(params.get("thread")),
    category: parseCategory(params.get("category")),
  };
}

export function updateCorrespondenceQuery(
  current: URLSearchParams,
  updates: Partial<CorrespondenceQueryState>,
): URLSearchParams {
  const next = new URLSearchParams(current);
  if ("thread" in updates) setOrDelete(next, "thread", updates.thread);
  // category siempre tiene un valor concreto (nunca "sin filtro") — una vez que el usuario tocó
  // un tab, el query string lo refleja explícito en vez de quedar ambiguo por ausencia.
  if (updates.category) next.set("category", updates.category);
  return next;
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
