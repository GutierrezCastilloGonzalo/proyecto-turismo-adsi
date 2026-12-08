using Auth.Application.Dtos;

namespace Auth.Application.Services;

public static class PermissionsCatalog
{
    public static readonly IReadOnlyList<ResourceDefinitionDto> AllResources =
    [
        new(
            "Account",
            "Cuentas de Usuario",
            "Gestión de cuentas y credenciales de usuario del sistema",
            [
                new("ViewResource", "Ver Cuentas", "Permite listar y ver detalles de cuentas"),
                new("Create", "Crear Cuenta", "Permite dar de alta nuevos usuarios"),
                new("Update", "Editar Cuenta", "Permite modificar email, contraseña y roles"),
                new("Archive", "Activar / Desactivar", "Permite cambiar el estado de la cuenta"),
            ]
        ),
        new(
            "Role",
            "Roles y Permisos",
            "Gestión de roles y asignación de privilegios de acceso",
            [
                new("ViewResource", "Ver Roles", "Permite consultar roles y su matriz de permisos"),
                new("Create", "Crear Rol", "Permite crear nuevos roles de aplicación"),
                new("Update", "Editar Rol", "Permite modificar nombre, descripción y permisos"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar roles"),
                new("Delete", "Eliminar Rol", "Permite eliminar roles que no tengan usuarios"),
            ]
        ),
        new(
            "EmailDelivery",
            "Envíos de Correo",
            "Monitoreo, trazabilidad y reintento de correos salientes del sistema",
            [
                new(
                    "ViewResource",
                    "Ver Envíos",
                    "Permite consultar el buzón y detalle de entregas de correo"
                ),
                new(
                    "Retry",
                    "Reintentar Envío",
                    "Permite programar reintentos manuales de correos fallidos o en cola"
                ),
            ]
        ),
        new(
            "Currency",
            "Monedas",
            "Catálogo ISO 4217 de monedas oficiales (código, nombre, símbolo)",
            [
                new("ViewResource", "Ver Monedas", "Permite listar y ver detalle de monedas"),
                new("Create", "Crear Moneda", "Permite dar de alta monedas ISO 4217"),
                new("Update", "Editar Moneda", "Permite modificar nombre y símbolo"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar monedas"),
                new("Delete", "Eliminar Moneda", "Permite eliminar monedas sin dependencias"),
                new(
                    "Sync",
                    "Sincronizar catálogo ISO 4217",
                    "Permite previsualizar y aplicar la sincronización contra la fuente oficial"
                ),
            ]
        ),
        new(
            "ExchangeRate",
            "Tipos de Cambio",
            "Registro histórico y diario de tipos de cambio entre divisas",
            [
                new("ViewResource", "Ver Tipos de Cambio", "Permite listar y ver tipos de cambio"),
                new("Create", "Crear Tipo de Cambio", "Permite registrar cotizaciones de divisas"),
                new("Update", "Editar Tipo de Cambio", "Permite modificar tasas de compra y venta"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar tipos de cambio"
                ),
                new("Delete", "Eliminar Tipo de Cambio", "Permite eliminar tipos de cambio"),
                new(
                    "Sync",
                    "Sincronizar tipo de cambio (BCRP)",
                    "Permite previsualizar y aplicar la sincronización de USD/PEN contra el BCRP"
                ),
            ]
        ),
        new(
            "Language",
            "Idiomas",
            "Catálogo de idiomas del sistema (ISO 639-1 / BCP 47)",
            [
                new("ViewResource", "Ver Idiomas", "Permite listar y ver detalle de idiomas"),
                new("Create", "Crear Idioma", "Permite dar de alta idiomas ISO 639-1 / BCP 47"),
                new("Update", "Editar Idioma", "Permite modificar el nombre del idioma"),
                new(
                    "SetDefault",
                    "Definir Idioma por Defecto",
                    "Permite cambiar cuál es el idioma predeterminado del sistema"
                ),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar idiomas"),
                new("Delete", "Eliminar Idioma", "Permite eliminar idiomas sin dependencias"),
            ]
        ),
        new(
            "Person",
            "Personas",
            "Ficha civil compartida (natural/jurídica, direcciones y contactos)",
            [
                new("ViewResource", "Ver Personas", "Permite consultar fichas civiles"),
                new("Create", "Crear Persona", "Permite dar de alta personas"),
                new("Update", "Editar Persona", "Permite modificar identidad y contactos"),
            ]
        ),
        new(
            "SupplierCategory",
            "Categorías de proveedores",
            "Clasificación de proveedores (hotel, guía, transporte, tren, restaurante)",
            [
                new(
                    "ViewResource",
                    "Ver Categorías",
                    "Permite listar y ver detalle de categorías de proveedores"
                ),
                new("Create", "Crear Categoría", "Permite dar de alta categorías de proveedores"),
                new("Update", "Editar Categoría", "Permite modificar nombre y color"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar categorías"),
                new("Delete", "Eliminar Categoría", "Permite eliminar categorías sin dependencias"),
            ]
        ),
        new(
            "Supplier",
            "Proveedores",
            "Directorio de proveedores como rol sobre una Person (categoría comercial)",
            [
                new(
                    "ViewResource",
                    "Ver Proveedores",
                    "Permite listar y ver detalle de proveedores"
                ),
                new("Create", "Crear Proveedor", "Permite dar de alta proveedores"),
                new("Update", "Editar Proveedor", "Permite modificar ficha y categoría"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar proveedores"),
                new(
                    "Delete",
                    "Eliminar Proveedor",
                    "Permite eliminar proveedores sin dependencias"
                ),
            ]
        ),
        new(
            "SupplierService",
            "Tarifario de compra",
            "Costos netos pactados con cada proveedor por servicio del catálogo",
            [
                new(
                    "ViewResource",
                    "Ver tarifario",
                    "Permite listar las tarifas de compra de un proveedor"
                ),
                new("Create", "Crear tarifa", "Permite pactar un costo neto por servicio"),
                new("Update", "Editar tarifa", "Permite modificar costo y moneda"),
                new("Delete", "Eliminar tarifa", "Permite quitar una tarifa de compra"),
            ]
        ),
        new(
            "EntityTranslation",
            "Traducciones",
            "Gestión de las traducciones multi-idioma de los catálogos",
            [
                new(
                    "ViewResource",
                    "Ver Traducciones",
                    "Permite consultar traducciones y el catálogo de entidades traducibles"
                ),
                new(
                    "Create",
                    "Crear Traducción",
                    "Permite agregar traducciones en los idiomas de landing"
                ),
                new("Update", "Editar Traducción", "Permite modificar el texto de una traducción"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar una traducción"
                ),
                new(
                    "Delete",
                    "Eliminar Traducción",
                    "Permite eliminar traducciones definitivamente"
                ),
            ]
        ),
        new(
            "Tour",
            "Tours",
            "Paquetes turísticos: duración en días/noches y estado. El nombre y la descripción se editan en la ficha y viven en las traducciones",
            [
                new("ViewResource", "Ver Tours", "Permite listar y ver detalle de tours"),
                new("Create", "Crear Tour", "Permite dar de alta paquetes turísticos"),
                new("Update", "Editar Tour", "Permite modificar duración, nombre y descripción"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar tours"),
                new("Delete", "Eliminar Tour", "Permite eliminar tours sin dependencias"),
            ]
        ),
        new(
            "Service",
            "Servicios",
            "Servicios atómicos reutilizables (entradas, guiados, traslados, alimentación). El nombre se edita en la ficha y vive en las traducciones",
            [
                new("ViewResource", "Ver Servicios", "Permite listar y ver detalle de servicios"),
                new("Create", "Crear Servicio", "Permite dar de alta servicios"),
                new("Update", "Editar Servicio", "Permite modificar el nombre del servicio"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar servicios"),
                new("Delete", "Eliminar Servicio", "Permite eliminar servicios sin dependencias"),
            ]
        ),
        new(
            "Recommendation",
            "Recomendaciones",
            "Recomendaciones maestras para los tours. El nombre se edita en la ficha y vive en las traducciones",
            [
                new(
                    "ViewResource",
                    "Ver Recomendaciones",
                    "Permite listar y ver detalle de recomendaciones"
                ),
                new("Create", "Crear Recomendación", "Permite dar de alta recomendaciones"),
                new("Update", "Editar Recomendación", "Permite modificar el nombre"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar recomendaciones"
                ),
                new(
                    "Delete",
                    "Eliminar Recomendación",
                    "Permite eliminar recomendaciones sin dependencias"
                ),
            ]
        ),
        new(
            "TourCategory",
            "Categorías de tour",
            "Categorías maestras para clasificar tours (Trekking, Cultural, Aventura, etc). El nombre se edita en la ficha y vive en las traducciones",
            [
                new(
                    "ViewResource",
                    "Ver Categorías",
                    "Permite listar y ver detalle de categorías de tour"
                ),
                new("Create", "Crear Categoría", "Permite dar de alta categorías de tour"),
                new("Update", "Editar Categoría", "Permite modificar el nombre"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar categorías de tour"
                ),
                new(
                    "Delete",
                    "Eliminar Categoría",
                    "Permite eliminar categorías de tour sin dependencias"
                ),
            ]
        ),
        new(
            "Destination",
            "Destinos",
            "Destinos maestros para clasificar tours por lugar (Cusco, Valle Sagrado, Arequipa, etc). El nombre se edita en la ficha y vive en las traducciones",
            [
                new("ViewResource", "Ver Destinos", "Permite listar y ver detalle de destinos"),
                new("Create", "Crear Destino", "Permite dar de alta destinos"),
                new("Update", "Editar Destino", "Permite modificar el nombre"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar destinos"),
                new("Delete", "Eliminar Destino", "Permite eliminar destinos sin dependencias"),
            ]
        ),
        new(
            "Tag",
            "Tags",
            "Etiquetas libres para clasificar tours (apto niños, romántico, fotografía, etc). El admin puede crear nuevas al vuelo. El nombre se edita en la ficha y vive en las traducciones",
            [
                new("ViewResource", "Ver Tags", "Permite listar y ver detalle de tags"),
                new("Create", "Crear Tag", "Permite dar de alta tags"),
                new("Update", "Editar Tag", "Permite modificar el nombre"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar tags"),
                new("Delete", "Eliminar Tag", "Permite eliminar tags sin dependencias"),
            ]
        ),
        new(
            "Customer",
            "Clientes",
            "Directorio de clientes (agencia o quien paga). Rol 1:1 sobre People más idioma de cotización",
            [
                new("ViewResource", "Ver Clientes", "Permite listar y ver detalle de clientes"),
                new("Create", "Crear Cliente", "Permite dar de alta clientes"),
                new("Update", "Editar Cliente", "Permite modificar ficha e idioma"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar clientes"),
                new("Delete", "Eliminar Cliente", "Permite eliminar clientes sin dependencias"),
            ]
        ),
        new(
            "Seller",
            "Asesores",
            "Asesores comerciales: persona natural y, opcionalmente, cuenta del panel",
            [
                new("ViewResource", "Ver Asesores", "Permite listar y ver detalle de asesores"),
                new("Create", "Crear Asesor", "Permite dar de alta asesores"),
                new("Update", "Editar Asesor", "Permite modificar ficha y vínculo de cuenta"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar asesores"),
                new("Delete", "Eliminar Asesor", "Permite eliminar asesores sin dependencias"),
            ]
        ),
        new(
            "Booking",
            "Reservas",
            "Cotizaciones y reservas de tours: tour, cliente, vendedor, idioma, fecha y moneda",
            [
                new("ViewResource", "Ver Reservas", "Permite listar y ver detalle de reservas"),
                new("Create", "Crear Reserva", "Permite abrir una nueva cotización"),
                new(
                    "Update",
                    "Editar Reserva",
                    "Permite modificar la cabecera mientras esté en Cotización"
                ),
                new(
                    "ChangeStatus",
                    "Confirmar / Cancelar",
                    "Permite confirmar una cotización o cancelar una reserva"
                ),
                new(
                    "ReverseStatus",
                    "Revertir / Revivir",
                    "Permite revertir una confirmación o revivir una cancelada (con motivo)"
                ),
            ]
        ),
        new(
            "ReversalReason",
            "Motivos de reversión",
            "Catálogo de motivos para revertir o revivir reservas",
            [
                new("ViewResource", "Ver Motivos", "Permite ver los motivos de reversión"),
                new("Create", "Crear Motivo", "Permite crear un motivo de reversión"),
                new("Update", "Editar Motivo", "Permite renombrar un motivo de reversión"),
                new("Archive", "Archivar Motivo", "Permite archivar o reactivar un motivo"),
            ]
        ),
        new(
            "BookingItem",
            "Líneas de Reserva",
            "Tarifas y extras elegidos dentro de una reserva",
            [
                new("ViewResource", "Ver Líneas", "Permite ver las líneas de una reserva"),
                new("Create", "Agregar Línea", "Permite agregar tarifas o extras a la reserva"),
                new("Update", "Editar Línea", "Permite modificar la cantidad de una línea"),
                new("Delete", "Quitar Línea", "Permite quitar una línea de la reserva"),
            ]
        ),
        new(
            "VariantAttribute",
            "Ejes de variación",
            "Catálogo global de ejes y valores con los que varían los tours (modalidad, tipo de pasajero, nacionalidad, acomodación)",
            [
                new(
                    "ViewResource",
                    "Ver ejes",
                    "Permite listar los ejes de variación y sus valores"
                ),
                new("Create", "Crear eje o valor", "Permite dar de alta ejes y sus valores"),
                new("Update", "Editar eje o valor", "Permite renombrar y reordenar ejes y valores"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar ejes y valores"
                ),
            ]
        ),
        new(
            "TourTariff",
            "Tarifario por variantes",
            "Precio base por pasajero de un tour, los ejes por los que varía, sus variantes y los tramos por volumen",
            [
                new(
                    "ViewResource",
                    "Ver tarifario",
                    "Permite ver el precio base, las variantes y los tramos de un tour"
                ),
                new(
                    "Create",
                    "Configurar tarifario",
                    "Permite fijar el precio base, agregar ejes al tour, habilitar valores, crear variantes y tramos"
                ),
                new(
                    "Update",
                    "Editar tarifario",
                    "Permite modificar precio base, extras por valor y tramos"
                ),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar ejes del tour, valores habilitados y tramos"
                ),
            ]
        ),
        new(
            "PaymentHolder",
            "Titulares de pago",
            "Quién responde por el pago de una reserva y por cuánto",
            [
                new(
                    "ViewResource",
                    "Ver titulares de pago",
                    "Permite ver quién responde por el pago de una reserva"
                ),
                new("Create", "Crear titular", "Permite dar de alta un titular de pago"),
                new("Update", "Editar titular", "Permite cambiar el nombre y el monto asignado"),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar titulares"),
            ]
        ),
        new(
            "Payment",
            "Abonos",
            "Pagos y devoluciones registrados contra un titular de pago",
            [
                new("ViewResource", "Ver abonos", "Permite ver los abonos de una reserva"),
                new("Create", "Registrar abono", "Permite registrar un abono recibido"),
                new(
                    "Update",
                    "Editar abono",
                    "Permite corregir un abono mientras sigue en verificación"
                ),
                new(
                    "ChangeStatus",
                    "Aprobar o rechazar abono",
                    "Permite dar por bueno un abono contra el banco. Va aparte de registrarlo: quien cobra no debería validar su propio cobro"
                ),
                new(
                    "Refund",
                    "Registrar devolución",
                    "Permite devolver total o parcialmente un abono ya aprobado"
                ),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar abonos"),
            ]
        ),
        new(
            "PurchaseOrder",
            "Órdenes de compra",
            "Pedidos a proveedores generados desde los costos del itinerario de una reserva",
            [
                new(
                    "ViewResource",
                    "Ver órdenes de compra",
                    "Permite ver las órdenes de compra de una reserva y su saldo"
                ),
                new(
                    "Create",
                    "Generar órdenes de compra",
                    "Permite generar órdenes desde los costos del itinerario"
                ),
                new(
                    "Update",
                    "Editar borrador",
                    "Permite ajustar líneas de un borrador, notas y vencimiento"
                ),
                new(
                    "ChangeStatus",
                    "Enviar o confirmar orden",
                    "Permite marcar una orden como enviada o confirmada por el proveedor"
                ),
                new("Cancel", "Anular orden", "Permite anular una orden de compra con motivo"),
            ]
        ),
        new(
            "SupplierPayment",
            "Pagos a proveedores",
            "Pagos registrados contra una orden de compra",
            [
                new(
                    "ViewResource",
                    "Ver pagos a proveedores",
                    "Permite ver los pagos y las cuentas por pagar"
                ),
                new("Create", "Registrar pago", "Permite registrar un pago a un proveedor"),
                new(
                    "Void",
                    "Anular pago",
                    "Permite anular un pago mal registrado. Mueve el saldo de la cuenta por pagar"
                ),
            ]
        ),
        new(
            "Passenger",
            "Pasajeros",
            "Quién viaja en cada línea de la reserva",
            [
                new(
                    "ViewResource",
                    "Ver pasajeros",
                    "Permite ver quiénes viajan y qué datos faltan para el manifiesto"
                ),
                new("Create", "Agregar pasajero", "Permite nominar a alguien en una línea vendida"),
                new(
                    "Update",
                    "Editar datos del pasajero",
                    "Permite completar documento, logística y mover al pasajero de línea"
                ),
                new("Archive", "Activar / Desactivar", "Permite archivar o reactivar pasajeros"),
            ]
        ),
        new(
            "PassengerDocument",
            "Documentos de pasajero",
            "Pasaporte, DNI y demás documentos de viaje de un pasajero, con archivo en R2",
            [
                new("ViewResource", "Ver documentos", "Permite ver los documentos de un pasajero"),
                new(
                    "Upload",
                    "Subir documento",
                    "Permite subir un documento de viaje y editar sus datos"
                ),
                new("Delete", "Eliminar documento", "Permite eliminar un documento de viaje"),
            ]
        ),
        new(
            "ItineraryCost",
            "Costos de itinerario",
            "Costos netos pactados por servicio dentro de un día de itinerario",
            [
                new(
                    "ViewResource",
                    "Ver costos de itinerario",
                    "Permite listar y ver costos de itinerario"
                ),
                new("Create", "Crear costo", "Permite dar de alta un costo de itinerario"),
                new("Update", "Editar costo", "Permite modificar un costo de itinerario"),
                new(
                    "Archive",
                    "Activar / Desactivar",
                    "Permite archivar o reactivar costos de itinerario"
                ),
                new("Delete", "Eliminar costo", "Permite eliminar costos de itinerario"),
            ]
        ),
        new(
            "Incident",
            "Incidencias",
            "Imprevistos, quejas o problemas logísticos durante la operación y su sobrecosto",
            [
                new("ViewResource", "Ver incidencias", "Permite ver el Monitor de Incidencias"),
                new(
                    "Create",
                    "Reportar incidencia",
                    "Permite reportar un imprevisto desde una reserva o una salida"
                ),
                new(
                    "ChangeStatus",
                    "Cambiar estado",
                    "Permite avanzar el estado de una incidencia y registrar la acción tomada"
                ),
            ]
        ),
        new(
            "Mailbox",
            "Buzón de correo",
            "Buzón de correo Gmail que cada asesor conecta con su propia contraseña de aplicación, para chatear con clientes por correo real",
            [
                new(
                    "ManageOwn",
                    "Usar buzón propio",
                    "Permite conectar, usar y desconectar el propio buzón de correo"
                ),
            ]
        ),
        new(
            "Assistant",
            "Asistente",
            "Asistente conversacional con acceso de solo lectura a la app",
            [
                new(
                    "UseChat",
                    "Usar el asistente",
                    "Permite conversar con el asistente y consultar datos de solo lectura"
                ),
            ]
        ),
    ];
}
