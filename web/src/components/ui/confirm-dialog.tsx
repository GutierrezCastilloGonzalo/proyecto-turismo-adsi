"use client";

import type { ReactNode } from "react";

import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

type ConfirmDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: ReactNode;
  disabled?: boolean;
  /** @deprecated Use `description` instead */
  desc?: React.JSX.Element | string;
  description?: React.JSX.Element | string;
  cancelBtnText?: ReactNode;
  cancelLabel?: ReactNode;
  /** @deprecated Use `confirmLabel` instead */
  confirmText?: ReactNode;
  confirmLabel?: ReactNode;
  destructive?: boolean;
  variant?: "destructive" | "default";
  /** @deprecated Use `onConfirm` instead */
  handleConfirm?: () => void;
  onConfirm?: () => void;
  /** @deprecated Use `isPending` instead */
  isLoading?: boolean;
  isPending?: boolean;
  className?: string;
  children?: ReactNode;
  leftActions?: ReactNode;
  rightActions?: ReactNode;
  middleActions?: ReactNode;
};

export function ConfirmDialog(props: ConfirmDialogProps) {
  const {
    title,
    desc,
    description,
    children,
    className,
    confirmText,
    confirmLabel,
    cancelBtnText,
    cancelLabel,
    destructive,
    variant,
    isLoading,
    isPending,
    disabled = false,
    handleConfirm,
    onConfirm,
    leftActions,
    rightActions,
    middleActions,
    ...actions
  } = props;

  const resolvedDesc = description ?? desc;
  const resolvedConfirmLabel = confirmLabel ?? confirmText ?? "Continuar";
  const resolvedCancelLabel = cancelBtnText ?? cancelLabel ?? "Cancelar";
  const resolvedIsLoading = isPending ?? isLoading ?? false;
  const resolvedOnConfirm = onConfirm ?? handleConfirm;
  const resolvedDestructive = destructive ?? variant === "destructive";

  return (
    <AlertDialog {...actions}>
      <AlertDialogContent className={cn(className && className)}>
        <AlertDialogHeader className="text-start">
          <AlertDialogTitle>{title}</AlertDialogTitle>
          {resolvedDesc ? (
            <AlertDialogDescription>{resolvedDesc}</AlertDialogDescription>
          ) : null}
        </AlertDialogHeader>
        {children}
        <AlertDialogFooter>
          {leftActions}
          <AlertDialogCancel disabled={resolvedIsLoading}>
            {resolvedCancelLabel}
          </AlertDialogCancel>
          {middleActions}
          <Button
            variant={resolvedDestructive ? "destructive" : "default"}
            onClick={resolvedOnConfirm}
            disabled={disabled || resolvedIsLoading}
          >
            {resolvedConfirmLabel}
          </Button>
          {rightActions}
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
