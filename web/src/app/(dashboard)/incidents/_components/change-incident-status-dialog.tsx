"use client";

import { useEffect, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { Textarea } from "@/components/ui/textarea";
import { useUpdateIncidentStatus } from "@/hooks/use-incident-actions";
import type { components } from "@/lib/api-types";

type IncidentResponse = components["schemas"]["IncidentResponse"];

const STATUS_OPTIONS = [
  { value: "OPEN", label: "Abierta" },
  { value: "IN_PROGRESS", label: "En proceso" },
  { value: "RESOLVED", label: "Resuelta" },
  { value: "CLOSED", label: "Cerrada" },
];

const REQUIRES_ACTION_TAKEN = new Set(["RESOLVED", "CLOSED"]);

type Props = {
  incident: IncidentResponse | null;
  onOpenChange: (open: boolean) => void;
};

/**
 * Validación duplicada del lado del cliente: el servidor ya exige `actionTaken`
 * al resolver/cerrar (Incident.ChangeStatus), esto sólo da feedback inmediato
 * sin esperar el roundtrip.
 */
export function ChangeIncidentStatusDialog({ incident, onOpenChange }: Props) {
  const { updateStatusAsync, isPending } = useUpdateIncidentStatus();
  const [status, setStatus] = useState(incident?.status ?? "OPEN");
  const [actionTaken, setActionTaken] = useState(incident?.actionTaken ?? "");
  const [incidentCost, setIncidentCost] = useState(
    incident?.incidentCost !== null && incident?.incidentCost !== undefined
      ? String(incident.incidentCost)
      : "",
  );

  const open = incident !== null;
  const needsActionTaken = REQUIRES_ACTION_TAKEN.has(status);
  const canSubmit = !needsActionTaken || actionTaken.trim() !== "";

  // El estado local sólo se inicializa una vez con useState(); sin este efecto,
  // reabrir el dialog sobre OTRA fila seguía mostrando los valores de la
  // primera, porque el componente ya estaba montado (open pasa a controlarse
  // por incident !== null, no dispara onOpenChange del lado del Dialog).
  useEffect(() => {
    if (!incident) return;
    setStatus(incident.status);
    setActionTaken(incident.actionTaken ?? "");
    setIncidentCost(
      incident.incidentCost !== null && incident.incidentCost !== undefined
        ? String(incident.incidentCost)
        : "",
    );
  }, [incident]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Actualizar incidencia</DialogTitle>
          <DialogDescription>{incident?.description}</DialogDescription>
        </DialogHeader>

        <div className="space-y-3">
          <Field>
            <FieldLabel>Estado</FieldLabel>
            <Select
              items={STATUS_OPTIONS}
              value={status}
              onValueChange={(value) => {
                if (typeof value === "string") setStatus(value);
              }}
            >
              <SelectTrigger className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {STATUS_OPTIONS.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>

          <Field>
            <FieldLabel>
              Acción tomada
              {needsActionTaken
                ? " (obligatoria para resolver o cerrar)"
                : " (opcional)"}
            </FieldLabel>
            <Textarea
              value={actionTaken}
              onChange={(e) => setActionTaken(e.target.value)}
              placeholder="Qué se hizo para resolverlo"
              rows={3}
            />
          </Field>

          <Field>
            <FieldLabel>Costo del incidente (opcional)</FieldLabel>
            <Input
              type="number"
              min={0}
              step="0.01"
              inputMode="decimal"
              value={incidentCost}
              onChange={(e) => setIncidentCost(e.target.value)}
              placeholder="0.00"
            />
          </Field>
        </div>

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            disabled={isPending}
            onClick={() => onOpenChange(false)}
          >
            Cancelar
          </Button>
          <Button
            type="button"
            disabled={!canSubmit || isPending}
            onClick={async () => {
              if (!incident) return;
              try {
                await updateStatusAsync({
                  id: incident.id,
                  status,
                  actionTaken: actionTaken.trim() || null,
                  incidentCost: incidentCost.trim()
                    ? Number(incidentCost)
                    : null,
                });
                onOpenChange(false);
              } catch {
                // El toast de error lo emite el onError del hook.
              }
            }}
          >
            {isPending ? <Spinner className="size-4" /> : null}
            Guardar
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
