# Notifications

Módulo que implementa los canales **Persistent** (campana/inbox) y **Push** (Web Push) del sistema de Messaging. Persiste notificaciones en BD, expone endpoints para el frontend, y envía push notifications al navegador.

## Arquitectura

```
Notifications.Domain/          → Entidades (Notification, PushSubscription), repositorio
Notifications.Application/     → Commands (MarkAsRead, SubscribePush), Queries (GetMyNotifications)
Notifications.Infrastructure/  → EF Config, PersistentNotificationSink, PushChannelStrategy
Notifications.Api/             → Controllers (NotificationsController, PushController)
```

## Entidades

### Notification

Notificación persistente (campana/inbox). Append-mostly — solo `IsRead` es mutable.

| Campo | Tipo | Descripción |
|-------|------|-------------|
| AccountId | Guid | Usuario destinatario |
| Content | MessageContent (jsonb) | Contenido polimórfico (Simple, Composed, Markdown, RichText) |
| Severity | enum | Info, Success, Warning, Error |
| Action | NotificationAction? (jsonb) | LinkAction o ApprovalAction (nullable) |
| Type | NotificationType | General, Mention, Approval |
| Priority | NotificationPriority | Normal, High, Urgent |
| Category | string? | Agrupación ("sales", "enrollments") |
| Title | string? | Título (extraído de ComposedContent si presente) |
| Actor | ActorSnapshot? (jsonb) | Snapshot del actor (nombre, email) al momento de crear |
| IsRead | bool | Marca de lectura |
| ExpiresAt | DateTimeOffset? | Hint para limpieza (DatabaseMaintenanceService) |

### PushSubscription

Suscripción a Web Push de un browser. Inmutable después de la creación.

| Campo | Tipo | Descripción |
|-------|------|-------------|
| AccountId | Guid | Usuario |
| Endpoint | string (unique) | URL del push service del browser |
| P256dh | string | Clave pública ECDH |
| Auth | string | Secret de autenticación |

## Endpoints

### Notificaciones

```
GET    /api/notifications/me              → Lista paginada (filtros: category, priority, type, isRead)
GET    /api/notifications/categories      → Categorías disponibles
GET    /api/notifications/counts          → Contadores (total, unread, mentions, approvals)
GET    /api/notifications/unread-count    → Solo el conteo de no leídas
PATCH  /api/notifications/mark-as-read    → Marcar batch como leídas (body: { ids: [...] })
PATCH  /api/notifications/mark-all-as-read → Marcar todas como leídas
DELETE /api/notifications/{id}            → Eliminar una notificación
```

Tag: `[Tags("Notifications - Notifications")]`

### Push

```
GET    /api/push/vapid-key    → Clave pública VAPID para el frontend
POST   /api/push/subscribe    → Registrar suscripción push (idempotente por endpoint)
```

Tag: `[Tags("Notifications - Push")]`

## Prerequisitos para enviar notificaciones

**`IBroadcastable` NO es requisito.** Cualquier entidad que soporte domain events (`AggregateRoot`) puede enviar notificaciones vía `AddDomainEvent(MessagingEvent.Build(...)...Create())`. `IBroadcastable` es solo para cache invalidation automática — son sistemas independientes.

Lo único que se necesita:
1. La entidad hereda de `AggregateRoot` (para `AddDomainEvent`)
2. El handler construye un `MessagingEvent` con los canales deseados
3. Los canales Persistent y Push (este módulo) son opcionales — se pueden usar Toast y Email sin este módulo

### NotificationCategory — no es automática

`IBroadcastable` tiene una propiedad opcional `NotificationCategory`, pero **no se lee automáticamente** por el sistema de Messaging. Es solo declarativa — documenta qué categoría "le corresponde" a esa entidad.

La categoría se pasa **manualmente** al builder cuando se configura el canal Persistent:

```csharp
// La categoría viene de NotificationCategories (SSOT), NO de IBroadcastable
.Persistent(NotificationCategories.Sales, t => t
    .ToSelf(Severity.Success, "Creaste la venta.")
)
```

Esto significa que:
- Una entidad **sin** `IBroadcastable` puede enviar notificaciones Persistent con cualquier categoría
- Una entidad **con** `IBroadcastable` debe pasar la categoría explícitamente al builder de todas formas
- La propiedad `IBroadcastable.NotificationCategory` sirve como convención/documentación para saber qué categoría usa cada entidad

### Agregar una nueva categoría

Las categorías se definen en `src/Colver.Domain/NotificationCategories.cs`:

```csharp
public static class NotificationCategories
{
    public static readonly NotificationCategory Enrollments = new("Enrollments", new("Matrícula") { Plural = "Matrículas" });
    public static readonly NotificationCategory Sales = new("Sales", new("Venta") { Plural = "Ventas" });
    // ...

    // Agregar aquí:
    public static readonly NotificationCategory MiModulo = new("MiModulo", new("Mi módulo") { Plural = "Mis módulos" });
}
```

Pasos:
1. Agregar el `static readonly` en `NotificationCategories`
2. Agregarlo al diccionario `ByCode` en la misma clase (para resolución por código)
3. Usarlo en el builder: `.Persistent(NotificationCategories.MiModulo, t => ...)`
4. El endpoint `GET /api/notifications/categories` lo expone automáticamente vía `NotificationCategories.All`

## Cómo llegan las notificaciones

### Canal Persistent (campana)

```
1. Handler agrega domain event con .Persistent(category, ...)
2. Post-commit → GenericMessagingEventHandler → NotificationDispatcher
3. PersistentChannelStrategy:
   a. Resuelve Audience → account IDs (vía IAccountsByGroupResolver)
   b. Filtra excluidos (actor si usa BranchExceptSelf)
   c. Crea PersistentNotificationEntry por cada account
   d. Llama IPersistentNotificationSink.PersistAsync()
4. PersistentNotificationSink (en este módulo):
   a. Crea entidades Notification en BD
   b. Broadcast SignalR invalidation de /api/notifications → frontend refetcha
```

### Canal Push

```
1. Handler agrega domain event con .Push(...)
2. Post-commit → GenericMessagingEventHandler → NotificationDispatcher
3. PushChannelStrategy:
   a. Resuelve Audience → account IDs
   b. Busca PushSubscriptions de cada account
   c. Envía via Web Push Protocol (VAPID)
   d. Si recibe 410 Gone → elimina suscripción expirada
   e. Excluye al actor (ya ve el toast en su pestaña activa)
```

## Configuración Push (appsettings)

```json
{
  "WebPush": {
    "PublicKey": "BPr7...",
    "PrivateKey": "abc...",
    "Subject": "mailto:admin@colver.pe"
  }
}
```

Generar claves VAPID: `npx web-push generate-vapid-keys`

## Ejemplo: notificación con los 4 canales

```csharp
// Rutas del frontend centralizadas en FrontendPaths (src/Colver.Domain/Constants/FrontendPaths.cs)
// Categorías centralizadas en NotificationCategories (src/Colver.Domain/NotificationCategories.cs)

var saleAction = new LinkAction(FrontendPaths.SaleDetail(saleId), "Ver servicio");

entity.AddDomainEvent(
    MessagingEvent
        .Build(branchId)
        .Toast(t => t
            .ToSelf(Severity.Success, $"Emitiste la boleta {code}.")
                .WithAction(saleAction)
            .ToBranchExceptSelf(
                Severity.Info,
                ctx => $"{ctx.ActorFullName} emitió la boleta {code}."
            )
                .WithAction(saleAction)
        )
        .Persistent(NotificationCategories.Sales, t => t
            .ToSelf(Severity.Success, $"Emitiste la boleta {code}.")
            .ToBranchExceptSelf(
                Severity.Info,
                ctx => $"{ctx.ActorFullName} emitió la boleta {code}."
            )
        )
        .Push(t => t
            .ToBranchExceptSelf(
                Severity.Info,
                ctx => $"{ctx.ActorFullName} emitió la boleta {code}."
            )
        )
        .Email(t => t
            .ToUser(directorId, Severity.Info, new ComposedContent
            {
                Title = $"Boleta {code} emitida",
                Description = $"Se emitió por S/ {amount:N2}.",
                ActionLabel = "Ver en Colver",
                ActionUrl = $"https://app.colver.pe/sales/{saleId}"
            })
        )
        .Create()
);
```

## Ejemplo: solo toast (caso más común)

```csharp
entity.AddDomainEvent(
    MessagingEvent
        .Build(branchId)
        .Toast(t => t.ToSelf(Severity.Success, "Guardado."))
        .Create()
);
```

## Registro

```csharp
// Program.cs
builder.Services.AddNotificationsApplication();     // Commands, Queries, Validators
builder.Services.AddNotificationsInfrastructure();   // Sink, Push strategy, EF Config

// Controller discovery
.AddApplicationPart(typeof(Notifications.Api.DependencyInjection).Assembly)
```

**Prerequisitos:** `AddRealtime()` y `AddMessaging()` deben llamarse antes.

## Índices de BD

| Índice | Columnas | Propósito |
|--------|----------|-----------|
| Composite | `(AccountId, CreatedAt DESC)` | Timeline del usuario |
| Filtered | `(AccountId, IsRead) WHERE IsRead = false` | Query rápida de no leídas |
| Unique | `PushSubscriptions.Endpoint` | Dedup de suscripciones |
| Regular | `PushSubscriptions.AccountId` | Lookup por usuario |
