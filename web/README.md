# Admin Tourism Hub

Panel de administración central para el ecosistema **Tourism Hub**, diseñado bajo una arquitectura de interfaz tipo suite de aplicaciones para la gestión integral de operaciones turísticas (catálogo de tours, servicios, proveedores, tarifarios, clientes, usuarios y preferencias del sistema).

> **Aviso:** esta descripción fue generada con IA a partir del estado actual del sistema y puede contener errores u omisiones. Ante cualquier duda, validar contra el sistema en funcionamiento.

## Entornos y Despliegue

- **Staging (Frontend):** https://staging.example.com/login

## Qué tiene el sistema

### Reservas (el corazón)
- **Nueva cotización:** se crea con cliente (existente o nuevo en el momento), cantidad de pasajeros, moneda, idioma y fecha tentativa en calendario. El vendedor queda fijado automáticamente.
- **Líneas de venta:** a cada reserva se le agregan tours (eligiendo modalidad, tipo de pasajero y opciones) o extras. El sistema avisa si una línea excede los pasajeros de la cabecera y muestra de dónde sale cada precio.
- **Itinerario del paquete:** días copiados del tour, reordenables y editables sin tocar el tour original, con sus costos operativos por día.
- **Confirmar / cancelar / revertir / revivir:** la cotización se confirma (congela la edición y genera las tareas de compra), se puede cancelar, revertir a borrador o revivir una cancelada, siempre con motivo registrado en el historial.
- **Cobranzas:** cuenta por cobrar que se abre sola, titulares de pago, registro de abonos en cualquier moneda, aprobación con comprobante, devoluciones y estado de saldo.
- **Pasajeros:** nómina por línea vendida con control de cupo, documentos adjuntos y completitud de datos.
- **Liquidación:** comparativo de costo estimado vs real por reserva.

### Tours y catálogos
- **Tours:** ficha completa (datos, itinerario día por día, galería, servicios incluidos o no, recomendaciones, tarifario por variantes y costeo). Incluye tours multidestino listos para vender (ej. Cusco – Puno – Arequipa 11D/10N).
- **Servicios, recomendaciones, idiomas, monedas y tipos de cambio:** catálogos administrables con traducciones.

### Proveedores y operación
- **Proveedores:** directorio por categorías (hoteles, transportes, guías, restaurantes) con datos de contacto y facturación.
- **Salidas:** grupos con fecha, cupo, guía y transporte; manifiesto de pasajeros con asistencia.
- **Central de reservas:** tablero kanban de lo que falta comprar, confirmar y entregar por reserva.
- **Incidentes:** registro de lo ocurrido en ruta con costos y responsables.

### Equipo y seguridad
- **Usuarios, roles y permisos:** accesos por perfiles (ej. Asesor: vende y cobra sin administrar catálogos).
- **Clientes y asesores:** fichas vinculadas a personas, con búsqueda y autocompletado de documentos.

## Cómo probarlo (recorrido sugerido)

1. Entrar como asesor e ir a **Reservas → Nueva cotización**: crear una con cliente nuevo, 4 pasajeros y fecha tentativa.
2. Agregar una línea de tour (probar con más pasajeros que la cabecera para ver el aviso) y un extra.
3. Revisar el **Itinerario** (reordenar un día), **Pasajeros** (cargar 2 con documento) y **Cobranzas** (registrar un abono y aprobarlo con comprobante).
4. **Confirmar** la cotización y verificar que aparecen tareas en la **Central de reservas**; avanzar una a Confirmado.
5. Crear una **Salida**, asignar pasajeros y marcar asistencia.
6. Probar **Revertir** la reserva (pide motivo y código) y comprobar que vuelve a borrador con historial.
7. Recorrer **Tours** (ficha de un 11D con costeo y tarifario), **Proveedores**, **Idiomas** y **Usuarios/Roles**.

## Documentación del Proyecto

Toda la especificación técnica, decisiones de arquitectura, convenciones de desarrollo y flujos operacionales están documentados en los siguientes recursos:

- **[AGENTS.md](AGENTS.md)** — Fuente de Verdad Principal (SSOT) del frontend: stack tecnológico, patrones de interfaz, estado global y reglas de desarrollo.
- **[docs/architecture.md](docs/architecture.md)** — Estructura de rutas del dashboard, arquitectura de componentes y sistema de internacionalización (i18n).
- **[docs/navigation.md](docs/navigation.md)** — Especificación del Lanzador de Aplicaciones (Launcher) y Dock Flotante (AppDock).
- **[docs/auth-and-security.md](docs/auth-and-security.md)** — Modelo de autenticación, proxy en Edge, cookies HttpOnly y control de acceso.
- **[.claude/skills/](.claude/skills/)** — Recetas e instrucciones estandarizadas para el desarrollo de módulos, formularios, tablas y vistas.
