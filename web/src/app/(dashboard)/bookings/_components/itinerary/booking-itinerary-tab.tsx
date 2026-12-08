"use client";

import {
  closestCenter,
  DndContext,
  type DragEndEvent,
  KeyboardSensor,
  PointerSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import { restrictToVerticalAxis } from "@dnd-kit/modifiers";
import {
  arrayMove,
  SortableContext,
  sortableKeyboardCoordinates,
  useSortable,
  verticalListSortingStrategy,
} from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";
import {
  ChevronDownIcon,
  ChevronUpIcon,
  GripVerticalIcon,
  MapPinIcon,
  MoreHorizontalIcon,
  PencilIcon,
  PlusIcon,
  RotateCcwIcon,
  ShoppingCartIcon,
  Trash2Icon,
} from "lucide-react";
import { useEffect, useMemo, useState } from "react";
import { toast } from "sonner";

import { RichTextRenderer } from "@/components/rich-content/rich-text-renderer";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import { purchaseOrderPermissions } from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import { ItineraryCostDialog } from "../../../tours/_components/itinerary-cost-dialog";
import {
  BILLING_UNIT_LABELS,
  toCreateItineraryCostBody,
  toUpdateItineraryCostBody,
} from "../../../tours/_schemas/itinerary-cost-schema";
import {
  type BookingItineraryCostResponse,
  type BookingItineraryResponse,
  useBookingItineraries,
  useBookingItineraryCosts,
  useCreateBookingItinerary,
  useDeleteBookingItinerary,
  useReorderBookingItineraries,
  useResetBookingItemItineraries,
  useUpdateBookingItinerary,
} from "../../_hooks/use-booking-itineraries";
import {
  type CostPurchaseState,
  type GeneratePurchaseOrdersResponse,
  useGeneratePurchaseOrders,
  useItineraryPurchases,
} from "../../_hooks/use-itinerary-purchases";
import type { BookingItemResponse } from "../../_types/booking";
import { BookingItineraryDayEditor } from "./booking-itinerary-day-editor";
import { CostPurchaseBadge } from "./cost-purchase-badge";
import {
  describeSingleGeneration,
  PurchaseGenerationSummaryDialog,
} from "./purchase-generation-summary-dialog";

const CHARGE_TYPE_LABELS: Record<string, string> = BILLING_UNIT_LABELS;

/**
 * Las mutaciones de borrado ya avisan su error con un toast (`onError` del
 * hook, que muestra el `detail` de la API: p. ej. el 422 de un costo con orden
 * de compra viva). Esto sólo evita que la promesa rechazada quede sin manejar.
 */
function fireAndForget(promise: Promise<unknown>) {
  promise.catch(() => undefined);
}

/** Lo que cada día necesita saber de las compras para pintar sus costos. */
type DayPurchases = {
  canView: boolean;
  canGenerate: boolean;
  isGenerating: boolean;
  stateByCostId: ReadonlyMap<string, CostPurchaseState>;
  onGenerateCost: (costId: string) => void;
};

type Props = {
  bookingId: string;
  bookingCode?: string;
  customerName?: string | null;
  items: BookingItemResponse[];
  canEdit: boolean;
  /** Las compras se generan sólo de una reserva confirmada (la API da 409 si no). */
  bookingStatus: string;
};

/**
 * El itinerario del paquete: los días que trajo cada tour cotizado, en el orden
 * que el asesor decida, con su relato y sus costos. Es una copia — la
 * plantilla del tour no se toca — y sólo se edita mientras es cotización.
 */
export function BookingItineraryTab({
  bookingId,
  items,
  canEdit,
  bookingStatus,
}: Props) {
  const query = useBookingItineraries(bookingId);
  const { createAsync, isPending: isCreating } =
    useCreateBookingItinerary(bookingId);
  const { updateAsync, isPending: isUpdating } =
    useUpdateBookingItinerary(bookingId);
  const { deleteAsync } = useDeleteBookingItinerary(bookingId);
  const { reorderAsync, isPending: isReordering } =
    useReorderBookingItineraries(bookingId);
  const { resetAsync, isPending: isResetting } =
    useResetBookingItemItineraries(bookingId);

  const { canAccessPermission } = useAuthorization();
  const canViewPurchases = canAccessPermission(
    purchaseOrderPermissions.view.resource,
    purchaseOrderPermissions.view.action,
  );
  const canGeneratePurchases =
    bookingStatus === "CONFIRMED" &&
    canAccessPermission(
      purchaseOrderPermissions.create.resource,
      purchaseOrderPermissions.create.action,
    );
  const {
    stateByCostId,
    isLoaded: purchasesLoaded,
    isError: purchasesError,
  } = useItineraryPurchases(bookingId, canViewPurchases);
  const { generateAsync, isPending: isGenerating } =
    useGeneratePurchaseOrders(bookingId);
  const [generation, setGeneration] =
    useState<GeneratePurchaseOrdersResponse | null>(null);

  // El error ya lo muestra el hook con el detalle de la API.
  const generateAll = async () => {
    const result = await generateAsync().catch(() => null);
    if (result) setGeneration(result);
  };
  const generateCost = async (costId: string) => {
    const result = await generateAsync([costId]).catch(() => null);
    if (!result) return;
    const { tone, message } = describeSingleGeneration(result);
    if (tone === "success") toast.success(message);
    else toast.warning(message);
  };

  const purchases: DayPurchases = {
    canView: canViewPurchases && purchasesLoaded,
    canGenerate: canGeneratePurchases,
    isGenerating,
    stateByCostId,
    onGenerateCost: (costId) => void generateCost(costId),
  };

  const [editingId, setEditingId] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [toDelete, setToDelete] = useState<BookingItineraryResponse | null>(
    null,
  );
  const [toReset, setToReset] = useState<BookingItemResponse | null>(null);

  // Orden local para que el arrastre se vea al instante; el servidor manda.
  const serverDays = useMemo(() => query.data ?? [], [query.data]);
  const [order, setOrder] = useState<string[]>([]);
  useEffect(() => {
    setOrder(serverDays.map((d) => d.id));
  }, [serverDays]);
  const days = useMemo(() => {
    const byId = new Map(serverDays.map((d) => [d.id, d]));
    return order
      .map((id) => byId.get(id))
      .filter((d): d is BookingItineraryResponse => Boolean(d));
  }, [order, serverDays]);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 6 } }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  );

  const move = async (from: number, to: number) => {
    if (from < 0 || to < 0 || to >= order.length || from === to) return;
    const next = arrayMove(order, from, to);
    setOrder(next);
    await reorderAsync(next);
  };

  const handleDragEnd = ({ active, over }: DragEndEvent) => {
    if (!over || active.id === over.id) return;
    void move(order.indexOf(String(active.id)), order.indexOf(String(over.id)));
  };

  const tourLines = items.filter((i) => i.tourVariantId);
  const editedCountByItem = useMemo(() => {
    const map = new Map<string, number>();
    for (const d of serverDays)
      if (d.bookingItemId && d.isEdited)
        map.set(d.bookingItemId, (map.get(d.bookingItemId) ?? 0) + 1);
    return map;
  }, [serverDays]);

  const costLabels = useMemo(() => {
    const map = new Map<string, string>();
    for (const d of serverDays)
      for (const c of d.costs)
        map.set(
          c.id,
          `Día ${Number(d.dayNumber)} · ${c.serviceName ?? "Servicio"}${
            c.supplierName ? ` · ${c.supplierName}` : ""
          }`,
        );
    return map;
  }, [serverDays]);
  // Sin nada que pedir (todo comprado, gratis o sin proveedor) el botón no aparece.
  const hasEligibleCosts = serverDays.some((d) =>
    d.costs.some(
      (c) =>
        Boolean(c.supplierId) &&
        c.billingUnit !== "FREE" &&
        !stateByCostId.has(c.id),
    ),
  );

  if (query.isLoading) return <Skeleton className="h-48 rounded-xl" />;

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <div>
          <h3 className="font-heading text-2xl font-semibold">
            Recorrido del paquete
          </h3>
          <p className="text-sm text-muted-foreground">
            Copiado de los tours cotizados; edítalo a gusto sin tocar la
            plantilla.
            {canEdit ? " Arrastra para reordenar." : ""}
          </p>
        </div>
        <div className="flex items-center gap-3">
          <span className="font-mono text-xs text-muted-foreground tabular-nums">
            {days.length} día{days.length === 1 ? "" : "s"}
          </span>
          {canViewPurchases && purchasesError ? (
            <span className="text-xs text-muted-foreground">
              No se pudo cargar el estado de compras.
            </span>
          ) : null}
          {canGeneratePurchases && purchases.canView && hasEligibleCosts ? (
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={isGenerating}
              onClick={() => void generateAll()}
              title="Pedir a cada proveedor los costos del itinerario que todavía no tienen orden"
            >
              <ShoppingCartIcon className="size-3.5" />
              {isGenerating ? "Generando…" : "Generar compras"}
            </Button>
          ) : null}
        </div>
      </div>

      {canEdit && tourLines.length > 0 ? (
        <div className="flex flex-wrap gap-2">
          {tourLines.map((line) => {
            const edited = editedCountByItem.get(line.id) ?? 0;
            return (
              <Button
                key={line.id}
                type="button"
                variant="outline"
                size="sm"
                disabled={isResetting}
                onClick={() => setToReset(line)}
                title={`Volver a copiar los días de ${line.tourName} desde su plantilla`}
              >
                <RotateCcwIcon className="size-3.5" />
                Volver a la plantilla · {line.tourName}
                {edited > 0 ? (
                  <Badge variant="warning" className="ml-1">
                    {edited} editado{edited === 1 ? "" : "s"}
                  </Badge>
                ) : null}
              </Button>
            );
          })}
        </div>
      ) : null}

      {days.length === 0 && !creating ? (
        <div className="rounded-xl border border-dashed border-border/70 p-8 text-center text-sm text-muted-foreground">
          Todavía no hay días. Agrega un tour al paquete o crea un día a mano.
        </div>
      ) : null}

      <DndContext
        sensors={sensors}
        collisionDetection={closestCenter}
        modifiers={[restrictToVerticalAxis]}
        onDragEnd={handleDragEnd}
      >
        <SortableContext items={order} strategy={verticalListSortingStrategy}>
          <ol>
            {days.map((day, index) => (
              <DayRow
                key={day.id}
                bookingId={bookingId}
                day={day}
                purchases={purchases}
                position={index + 1}
                isLast={index === days.length - 1 && !creating}
                canEdit={canEdit && !isReordering}
                onMoveUp={
                  index > 0 ? () => void move(index, index - 1) : undefined
                }
                onMoveDown={
                  index < days.length - 1
                    ? () => void move(index, index + 1)
                    : undefined
                }
                isEditing={editingId === day.id}
                isUpdating={isUpdating}
                onEdit={() => {
                  setCreating(false);
                  setEditingId(day.id);
                }}
                onCancelEdit={() => setEditingId(null)}
                onSave={async (values) => {
                  await updateAsync(day.id, {
                    title: values.title,
                    description: values.description || null,
                  });
                  setEditingId(null);
                }}
                onDelete={() => setToDelete(day)}
              />
            ))}
          </ol>
        </SortableContext>
      </DndContext>

      {creating ? (
        <div className="grid grid-cols-[2.75rem_1.25rem_minmax(0,1fr)] gap-x-2 sm:grid-cols-[3.5rem_1.5rem_minmax(0,1fr)] sm:gap-x-3">
          <div />
          <div />
          <BookingItineraryDayEditor
            heading="Nuevo día"
            dayNumber={days.length + 1}
            isPending={isCreating}
            submitLabel="Agregar día"
            onSubmit={async (values) => {
              await createAsync({
                title: values.title,
                description: values.description || null,
              });
              setCreating(false);
            }}
            onCancel={() => setCreating(false)}
          />
        </div>
      ) : canEdit ? (
        <Button
          type="button"
          variant="outline"
          onClick={() => {
            setEditingId(null);
            setCreating(true);
          }}
        >
          <PlusIcon className="size-4" />
          Agregar un día
        </Button>
      ) : null}

      <ConfirmDialog
        open={toDelete !== null}
        onOpenChange={(open) => {
          if (!open) setToDelete(null);
        }}
        title="¿Eliminar este día?"
        description={
          toDelete
            ? `Se quita el día ${toDelete.dayNumber} «${toDelete.title}» con sus costos y se renumeran los demás.`
            : ""
        }
        confirmLabel="Eliminar día"
        cancelLabel="Volver"
        destructive
        onConfirm={() => {
          const target = toDelete;
          setToDelete(null);
          if (target) fireAndForget(deleteAsync(target.id));
        }}
      />

      <ConfirmDialog
        open={toReset !== null}
        onOpenChange={(open) => {
          if (!open) setToReset(null);
        }}
        title="¿Volver a la plantilla del tour?"
        description={
          toReset
            ? `Se borran los días de «${toReset.tourName}» en este paquete${
                (editedCountByItem.get(toReset.id) ?? 0) > 0
                  ? ` (incluidos ${editedCountByItem.get(toReset.id)} editado${
                      editedCountByItem.get(toReset.id) === 1 ? "" : "s"
                    })`
                  : ""
              } y se copian de nuevo desde el tour, al final del recorrido.`
            : ""
        }
        confirmLabel="Volver a la plantilla"
        cancelLabel="Conservar"
        destructive
        isPending={isResetting}
        onConfirm={() => {
          const target = toReset;
          setToReset(null);
          if (target) fireAndForget(resetAsync(target.id));
        }}
      />

      <PurchaseGenerationSummaryDialog
        result={generation}
        costLabels={costLabels}
        onClose={() => setGeneration(null)}
      />
    </section>
  );
}

function DayRow({
  bookingId,
  day,
  purchases,
  position,
  isLast,
  canEdit,
  onMoveUp,
  onMoveDown,
  isEditing,
  isUpdating,
  onEdit,
  onCancelEdit,
  onSave,
  onDelete,
}: {
  bookingId: string;
  day: BookingItineraryResponse;
  purchases: DayPurchases;
  position: number;
  isLast: boolean;
  canEdit: boolean;
  onMoveUp?: () => void;
  onMoveDown?: () => void;
  isEditing: boolean;
  isUpdating: boolean;
  onEdit: () => void;
  onCancelEdit: () => void;
  onSave: (values: { title: string; description?: string }) => Promise<void>;
  onDelete: () => void;
}) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: day.id, disabled: !canEdit || isEditing });

  return (
    <li
      ref={setNodeRef}
      style={{ transform: CSS.Transform.toString(transform), transition }}
      className={cn(
        "grid grid-cols-[2.75rem_1.25rem_minmax(0,1fr)] gap-x-2 pb-5 sm:grid-cols-[3.5rem_1.5rem_minmax(0,1fr)] sm:gap-x-3 sm:pb-6",
        isDragging && "z-10 opacity-80",
      )}
    >
      <div className="text-right">
        <span className="block text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
          Día
        </span>
        <span className="block font-heading text-3xl leading-none font-semibold tabular-nums sm:text-4xl">
          {String(position).padStart(2, "0")}
        </span>
      </div>

      <div className="relative flex justify-center">
        <MapPinIcon
          aria-hidden
          className="relative z-10 mt-2.5 size-5 shrink-0 text-primary"
          fill="currentColor"
          strokeWidth={1.5}
        />
        {isLast ? null : (
          <span
            aria-hidden
            className="absolute top-7 -bottom-5 w-px bg-primary/50 sm:-bottom-6"
          />
        )}
      </div>

      {isEditing ? (
        <BookingItineraryDayEditor
          heading={`Editando el día ${String(position).padStart(2, "0")}`}
          dayNumber={position}
          defaultValues={{
            title: day.title,
            description: day.description ?? "",
          }}
          isPending={isUpdating}
          submitLabel="Guardar cambios"
          onSubmit={onSave}
          onCancel={onCancelEdit}
        />
      ) : (
        <article className="group relative min-w-0 rounded-xl border border-brand-border bg-card px-3 py-3 shadow-xs sm:px-4">
          <div className="flex items-start justify-between gap-2 sm:gap-3">
            {canEdit ? (
              <div className="-ml-1 flex shrink-0 flex-col items-center">
                <button
                  type="button"
                  aria-label={`Arrastrar el día ${position}`}
                  className="mt-1 cursor-grab touch-none rounded p-0.5 text-muted-foreground/60 hover:text-foreground active:cursor-grabbing"
                  {...attributes}
                  {...listeners}
                >
                  <GripVerticalIcon className="size-4" />
                </button>
                {/* Alternativa sin arrastre (teclado, táctil torpe). */}
                <button
                  type="button"
                  aria-label={`Subir el día ${position}`}
                  disabled={!onMoveUp}
                  onClick={onMoveUp}
                  className="rounded p-0.5 text-muted-foreground/60 hover:text-foreground disabled:invisible"
                >
                  <ChevronUpIcon className="size-3.5" />
                </button>
                <button
                  type="button"
                  aria-label={`Bajar el día ${position}`}
                  disabled={!onMoveDown}
                  onClick={onMoveDown}
                  className="rounded p-0.5 text-muted-foreground/60 hover:text-foreground disabled:invisible"
                >
                  <ChevronDownIcon className="size-3.5" />
                </button>
              </div>
            ) : null}
            <div className="min-w-0 flex-1">
              <div className="flex flex-wrap items-center gap-2">
                <h4 className="font-heading text-lg font-semibold leading-snug">
                  {day.title}
                </h4>
                {day.tourName ? (
                  <Badge variant="outline" className="font-normal">
                    {day.tourName}
                  </Badge>
                ) : (
                  <Badge variant="secondary" className="font-normal">
                    Agregado a mano
                  </Badge>
                )}
                {day.isEdited && day.tourName ? (
                  <Badge variant="warning" className="font-normal">
                    Editado
                  </Badge>
                ) : null}
                {day.missingTranslations.length > 0 ? (
                  <Badge variant="warning" className="font-normal">
                    Sin traducir ({day.missingTranslations.length})
                  </Badge>
                ) : null}
              </div>
              {day.description ? (
                <RichTextRenderer value={day.description} />
              ) : (
                <p className="mt-1 text-xs text-muted-foreground/70 italic">
                  Sin relato.
                </p>
              )}
              <DayCosts
                bookingId={bookingId}
                day={day}
                canEdit={canEdit}
                purchases={purchases}
              />
            </div>
            {canEdit ? (
              <div className="flex shrink-0 items-center gap-0.5 opacity-60 transition-opacity group-hover:opacity-100 focus-within:opacity-100">
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  aria-label={`Editar el día ${position}`}
                  onClick={onEdit}
                >
                  <PencilIcon />
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  aria-label={`Eliminar el día ${position}`}
                  onClick={onDelete}
                >
                  <Trash2Icon />
                </Button>
              </div>
            ) : null}
          </div>
        </article>
      )}
    </li>
  );
}

/** Los costos del día: la parte del presupuesto operativo que se puede ajustar por venta. */
function DayCosts({
  bookingId,
  day,
  canEdit,
  purchases,
}: {
  bookingId: string;
  day: BookingItineraryResponse;
  canEdit: boolean;
  purchases: DayPurchases;
}) {
  const costs = useBookingItineraryCosts(bookingId);
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<BookingItineraryCostResponse | null>(
    null,
  );

  return (
    <div className="mt-3 rounded-lg border border-dashed border-border/70 px-3 py-2">
      <div className="flex items-center justify-between gap-2">
        <span className="text-[10px] font-medium tracking-wide text-muted-foreground uppercase">
          Costos del día · {day.costs.length}
        </span>
        {canEdit ? (
          <Button
            type="button"
            variant="ghost"
            size="xs"
            onClick={() => {
              setEditing(null);
              setDialogOpen(true);
            }}
          >
            <PlusIcon className="size-3.5" />
            Agregar costo
          </Button>
        ) : null}
      </div>
      {day.costs.length > 0 ? (
        <ul className="mt-1 divide-y divide-border/60">
          {day.costs.map((cost) => {
            const isFree = cost.billingUnit === "FREE";
            const serviceName = cost.serviceName ?? "Servicio";
            const canGenerateCost =
              purchases.canGenerate &&
              purchases.canView &&
              !purchases.stateByCostId.has(cost.id) &&
              !isFree &&
              Boolean(cost.supplierId);
            const hasActions = canGenerateCost || canEdit;

            return (
              <li key={cost.id} className="space-y-1.5 py-2 text-sm">
                <div className="flex flex-wrap items-center justify-between gap-x-3 gap-y-1">
                  <span className="min-w-0 flex-1 basis-40 font-medium">
                    {serviceName}
                  </span>
                  <div className="ml-auto flex max-w-full flex-wrap items-center justify-end gap-2">
                    <span className="shrink-0 font-mono text-sm font-medium tabular-nums">
                      {isFree
                        ? "—"
                        : `${Number(cost.lineTotal ?? 0).toFixed(2)} ${cost.currencyCode ?? ""}`}
                    </span>
                    {purchases.canView ? (
                      <CostPurchaseBadge
                        state={purchases.stateByCostId.get(cost.id)}
                        hasSupplier={Boolean(cost.supplierId)}
                        isFree={isFree}
                      />
                    ) : null}
                    {hasActions ? (
                      <DropdownMenu>
                        <DropdownMenuTrigger
                          onClick={(event) => event.stopPropagation()}
                          render={
                            <Button
                              type="button"
                              variant="ghost"
                              size="icon-sm"
                              aria-label={`Acciones del costo ${serviceName}`}
                            />
                          }
                        >
                          <MoreHorizontalIcon />
                        </DropdownMenuTrigger>
                        <DropdownMenuContent
                          align="end"
                          className="w-44"
                          onClick={(event) => event.stopPropagation()}
                        >
                          {canGenerateCost ? (
                            <DropdownMenuItem
                              aria-label={`Generar compra · ${cost.serviceName ?? "costo"}`}
                              disabled={purchases.isGenerating}
                              onClick={() => purchases.onGenerateCost(cost.id)}
                            >
                              <ShoppingCartIcon />
                              Generar compra
                            </DropdownMenuItem>
                          ) : null}
                          {canEdit ? (
                            <DropdownMenuItem
                              onClick={() => {
                                setEditing(cost);
                                setDialogOpen(true);
                              }}
                            >
                              <PencilIcon />
                              Editar
                            </DropdownMenuItem>
                          ) : null}
                          {canEdit ? (
                            <DropdownMenuItem
                              variant="destructive"
                              onClick={() =>
                                fireAndForget(
                                  costs.deleteAsync(day.id, cost.id),
                                )
                              }
                            >
                              <Trash2Icon />
                              Eliminar
                            </DropdownMenuItem>
                          ) : null}
                        </DropdownMenuContent>
                      </DropdownMenu>
                    ) : null}
                  </div>
                </div>
                <div className="flex flex-wrap items-center gap-x-1.5 gap-y-1 text-xs text-muted-foreground">
                  {cost.supplierName ? (
                    <>
                      <span>{cost.supplierName}</span>
                      <span aria-hidden="true">·</span>
                    </>
                  ) : null}
                  <span>
                    {CHARGE_TYPE_LABELS[cost.billingUnit] ?? cost.billingUnit}
                  </span>
                  {!isFree ? (
                    <>
                      <span aria-hidden="true">·</span>
                      <span className="font-mono tabular-nums">
                        {Number(cost.quantity ?? 1)} ×{" "}
                        {Number(cost.unitPrice ?? 0).toFixed(2)}
                      </span>
                      {cost.perPaxShare != null ? (
                        <>
                          <span aria-hidden="true">·</span>
                          <span>
                            {Number(cost.perPaxShare).toFixed(2)} por pax
                            {cost.paxBasis ? ` (÷${cost.paxBasis})` : ""}
                          </span>
                        </>
                      ) : null}
                    </>
                  ) : null}
                </div>
              </li>
            );
          })}
        </ul>
      ) : null}

      <ItineraryCostDialog
        itineraryId={day.sourceItineraryId ?? ""}
        open={dialogOpen}
        onOpenChange={setDialogOpen}
        costToEdit={editing}
        onSubmit={async (values, current) => {
          if (current) {
            await costs.updateAsync(
              day.id,
              current.id,
              toUpdateItineraryCostBody(values),
            );
          } else {
            await costs.createAsync(day.id, toCreateItineraryCostBody(values));
          }
        }}
      />
    </div>
  );
}
