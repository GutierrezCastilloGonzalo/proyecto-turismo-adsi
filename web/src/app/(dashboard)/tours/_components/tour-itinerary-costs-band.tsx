"use client";

import { Edit2Icon, PlusIcon, Trash2Icon } from "lucide-react";
import { useEffect, useState } from "react";

import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useAuthorization } from "@/hooks/use-authorization";
import type { components } from "@/lib/api-types";
import { itineraryCostPermissions } from "../_constants/itinerary-cost-permissions";
import {
  useDeleteItineraryCost,
  useItineraryCosts,
} from "../_hooks/use-itinerary-costs";
import { useTourItineraries } from "../_hooks/use-tour-itineraries";
import { BILLING_UNIT_LABELS } from "../_schemas/itinerary-cost-schema";
import { ItineraryCostDialog } from "./itinerary-cost-dialog";

type ItineraryCostResponse = components["schemas"]["ItineraryCostResponse"];

type Props = {
  tourId: string;
  canEditTour: boolean;
};

const CHARGE_TYPE_LABELS = BILLING_UNIT_LABELS;

export function TourItineraryCostsBand({ tourId, canEditTour }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    itineraryCostPermissions.view.resource,
    itineraryCostPermissions.view.action,
  );
  const canCreate = canAccessPermission(
    itineraryCostPermissions.create.resource,
    itineraryCostPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    itineraryCostPermissions.update.resource,
    itineraryCostPermissions.update.action,
  );
  const canDelete = canAccessPermission(
    itineraryCostPermissions.delete.resource,
    itineraryCostPermissions.delete.action,
  );

  const { data: itineraries, isLoading: isLoadingItineraries } =
    useTourItineraries(tourId, canView);
  const days = itineraries ?? [];

  const [selectedItineraryId, setSelectedItineraryId] = useState<string>("");

  useEffect(() => {
    if (selectedItineraryId) return;
    if (days.length > 0) setSelectedItineraryId(days[0].id);
  }, [days, selectedItineraryId]);

  const { data: costs, isLoading: isLoadingCosts } = useItineraryCosts(
    selectedItineraryId,
    canView && Boolean(selectedItineraryId),
  );
  const { deleteItineraryCostAsync } = useDeleteItineraryCost();

  const [dialogOpen, setDialogOpen] = useState(false);
  const [costToEdit, setCostToEdit] = useState<ItineraryCostResponse | null>(
    null,
  );

  if (!canView) return null;

  const allCosts = costs ?? [];

  const handleOpenCreate = () => {
    setCostToEdit(null);
    setDialogOpen(true);
  };

  const handleOpenEdit = (cost: ItineraryCostResponse) => {
    setCostToEdit(cost);
    setDialogOpen(true);
  };

  const dayOptions = days.map((day) => ({
    value: day.id,
    label: day.title?.trim()
      ? `Día ${day.dayNumber} — ${day.title}`
      : `Día ${day.dayNumber}`,
  }));

  return (
    <FormLayout>
      <FormBand
        title="Costos de itinerario"
        description="Plantilla de costos por servicio para cada día del itinerario: servicio, proveedor, tipo de cobro y monto."
      >
        <div className="space-y-4">
          {isLoadingItineraries ? (
            <Skeleton className="h-10 rounded-xl" />
          ) : days.length === 0 ? (
            <div className="rounded-xl border border-dashed border-border/70 p-8 text-center text-sm text-muted-foreground">
              Todavía no hay días de itinerario para este tour — se agregan
              desde la ficha de Itinerario.
            </div>
          ) : (
            <>
              <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="w-full sm:max-w-xs">
                  <Select
                    items={dayOptions}
                    value={selectedItineraryId || null}
                    onValueChange={(val) => {
                      if (val) setSelectedItineraryId(val);
                    }}
                  >
                    <SelectTrigger className="h-9 w-full">
                      <SelectValue placeholder="Selecciona un día" />
                    </SelectTrigger>
                    <SelectContent>
                      {dayOptions.map((opt) => (
                        <SelectItem key={opt.value} value={opt.value}>
                          {opt.label}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                {canEditTour && canCreate ? (
                  <Button
                    type="button"
                    size="sm"
                    onClick={handleOpenCreate}
                    disabled={!selectedItineraryId}
                  >
                    <PlusIcon className="size-4 mr-1" />
                    Nuevo costo
                  </Button>
                ) : null}
              </div>

              {isLoadingCosts ? (
                <Skeleton className="h-48 rounded-xl" />
              ) : allCosts.length === 0 ? (
                <div className="rounded-xl border border-dashed border-border/70 p-8 text-center text-sm text-muted-foreground">
                  Este día todavía no tiene costos de itinerario configurados.
                </div>
              ) : (
                <div className="rounded-xl border border-border/60 overflow-hidden bg-background">
                  <div className="overflow-x-auto">
                    <Table>
                      <TableHeader>
                        <TableRow className="bg-muted/40 hover:bg-muted/40">
                          <TableHead>Servicio</TableHead>
                          <TableHead>Proveedor</TableHead>
                          <TableHead>Tipo de cobro</TableHead>
                          <TableHead className="text-right">Monto</TableHead>
                          {canEditTour ? (
                            <TableHead className="text-right">
                              Acciones
                            </TableHead>
                          ) : null}
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {allCosts.map((row) => (
                          <TableRow key={row.id}>
                            <TableCell className="font-medium">
                              {row.serviceName ?? "Servicio"}
                            </TableCell>
                            <TableCell className="text-muted-foreground">
                              {row.supplierName ?? "—"}
                            </TableCell>
                            <TableCell>
                              {CHARGE_TYPE_LABELS[row.billingUnit] ??
                                row.billingUnit}
                            </TableCell>
                            <TableCell className="text-right font-bold text-sm">
                              {row.unitPrice === null ||
                              row.unitPrice === undefined ? (
                                "Gratis"
                              ) : (
                                <>
                                  {Number(row.quantity ?? 1).toFixed(2)} ×{" "}
                                  {Number(row.unitPrice).toFixed(2)}{" "}
                                  {row.currencyCode ?? ""}
                                  <span className="block text-xs font-normal text-muted-foreground">
                                    Total {Number(row.lineTotal).toFixed(2)}{" "}
                                    {row.currencyCode ?? ""}
                                  </span>
                                </>
                              )}
                            </TableCell>
                            {canEditTour ? (
                              <TableCell className="text-right">
                                <div className="inline-flex items-center gap-1">
                                  {canUpdate ? (
                                    <Button
                                      type="button"
                                      variant="ghost"
                                      size="icon-xs"
                                      onClick={() => handleOpenEdit(row)}
                                      title="Editar costo"
                                    >
                                      <Edit2Icon className="size-3.5 text-muted-foreground hover:text-foreground" />
                                    </Button>
                                  ) : null}

                                  {canDelete ? (
                                    <Button
                                      type="button"
                                      variant="ghost"
                                      size="icon-xs"
                                      onClick={() =>
                                        void deleteItineraryCostAsync(row.id)
                                      }
                                      title="Eliminar costo"
                                    >
                                      <Trash2Icon className="size-3.5 text-destructive/80 hover:text-destructive" />
                                    </Button>
                                  ) : null}
                                </div>
                              </TableCell>
                            ) : null}
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </div>
                </div>
              )}
            </>
          )}
        </div>

        {selectedItineraryId ? (
          <ItineraryCostDialog
            itineraryId={selectedItineraryId}
            open={dialogOpen}
            onOpenChange={setDialogOpen}
            costToEdit={costToEdit}
          />
        ) : null}
      </FormBand>
    </FormLayout>
  );
}
