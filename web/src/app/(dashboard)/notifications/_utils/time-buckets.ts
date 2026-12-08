export type TimeBucket = "today" | "yesterday" | "earlier";

const BUCKET_LABELS: Record<TimeBucket, string> = {
  today: "Hoy",
  yesterday: "Ayer",
  earlier: "Anteriores",
};

export function getTimeBucket(date: string): TimeBucket {
  const now = new Date();
  const d = new Date(date);

  const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  const yesterdayStart = new Date(todayStart);
  yesterdayStart.setDate(yesterdayStart.getDate() - 1);

  if (d >= todayStart) return "today";
  if (d >= yesterdayStart) return "yesterday";
  return "earlier";
}

export function getBucketLabel(bucket: TimeBucket): string {
  return BUCKET_LABELS[bucket];
}

export function groupByTimeBucket<T>(
  items: T[],
  getDate: (item: T) => string,
): Map<TimeBucket, T[]> {
  const groups = new Map<TimeBucket, T[]>([
    ["today", []],
    ["yesterday", []],
    ["earlier", []],
  ]);

  for (const item of items) {
    const bucket = getTimeBucket(getDate(item));
    groups.get(bucket)?.push(item);
  }

  return groups;
}

export function timeAgo(date: string): string {
  const now = Date.now();
  const then = new Date(date).getTime();
  const diff = Math.floor((now - then) / 1000);
  if (diff < 60) return "ahora";
  if (diff < 3600) return `hace ${Math.floor(diff / 60)}m`;
  if (diff < 86400) return `hace ${Math.floor(diff / 3600)}h`;
  const days = Math.floor(diff / 86400);
  if (days < 30) return `hace ${days}d`;
  return new Date(date).toLocaleDateString("es-PE", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
}
