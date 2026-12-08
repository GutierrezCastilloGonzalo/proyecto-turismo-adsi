"use client";

import type { ReactNode } from "react";

import { FormLayout } from "@/components/layout/form-layout";
import { cn } from "@/lib/utils";

import { useTourAttributeLines } from "../../_hooks/use-tour-attribute-lines";
import { useTourTariff } from "../../_hooks/use-tour-tariff";
import { useTourVariants } from "../../_hooks/use-tour-variants";
import { BasePriceStep } from "./base-price-step";
import { PriceCriteriaStep } from "./price-criteria-step";
import { PriceMatrixStep } from "./price-matrix-step";

type Props = {
  tourId: string;
  canEdit: boolean;
};

/**
 * Tres pasos en el orden en que uno piensa un precio: base → qué lo hace
 * variar → tabla con todo lo que sale de eso. Antes eran dos pestañas
 * (Tarifario / Variantes) que hablaban de "ejes" y "combinaciones
 * materializadas"; nadie fuera de software entendía qué iba en cada una.
 */
export function TariffWorkspace({ tourId, canEdit }: Props) {
  const tariff = useTourTariff(tourId);
  const lines = useTourAttributeLines(tourId);
  const variants = useTourVariants(tourId);

  const hasTariff = Boolean(tariff.data);
  const basePrice = tariff.data ? Number(tariff.data.basePrice) : 0;
  const currency = tariff.data?.currency ?? "";

  return (
    <FormLayout className="gap-10">
      <Step
        number={1}
        title="Precio base"
        help="Lo que paga un pasajero cuando ninguna opción ajusta el precio. Todos los demás precios se calculan a partir de este."
      >
        <BasePriceStep tourId={tourId} canEdit={canEdit} tariff={tariff} />
      </Step>

      <Step
        number={2}
        title="¿Qué hace variar el precio?"
        help="Agrega criterios como tipo de pasajero o modalidad. Cada opción suma o resta un ajuste sobre el precio base."
        locked={!tariff.isLoading && !hasTariff}
      >
        <PriceCriteriaStep
          tourId={tourId}
          canEdit={canEdit}
          basePrice={basePrice}
          currency={currency}
          lines={lines}
          variants={variants.data ?? []}
        />
      </Step>

      <Step
        number={3}
        title="Tabla de precios"
        help="Todas las combinaciones posibles y lo que paga cada pasajero. Abre una fila para poner precios distintos según el tamaño del grupo."
        locked={!tariff.isLoading && !hasTariff}
      >
        <PriceMatrixStep
          tourId={tourId}
          canEdit={canEdit}
          basePrice={basePrice}
          currency={currency}
          lines={lines}
          variants={variants}
        />
      </Step>
    </FormLayout>
  );
}

function Step({
  number,
  title,
  help,
  locked = false,
  children,
}: {
  number: number;
  title: string;
  help: string;
  locked?: boolean;
  children: ReactNode;
}) {
  return (
    <section className="relative space-y-4">
      <div className="flex gap-3">
        <span
          aria-hidden
          className={cn(
            "flex size-7 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold tabular-nums",
            locked
              ? "border border-dashed border-muted-foreground/60 text-muted-foreground"
              : "bg-primary text-primary-foreground",
          )}
        >
          {number}
        </span>
        <div className="min-w-0 space-y-1 pt-0.5">
          <h2 className="font-heading text-base font-semibold">{title}</h2>
          <p className="text-sm text-muted-foreground">{help}</p>
        </div>
      </div>

      {locked ? (
        <p className="ml-10 rounded-lg border border-dashed border-border/70 px-3 py-2 text-xs text-muted-foreground">
          Primero define el precio base.
        </p>
      ) : (
        <div className="sm:ml-10">{children}</div>
      )}
    </section>
  );
}
