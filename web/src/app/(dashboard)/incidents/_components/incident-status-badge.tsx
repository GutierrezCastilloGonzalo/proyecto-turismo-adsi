import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

const STATUS_LABEL: Record<string, string> = {
  OPEN: "Abierta",
  IN_PROGRESS: "En proceso",
  RESOLVED: "Resuelta",
  CLOSED: "Cerrada",
};

const STATUS_CLASS: Record<string, string> = {
  OPEN: "border-destructive/50 bg-destructive/10 text-destructive",
  IN_PROGRESS:
    "border-amber-500/40 bg-amber-500/10 text-amber-700 dark:text-amber-300",
  RESOLVED:
    "border-emerald-500/40 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300",
  CLOSED: "",
};

export function IncidentStatusBadge({ status }: { status: string }) {
  return (
    <Badge
      variant="outline"
      className={cn("font-normal", STATUS_CLASS[status])}
    >
      {STATUS_LABEL[status] ?? status}
    </Badge>
  );
}
