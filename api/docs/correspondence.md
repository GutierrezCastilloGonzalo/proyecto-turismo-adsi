# Correspondence — buzón de correo del asesor

Cada asesor conecta su propio Gmail (contraseña de aplicación) para enviar y recibir correos reales con sus clientes desde el panel, sin salir de la app. Es autoservicio: un asesor solo ve y gestiona su propio buzón — no existe hoy una vista de "ver cualquier buzón" (supervisión/compliance queda como extensión futura, no implementada).

## Piezas

- `MailboxAccount` (`correspondence.mailbox_accounts`) — 1:1 con `Account` (`account_id` unique, sin FK — mismo patrón que `sales.sellers.account_id`). Guarda `email_address`, `encrypted_app_password` (cifrada, nunca en texto plano) y `status` (`Active`/`Invalid`/`Disabled`).
- `EmailThread` (`correspondence.email_threads`) — una conversación real (ver "Cómo se agrupan los hilos" abajo); opcionalmente asociada a un `Customer` (resuelto por correo, ver abajo). Puede haber varios hilos por `participant_email` — ya no hay índice único ahí.
- `EmailMessage` (`correspondence.email_messages`) — un mensaje, saliente (`Queued`→`Sent`/`Failed`) o entrante (`Received`). `provider_message_id` es el `Message-ID` real del correo; único por buzón, es la clave de idempotencia de la sincronización entrante. `in_reply_to`/`references` guardan los headers RFC 5322 de threading (ver abajo).
- `EmailAttachment` (`correspondence.email_attachments`) — metadata del adjunto; el archivo se sube a Storage/R2, no se guarda en BD. Solo lado **entrante**: se expone en `GET /api/correspondence/threads/{id}/messages` (`ThreadMessageResponse.attachments`), pero no hay forma de adjuntar algo al responder — ver roadmap abajo.

## Flujo saliente

`SendMessageCommand` crea el `EmailMessage` (Queued) y un `OutboxMessage` genérico (`setup.outbox_messages`, tipo `Correspondence.EmailQueued`). `SendCorrespondenceEmailOutboxHandler` lo entrega vía `IMailProviderConnector.SendAsync` con las credenciales del propio buzón. Reutiliza el outbox genérico en vez de un segundo pipeline — ver skill `new-outbox-handler`.

## Flujo entrante — IMAP IDLE, no polling

`GmailIdleWatcherService` (`BackgroundService` singleton, `Correspondence.Infrastructure/Workers/`) mantiene **una conexión IMAP persistente por buzón activo**, en modo `IDLE`: en vez de preguntar "¿hay algo nuevo?" cada cierto tiempo, se deja la conexión abierta y es **Gmail quien avisa** apenas llega un correo. Solo se renueva el `IDLE` proactivamente cada `Correspondence:IdleRefreshMinutes` (default **1 min**, deliberadamente corto — ver nota de confiabilidad abajo) porque Gmail lo corta solo a los ~29 min si nadie lo renueva — eso no es polling de negocio, es housekeeping del protocolo IMAP.

> **Confiabilidad del push de Gmail (comprobado en la práctica)**: el `IDLE` de Gmail no es 100% confiable en conexiones largas — un aviso de correo nuevo puede llegar tarde o directamente no llegar (visto en dev: una respuesta real tardó en aparecer hasta que el proceso se reinició, aunque el mensaje sí estaba disponible por IMAP todo ese tiempo). Por eso `IdleRefreshMinutes` es intencionalmente corto (1 min, no los ~29 min que Gmail permite): cada renovación del `IDLE` dispara igual una sincronización, así que aunque se pierda el aviso push, el peor caso es notar el correo nuevo en el siguiente ciclo, no potencialmente nunca. Sigue siendo tráfico IMAP contra Gmail, no una consulta a la base de datos propia — no reintroduce el problema de polling sobre `setup.outbox_messages` que motivó este diseño.

- **Arranque/parada por señal, no por sondeo**: `IMailboxWatchSignal` (puerto en `Correspondence.Application`, implementado sobre un `System.Threading.Channels.Channel<Guid>` en `MailboxWatchSignal`) avisa al watcher cuando un buzón se conecta, reconecta o desconecta (`ConfigureMailboxCommandHandler`/`DisconnectMailboxCommandHandler`, disparado *después* del commit de la transacción — nunca antes, para que el watcher no lea un estado a medio guardar). Al arrancar la app, el watcher hace **una sola lectura** de los buzones ya activos para sembrar sus watches; de ahí en adelante todo es reactivo a la señal, cero consultas periódicas a la base de datos.
- **Doorbell + fetch**: la conexión en `IDLE` es solo el "timbre" — cuando Gmail avisa (o vence el refresh proactivo), se dispara `GmailInboxSyncService.SyncMailboxAsync` (sin cambios, misma idempotencia por `Message-ID`), que abre su **propia** conexión corta para traer los mensajes nuevos y persistirlos. Dos conexiones IMAP por buzón activo (una escuchando, otra trayendo) a cambio de no tocar el código de sincronización ya probado.
- **Resiliencia**: una conexión IDLE caída (red, timeout) se reintenta sola tras `Correspondence:ReconnectBackoffSeconds`. Si la autenticación falla (contraseña de aplicación revocada), el buzón pasa a `Invalid`, el watcher deja de vigilarlo, y se notifica al asesor en tiempo real (`libs/Realtime`, grupo `user:{accountId}`) para que reconecte desde `/account/mail-server` — lo cual dispara la señal de nuevo y reactiva el watch.

El `IDLE` es un detalle de protocolo IMAP y vive enteramente en `GmailIdleWatcherService`, **fuera** de `IMailProviderConnector` — la abstracción de proveedor no se ensucia con esto. Es intencional: un futuro conector de Outlook empujaría por un mecanismo completamente distinto (webhook de Microsoft Graph, no una conexión que espera), así que forzar "esperar avisos" a la interfaz genérica habría sido prematuro. Ver roadmap de Outlook más abajo.

## Cómo se agrupan los hilos

Threading real por cadena de respuesta (`Message-ID`/`In-Reply-To`/`References`, RFC 5322 — igual que Gmail), **no** por participante. Un correo nuevo (no es respuesta) del mismo contacto abre un hilo nuevo; solo una respuesta real se agrupa con su conversación. Antes se agrupaba solo por `(buzón, remitente)` — se cambió a pedido, ver `git log` de este archivo si hace falta el porqué exacto.

- **Entrante** (`GmailInboxSyncService.SyncMailboxAsync`): para cada mensaje, arma candidatos = `{InReplyTo} ∪ References` y busca con `IEmailMessageRepository.FindThreadIdByAnyProviderMessageIdAsync` si alguno ya es un mensaje conocido en este buzón; si sí, hereda ese `ThreadId`. Si no, crea un hilo nuevo. Dentro de un mismo lote de sincronización (antes de que se guarde nada), se resuelve con un mapa en memoria además de la BD — un mensaje puede responder a otro mensaje del mismo lote.
- **Saliente** (`SendMessageCommand` + `EmailMessage.BuildReplyHeaders`): al responder dentro de un hilo, se arma `In-Reply-To`/`References` a partir del último mensaje de ese hilo (`IEmailMessageRepository.GetLastInThreadAsync`) — así el hilo también queda armado del lado de Gmail/el destinatario, no solo en nuestra BD. Al iniciar "Nueva conversación" nunca se reutiliza un hilo existente (igual que componer un correo nuevo en cualquier cliente real): `IEmailThreadRepository.FindByParticipantAsync` no existe más, se quitó a propósito.
- **Límite conocido**: no hay re-threading retroactivo — los hilos creados con el modelo viejo (agrupados por participante) se quedan como están; el cambio solo aplica hacia adelante.

## Categorías de Gmail (tabs Principal/Social/Promociones/Actualizaciones)

`EmailThread.Category` (`EmailCategory`: `Primary`/`Social`/`Promotions`/`Updates`/`Forums`) es solo-Gmail: viene del label no estándar `X-GM-LABELS` que Gmail expone por IMAP (`CATEGORY_SOCIAL`, `CATEGORY_PROMOTIONS`, `CATEGORY_UPDATES`, `CATEGORY_FORUMS`; ausencia de cualquiera de esos = Principal). Se resuelve en `GmailMailConnector.ResolveCategory`, a partir de una llamada IMAP batched aparte (`inbox.FetchAsync(uids, MessageSummaryItems.GMailLabels, ct)`, una por lote de sincronización, no una por mensaje) — separada del loop que ya trae el cuerpo completo de cada mensaje.

Se fija **una sola vez**, al crear el hilo (`EmailThread.Start`, con el primer mensaje) — igual que Gmail no re-archiva una conversación ya categorizada, los mensajes siguientes del mismo hilo no la tocan. `GetThreadsQuery` filtra por categoría (`?category=`); `ThreadsController.GetAll` la defaultea a `Primary` en la superficie HTTP, así que un caller que no la mande cae seguro ahí en vez de mezclar todo de nuevo. El admin solo muestra tabs para Principal/Social/Promociones/Actualizaciones — Forums queda en el enum por completitud pero sin tab visible (caso raro en la práctica).

Spam no necesita nada de esto: vive en una carpeta IMAP separada (`[Gmail]/Spam`) que el conector nunca abre, así que ya queda afuera de la sincronización sin filtro adicional.

**Límite conocido**: sin re-clasificación retroactiva — los hilos sincronizados antes de este cambio quedaron todos en `Primary` (el default de la migración), porque no hay un UID por mensaje guardado que permita volver a leer sus labels después del hecho.

## Resolución de cliente por correo

`ICustomerDirectory` (puerto en `Correspondence.Application`) resuelve un `CustomerId` a partir del correo del remitente/destinatario, leyendo `people.contact_emails` → `sales.customers` vía `IUnitOfWork.Query<T>()`. Mismo patrón que `Auth.Application.AccountEmailResolver`: Correspondence solo referencia los proyectos **Domain** de Sales/People (nunca su Infrastructure/Application), así que el acoplamiento es de solo lectura.

## Cifrado de la contraseña de aplicación

`IMailboxCredentialProtector` usa `IDataProtectionProvider` con propósito propio (`Correspondence.MailboxAppPassword.v1`), igual que `DataProtectionPasswordResetTokenService` en Auth. Las llaves de Data Protection están persistidas en Postgres (`setup.data_protection_keys`, configurado en `TourismHub.Infrastructure/DependencyInjection.cs` con `PersistKeysToDbContext<ApplicationDbContext>()`) — sin esto, un redeploy o escalar a una segunda instancia vuelve ilegibles las contraseñas ya guardadas.

## Roadmap: adjuntos salientes

Hoy los adjuntos son de solo lectura: `GmailInboxSyncService` los descarga, los sube a R2 y los expone en `GET .../messages`, pero no hay forma de mandar un archivo al responder o al iniciar una conversación. Falta:

1. `SendMessageCommand`/`StartThreadRequest` aceptando una lista de archivos (o de referencias a algo ya subido a Storage — decidir si el upload va antes, vía un endpoint aparte, o multipart en el mismo POST).
2. `IMailProviderConnector.SendAsync` (hoy en `Correspondence.Application/IMailProviderConnector.cs`) recibiendo adjuntos y agregándolos al `BodyBuilder` de MimeKit (`builder.Attachments.Add(...)` en `GmailMailConnector.SendAsync`) en vez de solo texto/HTML.
3. Un límite de tamaño razonable por adjunto/mensaje (Gmail corta en ~25 MB combinados) y una validación de tipo, siguiendo el mismo patrón que `[FileConfig]` en Storage.
4. En el admin: un picker de archivo en `ReplyBox`/`NewThreadDialog`, con preview de los seleccionados antes de enviar.

## Roadmap: Outlook / Microsoft 365

Hoy solo existe **Gmail** (`MailProvider.Gmail`), autenticado por IMAP/SMTP básico con contraseña de aplicación. La abstracción ya está pensada para agregar un segundo proveedor sin reescribir el módulo:

- `IMailProviderConnector` (puerto en `Correspondence.Application`) es la única superficie que un proveedor nuevo debe implementar: `TestConnectionAsync`, `SendAsync`, `FetchNewMessagesAsync`.
- `IMailProviderConnectorFactory` (`Correspondence.Infrastructure/Providers/MailProviderConnectorFactory.cs`) resuelve por `MailProvider` — hoy solo tiene el caso Gmail.
- `FetchedMailMessage.Category` (`EmailCategory`, ver sección de categorías arriba) es un campo Gmail-específico expuesto en el contrato compartido — un `OutlookMailConnector` futuro no tiene este concepto (Outlook separa "Focused"/"Other", no es lo mismo) y debe simplemente emitir siempre `EmailCategory.Primary`, no dejarlo sin setear.

**Outlook/M365 no acepta autenticación básica IMAP/SMTP** (Microsoft la deprecó): requiere OAuth2 (XOAUTH2). MailKit ya soporta XOAUTH2, pero agregarlo implica bastante más que "un campo de contraseña":

1. Registrar una app en Microsoft Entra ID (client id/secret, permisos `IMAP.AccessAsUser.All`/`SMTP.Send`).
2. Un flujo de consentimiento OAuth (redirect + callback) en vez del formulario actual de correo+contraseña.
3. Guardar y rotar `refresh_token` (no una contraseña estática) — `MailboxAccount` necesitaría campos nuevos o una tabla de credenciales separada por proveedor.
4. `OutlookMailConnector : IMailProviderConnector` en `Correspondence.Infrastructure/Providers/`, usando `SaslMechanismOAuth2` de MailKit (para el envío/lectura bajo demanda).
5. Nuevo valor en el enum `MailProvider` + caso en `MailProviderConnectorFactory`.
6. **El lado entrante en tiempo real NO sería IMAP IDLE**: Microsoft Graph empuja por *webhook* (una suscripción vía `POST /subscriptions` que llama a un endpoint HTTP propio cuando cambia el buzón), no por una conexión que espera. Sería un componente nuevo (un controller que recibe el webhook + valida el token de validación de Graph), separado de `GmailIdleWatcherService` — no una rama dentro de él.

Ninguno de estos puntos toca `EmailThread`/`EmailMessage`/el outbox/`GmailInboxSyncService` — el resto del módulo es agnóstico al proveedor.
