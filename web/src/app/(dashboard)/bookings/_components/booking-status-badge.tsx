import { Badge } from "@/components/ui/badge";

const STATUS_META: Record<
  string,
  { label: string; variant: "warning" | "success" | "danger" }
> = {
  QUOTE: { label: "Cotización", variant: "warning" },
  CONFIRMED: { label: "Confirmada", variant: "success" },
  CANCELLED: { label: "Cancelada", variant: "danger" },
};

export function BookingStatusBadge({ status }: { status: string }) {
  const meta = STATUS_META[status];
  return (
    <Badge variant={meta?.variant ?? "outline"}>{meta?.label ?? status}</Badge>
  );
}
