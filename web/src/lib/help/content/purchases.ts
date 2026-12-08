import { defineGuides, defineTabsHelp } from "../define";

export const PAYABLES_TABS_HELP = defineTabsHelp({
  payables: {
    summary:
      "Órdenes de compra enviadas o confirmadas que todavía mantienen saldo pendiente con el proveedor.",
    steps: [
      "Filtra por proveedor, moneda o fecha de vencimiento.",
      "Haz clic en el código de cualquier orden para registrar un pago y adjuntar su comprobante.",
    ],
    tip: "Las órdenes vencidas aparecen marcadas en rojo junto a su fecha límite.",
  },
  orders: {
    summary:
      "Listado completo de todas las órdenes de compra a proveedores, incluidas las que siguen en Borrador, pagadas al 100% o anuladas.",
    steps: [
      "Filtra por proveedor o estado para localizar borradores pendientes de enviar o confirmar.",
      "Haz clic en la orden para editar líneas, enviarla o confirmarla.",
    ],
  },
});

export const purchasesGuides = defineGuides({
  "purchase-orders.detail": {
    module: "Compras",
    title: "Orden de Compra a Proveedor",
    summary:
      "Lo que se le compra a un proveedor para una reserva, en una sola moneda: líneas por día del itinerario, estado de la orden y pagos hechos.",
    steps: [
      "Mientras está en Borrador, ajusta las líneas (cantidad, precio) y las notas para el proveedor; luego usa 'Enviar'.",
      "Cuando el proveedor responda, usa 'Confirmar' y anota su código de confirmación.",
      "Con la orden enviada o confirmada, registra cada pago al proveedor y adjunta su voucher; el saldo y el estado de pago se actualizan solos.",
      "Si la compra no va, usa 'Anular' indicando el motivo.",
    ],
    rules: [
      "Las órdenes nacen desde la pestaña Itinerario de una reserva Confirmada, una por proveedor y moneda.",
      "Un pago no puede superar el saldo; para corregirlo, anula el pago con su motivo.",
      "Si la reserva se cancela, la orden avisa que hay que anularla con el proveedor; si se anula con pagos hechos, avisa que el proveedor tiene que devolverlos.",
    ],
  },
  "payables.list": {
    module: "Cuentas por Pagar",
    title: "Cuentas por Pagar a Proveedores",
    summary:
      "Todas las órdenes de compra enviadas o confirmadas que todavía tienen saldo con el proveedor, con el total adeudado por moneda.",
    steps: [
      "Filtra por proveedor, moneda o fecha de vencimiento para ver qué toca pagar.",
      "Revisa las órdenes vencidas, marcadas en rojo junto a su fecha.",
      "Haz clic en el código de una orden para abrirla y registrar el pago.",
    ],
    rules: [
      "Las órdenes en Borrador o anuladas no figuran: todavía no son deuda o ya no lo son.",
    ],
  },
});
