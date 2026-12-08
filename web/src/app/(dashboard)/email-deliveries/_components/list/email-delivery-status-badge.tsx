import {
  AlertCircleIcon,
  CheckCircle2Icon,
  CircleDashedIcon,
  Clock3Icon,
  LoaderCircleIcon,
  XCircleIcon,
} from "lucide-react";

import { Badge } from "@/components/ui/badge";

import type { EmailDeliveryStatusInfo } from "../../_types/email-deliveries.types";

type BadgeVariant =
  | "success"
  | "danger"
  | "warning"
  | "info"
  | "outline"
  | "secondary";

export function EmailDeliveryStatusBadge({
  status,
}: {
  status: EmailDeliveryStatusInfo;
}) {
  const config = getStatusConfig(status.value);
  const label = status.label?.singular?.trim() || status.code || status.value;
  const Icon = config.icon;

  return (
    <Badge variant={config.variant}>
      <Icon aria-hidden="true" />
      {label}
    </Badge>
  );
}

function getStatusConfig(status: EmailDeliveryStatusInfo["value"]): {
  icon: typeof CircleDashedIcon;
  variant: BadgeVariant;
} {
  switch (status) {
    case "Sent":
      return { icon: CheckCircle2Icon, variant: "success" };
    case "Failed":
      return { icon: XCircleIcon, variant: "danger" };
    case "RetryScheduled":
      return { icon: Clock3Icon, variant: "warning" };
    case "Sending":
      return { icon: LoaderCircleIcon, variant: "info" };
    case "Skipped":
      return { icon: AlertCircleIcon, variant: "outline" };
    default:
      return { icon: CircleDashedIcon, variant: "secondary" };
  }
}
