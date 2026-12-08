"use client";

import { MailPlusIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";

export function CorrespondenceNoMailbox() {
  return (
    <div className="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed px-6 py-16 text-center">
      <div className="flex size-12 items-center justify-center rounded-full bg-muted">
        <MailPlusIcon className="size-6 text-muted-foreground" />
      </div>
      <div className="space-y-1">
        <h2 className="text-lg font-medium">Conecta tu buzón de correo</h2>
        <p className="max-w-sm text-sm text-muted-foreground">
          Para chatear con tus clientes por correo primero necesitas conectar tu
          Gmail desde tus preferencias de cuenta.
        </p>
      </div>
      <Button
        nativeButton={false}
        render={<Link href="/account/mail-server" />}
      >
        Conectar buzón
      </Button>
    </div>
  );
}
