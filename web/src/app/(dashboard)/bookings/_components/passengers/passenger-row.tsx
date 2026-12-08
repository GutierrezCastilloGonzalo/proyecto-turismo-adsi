"use client";

import {
  AlertTriangleIcon,
  ArchiveIcon,
  CheckIcon,
  ChevronDownIcon,
  FileIcon,
  HeartPulseIcon,
  Loader2Icon,
  MapPinIcon,
  SearchIcon,
  UtensilsIcon,
} from "lucide-react";
import { useEffect, useId, useRef, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { DatePickerField } from "@/components/ui/date-picker-field";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  CountryFlag,
  NationalityPicker,
} from "@/components/ui/nationality-picker";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { useAuthorization } from "@/hooks/use-authorization";
import { isLookupUnavailableError } from "@/lib/identity-lookup";
import { cn } from "@/lib/utils";
import { passengerDocumentPermissions } from "../../_constants/passenger-permissions";
import {
  isLookupableDni,
  usePassengerDniLookup,
} from "../../_hooks/use-passenger-dni-lookup";
import type { PassengerItem } from "../../_hooks/use-passengers";
import {
  DOCUMENT_TYPES,
  missingFields,
  type PassengerDraft,
  toDraft,
  toPassengerBody,
} from "../../_schemas/passenger-schema";
import { PassengerDocumentsDialog } from "./documents/passenger-documents-dialog";

type Props = {
  passenger: PassengerItem;
  /** Posición dentro de la reserva, para titular la ficha. */
  index: number;
  /** Fecha de viaje de la reserva: la trae la página de la reserva, para la alerta de vencimiento de documentos. */
  travelDate: string | null | undefined;
  canUpdate: boolean;
  canArchive: boolean;
  onSave: (body: ReturnType<typeof toPassengerBody>) => Promise<unknown>;
  onArchive: () => void;
};

type SaveState = "idle" | "saving" | "saved" | "error";

/**
 * La ficha de un pasajero, editable en línea.
 *
 * <p><b>La ficha es la unidad de guardado, no el campo.</b> El endpoint reemplaza
 * los datos enteros, así que guardar campo por campo tenía dos consecuencias: el
 * segundo envío se armaba con los datos viejos y revertía lo recién escrito, y
 * escribir el número de documento antes de elegir el tipo mandaba medio par, que
 * el backend rechaza. Con borrador local se manda una sola vez, completa y
 * coherente, cuando el foco sale de la ficha.</p>
 */
export function PassengerRow({
  passenger,
  index,
  travelDate,
  canUpdate,
  canArchive,
  onSave,
  onArchive,
}: Props) {
  const [draft, setDraft] = useState<PassengerDraft>(() => toDraft(passenger));
  const [expanded, setExpanded] = useState(false);
  const [documentsOpen, setDocumentsOpen] = useState(false);
  const [state, setState] = useState<SaveState>("idle");
  const savedRef = useRef<PassengerDraft>(toDraft(passenger));

  const { canAccessPermission } = useAuthorization();
  const canViewDocuments = canAccessPermission(
    passengerDocumentPermissions.view.resource,
    passengerDocumentPermissions.view.action,
  );
  const canUploadDocuments = canAccessPermission(
    passengerDocumentPermissions.upload.resource,
    passengerDocumentPermissions.upload.action,
  );
  const canDeleteDocuments = canAccessPermission(
    passengerDocumentPermissions.delete.resource,
    passengerDocumentPermissions.delete.action,
  );

  const nameId = useId();
  const typeId = useId();
  const numberId = useId();
  const birthId = useId();
  const nationalityId = useId();
  const pickupId = useId();
  const dietId = useId();
  const medicalId = useId();
  const emergencyNameId = useId();
  const emergencyPhoneId = useId();

  // Cuando el servidor devuelve la ficha guardada, el borrador se realinea. Sin
  // esto, dos pestañas abiertas sobre la misma reserva se pisarían.
  useEffect(() => {
    const next = toDraft(passenger);
    savedRef.current = next;
    setDraft(next);
  }, [passenger]);

  const set = <K extends keyof PassengerDraft>(
    field: K,
    value: PassengerDraft[K],
  ) => setDraft((current) => ({ ...current, [field]: value }));

  const dirty = JSON.stringify(draft) !== JSON.stringify(savedRef.current);

  /** El par de documento va junto o no va: medio par lo rechaza el backend. */
  const halfDocument =
    Boolean(draft.documentType) !== Boolean(draft.documentNumber.trim());

  /**
   * Por qué la ficha no se puede guardar todavía. Se muestra en vez de
   * "Sin guardar": frenar el envío sin decir el motivo deja al asesor tecleando
   * contra una ficha que nunca se guarda.
   */
  const blockedReason = !draft.fullName.trim()
    ? "Falta el nombre"
    : halfDocument
      ? draft.documentType
        ? "Falta el número"
        : "Falta el tipo de documento"
      : null;

  /**
   * El guardado se dispara en un efecto y no dentro del propio manejador de
   * foco.
   *
   * <p>El picker de fecha confirma su valor en <i>su</i> blur, que ocurre en el
   * mismo evento que el de la ficha. Guardando en el manejador, el cuerpo se
   * armaba con el borrador del render anterior y la fecha recién escrita se
   * perdía — salir de la ficha desde ese campo mandaba <code>birthDate: null</code>.
   * Pedirlo por estado deja que React aplique las dos actualizaciones y recién
   * entonces se guarda, ya con la fecha adentro.</p>
   */
  const [flushRequested, setFlushRequested] = useState(false);

  // ── Prellenado por DNI ────────────────────────────────────────────────────
  const [lookupRequested, setLookupRequested] = useState(false);
  const canLookup = isLookupableDni(draft.documentType, draft.documentNumber);
  const lookup = usePassengerDniLookup(draft.documentNumber, lookupRequested);

  // El botón se rearma cuando cambia el número: si no, consultado un DNI nunca
  // se podría consultar el siguiente.
  useEffect(() => setLookupRequested(false), [draft.documentNumber]);

  useEffect(() => {
    const name = lookup.data?.name;
    if (!name) return;
    setDraft((current) => ({
      ...current,
      fullName: name,
      nationality: current.nationality || "PE",
    }));
  }, [lookup.data]);

  useEffect(() => {
    if (!flushRequested) return;
    setFlushRequested(false);

    if (!dirty || blockedReason) return;

    const sent = draft;
    setState("saving");
    onSave(toPassengerBody(sent))
      .then(() => {
        // Se alinea acá y no esperando al refetch: entre el guardado y la
        // respuesta la ficha decía "Sin guardar" cuando ya estaba guardada.
        savedRef.current = sent;
        setState("saved");
        window.setTimeout(() => setState("idle"), 1500);
      })
      .catch(() => setState("error"));
  }, [flushRequested, dirty, blockedReason, draft, onSave]);

  /** Sale de la ficha, no de un campo: tabular entre columnas no dispara nada. */
  function handleBlur(event: React.FocusEvent<HTMLLIElement>) {
    if (event.currentTarget.contains(event.relatedTarget as Node | null))
      return;
    setFlushRequested(true);
  }

  const missing = missingFields(draft);
  const tags = [
    draft.pickupLocation && { icon: MapPinIcon, label: draft.pickupLocation },
    draft.dietaryRestrictions && {
      icon: UtensilsIcon,
      label: draft.dietaryRestrictions,
    },
    draft.medicalNotes && { icon: HeartPulseIcon, label: draft.medicalNotes },
  ].filter(Boolean) as { icon: typeof MapPinIcon; label: string }[];

  return (
    <li
      onBlur={handleBlur}
      className={cn(
        "rounded-xl border p-4 transition-colors",
        state === "error"
          ? "border-destructive/50 bg-destructive/5"
          : dirty
            ? "border-primary/40 bg-primary/5"
            : "border-border/60",
      )}
    >
      <div className="mb-3 flex flex-wrap items-center gap-2">
        <span className="flex items-center gap-2 text-sm font-medium">
          {draft.nationality ? (
            <CountryFlag country={draft.nationality} />
          ) : null}
          <span>Pasajero {index + 1}</span>
          {draft.fullName.trim() ? (
            <span className="font-normal text-muted-foreground">
              {draft.fullName.trim()}
            </span>
          ) : null}
        </span>

        <div className="ml-auto flex items-center gap-1">
          <SaveIndicator
            state={state}
            dirty={dirty}
            missing={missing}
            blocked={blockedReason}
          />
          {canViewDocuments ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              onClick={() => setDocumentsOpen(true)}
            >
              <FileIcon className="size-3.5" />
              Documentos
            </Button>
          ) : null}
          {canArchive ? (
            <Button type="button" variant="ghost" size="xs" onClick={onArchive}>
              <ArchiveIcon className="size-3.5" />
              Archivar
            </Button>
          ) : null}
        </div>
      </div>

      <div className="grid gap-4 @2xl:grid-cols-3">
        <Field className="@2xl:col-span-2">
          <FieldLabel htmlFor={nameId}>Nombre completo</FieldLabel>
          <Input
            id={nameId}
            value={draft.fullName}
            disabled={!canUpdate}
            placeholder="Como figura en el documento"
            onChange={(e) => set("fullName", e.target.value)}
          />
        </Field>

        <Field>
          <FieldLabel htmlFor={nationalityId}>Nacionalidad</FieldLabel>
          <NationalityPicker
            id={nationalityId}
            value={draft.nationality}
            disabled={!canUpdate}
            placeholder="Elegir nacionalidad…"
            onChange={(code) => set("nationality", code)}
          />
        </Field>

        <Field data-invalid={halfDocument && !draft.documentType}>
          <FieldLabel htmlFor={typeId}>Tipo de documento</FieldLabel>
          <Select
            items={DOCUMENT_TYPES}
            value={draft.documentType}
            disabled={!canUpdate}
            onValueChange={(value) => {
              if (typeof value === "string") {
                setDraft((current) => ({
                  ...current,
                  documentType: value,
                  nationality:
                    value === "DNI" && !current.nationality
                      ? "PE"
                      : current.nationality,
                }));
              }
            }}
          >
            <SelectTrigger
              id={typeId}
              className="w-full"
              aria-invalid={halfDocument && !draft.documentType}
            >
              <SelectValue placeholder="Elegir…" />
            </SelectTrigger>
            <SelectContent>
              {DOCUMENT_TYPES.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </Field>

        <Field data-invalid={halfDocument && !draft.documentNumber.trim()}>
          <FieldLabel htmlFor={numberId}>Número de documento</FieldLabel>
          <div className="flex gap-2">
            <Input
              id={numberId}
              value={draft.documentNumber}
              disabled={!canUpdate}
              aria-invalid={halfDocument && !draft.documentNumber.trim()}
              placeholder="87654321"
              onChange={(e) => set("documentNumber", e.target.value)}
            />
            {/* Traer el nombre de RENIEC en vez de escribirlo: el manifiesto
                tiene que decirlo como figura en el documento, y un apellido mal
                tecleado no deja subir al tren. */}
            {canUpdate && canLookup ? (
              <Button
                type="button"
                variant="outline"
                size="icon"
                className="size-9 shrink-0"
                disabled={lookup.isFetching}
                title="Traer el nombre desde RENIEC"
                onClick={() => {
                  setLookupRequested(true);
                  if (lookupRequested) void lookup.refetch();
                }}
              >
                {lookup.isFetching ? (
                  <Loader2Icon className="size-4 animate-spin" />
                ) : (
                  <SearchIcon className="size-4" />
                )}
              </Button>
            ) : null}
          </div>
          {lookupRequested && !lookup.isFetching && lookup.isError ? (
            <p className="text-xs text-muted-foreground">
              {isLookupUnavailableError(lookup.error) ? (
                <>
                  RENIEC demoró o no está disponible; escribe el nombre como
                  figura en el documento o{" "}
                  <button
                    type="button"
                    className="font-medium text-foreground underline underline-offset-2"
                    onClick={() => void lookup.refetch()}
                  >
                    reintenta
                  </button>
                  .
                </>
              ) : (
                "No se encontró en RENIEC; escribe el nombre como figura en el documento."
              )}
            </p>
          ) : null}
        </Field>

        <Field>
          <FieldLabel htmlFor={birthId}>Fecha de nacimiento</FieldLabel>
          {/* El picker del repo: máscara al tipear, calendario y botón de
              limpiar. El `input type="date"` nativo no los tiene y cambia de
              forma según el navegador. */}
          <DatePickerField
            id={birthId}
            value={draft.birthDate}
            disabled={!canUpdate}
            placeholder="dd/mm/aaaa"
            endMonth={new Date()}
            onChange={(value) => set("birthDate", value)}
          />
        </Field>
      </div>

      {/* Colapsado por defecto: se llena en una minoría de los pasajeros. Las
          etiquetas de abajo lo muestran igual cuando tiene valor. */}
      <div className="mt-3">
        <Button
          type="button"
          variant="ghost"
          size="xs"
          aria-expanded={expanded}
          onClick={() => setExpanded((value) => !value)}
        >
          <ChevronDownIcon
            className={cn(
              "size-3.5 transition-transform",
              expanded && "rotate-180",
            )}
          />
          Logística y salud
        </Button>

        {expanded ? (
          <div className="mt-3 grid gap-4 @2xl:grid-cols-3">
            <Field>
              <FieldLabel htmlFor={pickupId}>Punto de recojo</FieldLabel>
              <Input
                id={pickupId}
                value={draft.pickupLocation}
                disabled={!canUpdate}
                placeholder="Hotel, dirección o referencia"
                onChange={(e) => set("pickupLocation", e.target.value)}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor={dietId}>
                Restricciones alimentarias
              </FieldLabel>
              <Input
                id={dietId}
                value={draft.dietaryRestrictions}
                disabled={!canUpdate}
                placeholder="Vegano, celíaco…"
                onChange={(e) => set("dietaryRestrictions", e.target.value)}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor={medicalId}>Notas médicas</FieldLabel>
              <Input
                id={medicalId}
                value={draft.medicalNotes}
                disabled={!canUpdate}
                placeholder="Alergias, asma, medicación…"
                onChange={(e) => set("medicalNotes", e.target.value)}
              />
            </Field>

            {/* Van planos y no como referencia a `people`: el contacto de
                emergencia no compra, no vende y no viaja — no es un actor del
                sistema. Y sin documento no hay forma de deduplicarlo. */}
            <Field>
              <FieldLabel htmlFor={emergencyNameId}>
                Contacto de emergencia
              </FieldLabel>
              <Input
                id={emergencyNameId}
                value={draft.emergencyContactName}
                disabled={!canUpdate}
                placeholder="Nombre y parentesco"
                onChange={(e) => set("emergencyContactName", e.target.value)}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor={emergencyPhoneId}>
                Teléfono de emergencia
              </FieldLabel>
              <Input
                id={emergencyPhoneId}
                value={draft.emergencyContactPhone}
                disabled={!canUpdate}
                placeholder="+51 999 888 777"
                onChange={(e) => set("emergencyContactPhone", e.target.value)}
              />
            </Field>
          </div>
        ) : tags.length > 0 ? (
          <div className="mt-2 flex flex-wrap gap-1.5">
            {tags.map((tag) => (
              <Badge
                key={tag.label}
                variant="secondary"
                className="gap-1 font-normal"
              >
                <tag.icon className="size-3" />
                {tag.label}
              </Badge>
            ))}
          </div>
        ) : null}
      </div>

      {canViewDocuments ? (
        <PassengerDocumentsDialog
          passengerId={passenger.id}
          passengerName={draft.fullName.trim() || `Pasajero ${index + 1}`}
          travelDate={travelDate}
          canUpload={canUploadDocuments}
          canDelete={canDeleteDocuments}
          open={documentsOpen}
          onOpenChange={setDocumentsOpen}
        />
      ) : null}
    </li>
  );
}

/**
 * Un solo lugar para el estado de la ficha. Reemplaza al toast por guardado: la
 * lista puede guardar cuatro fichas seguidas y cuatro avisos apilados no dicen
 * cuál es cuál.
 */
function SaveIndicator({
  state,
  dirty,
  missing,
  blocked,
}: {
  state: SaveState;
  dirty: boolean;
  missing: string[];
  blocked: string | null;
}) {
  if (state === "saving")
    return (
      <span className="flex items-center gap-1 text-xs text-muted-foreground">
        <Loader2Icon className="size-3.5 animate-spin" />
        Guardando…
      </span>
    );

  if (state === "saved")
    return (
      <span className="flex items-center gap-1 text-xs text-emerald-600">
        <CheckIcon className="size-3.5" />
        Guardado
      </span>
    );

  if (state === "error")
    return (
      <Badge variant="destructive" className="font-normal">
        No se pudo guardar
      </Badge>
    );

  if (blocked)
    return (
      <Badge
        variant="outline"
        className="gap-1 border-destructive/40 bg-destructive/10 font-normal text-destructive"
        title="La ficha no se guarda hasta completar esto"
      >
        <AlertTriangleIcon className="size-3" />
        {blocked}
      </Badge>
    );

  if (dirty)
    return (
      <span
        className="text-xs text-muted-foreground"
        title="Se guarda al salir de la ficha"
      >
        Sin guardar
      </span>
    );

  if (missing.length > 0)
    return (
      <Badge
        variant="outline"
        className="gap-1 border-amber-500/40 bg-amber-500/10 font-normal text-amber-700 dark:text-amber-300"
        title={`Falta para el manifiesto: ${missing.join(", ")}`}
      >
        <AlertTriangleIcon className="size-3" />
        Falta {missing.join(", ")}
      </Badge>
    );

  return null;
}
