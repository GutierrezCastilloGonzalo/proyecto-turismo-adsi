# Messaging

Librería de notificaciones multi-canal con builder fluent, audience algebra, y dispatch post-commit vía domain events. Los módulos de negocio declaran **qué** notificar; Messaging se encarga del **cómo**.

## Arquitectura

```
Messaging.Abstractions/     → Interfaces, builder, tipos compartidos (sin dependencias de infra)
Messaging.Application/       → Extensión futura (hoy no-op)
Messaging.Infrastructure/    → Dispatch, channel strategies, audience resolution
```

**Canales soportados:**

| Canal | Transporte | Strategy | Destino |
|-------|-----------|----------|---------|
| Toast | SignalR WebSocket | `ToastChannelStrategy` | Notificación efímera en el browser |
| Persistent | DB + SignalR invalidation | `PersistentChannelStrategy` | Campana/inbox (módulo Notifications) |
| Push | Web Push Protocol (VAPID) | `PushChannelStrategy` | Notificación del SO (módulo Notifications) |
| Email | SMTP | `EmailChannelStrategy` | Correo electrónico |

## Uso rápido

### Patrón 1: Builder genérico (80% de los casos)

Para notificaciones simples sin lógica condicional:

```csharp
entity.AddDomainEvent(
    MessagingEvent
        .Build(branchId)
        .Toast(t => t
            .ToSelf(Severity.Success, "Creaste la matrícula.")
            .ToBranchExceptSelf(
                Severity.Info,
                ctx => $"{ctx.ActorFullName ?? "Alguien"} creó una matrícula."
            )
        )
        .Create()
);
```

`.Create()` devuelve un `GenericMessagingEvent` (domain event) que se procesa automáticamente post-commit.

### Patrón 2: Typed event con `IMessagingEvent` (lógica compleja)

Cuando el mensaje depende de lógica del dominio (severidad condicional, textos distintos por status):

```csharp
public record EnrollmentStatusChangedEvent(
    Guid EnrollmentId,
    string StudentFullName,
    EnrollmentStatus OldStatus,
    EnrollmentStatus NewStatus,
    Guid BranchId
) : DomainEvent, IMessagingEvent
{
    public MessagingEffect BuildEffect(INotificationContext ctx) =>
        new()
        {
            Notification = MessagingEvent
                .Build(BranchId)
                .Toast(t => t
                    .ToSelf(
                        IsNegative(NewStatus) ? Severity.Warning : Severity.Success,
                        BuildSelfText()
                    )
                    .ToBranchExceptSelf(
                        IsNegative(NewStatus) ? Severity.Warning : Severity.Info,
                        c => BuildOthersText(c.ActorFullName)
                    )
                )
                .CreateSpec(ctx),
        };

    private static bool IsNegative(EnrollmentStatus s) =>
        s is EnrollmentStatus.WITHDRAWN or EnrollmentStatus.SUSPENDED;

    private string BuildSelfText() => NewStatus switch
    {
        EnrollmentStatus.ACTIVE => $"Matriculaste a {StudentFullName}.",
        EnrollmentStatus.WITHDRAWN => $"Retiraste la matrícula de {StudentFullName}.",
        _ => $"Cambiaste el estado de {StudentFullName}.",
    };
}
```

**Diferencia clave:** un typed event permite que otros handlers escuchen el evento (vía `INotificationHandler<EnrollmentStatusChangedEvent>`). Un `GenericMessagingEvent` no — es fire-and-forget.

## Builder API

### Entry point

```csharp
MessagingEvent.Build(Guid branchId) → MessagingEventBuilder
```

### Canales

```csharp
.Toast(Action<RecipientBuilder> configure)
.Persistent(NotificationCategory category, Action<PersistentRecipientBuilder> configure)
.Push(Action<RecipientBuilder> configure)
.Email(Action<RecipientBuilder> configure)
```

### Cache invalidation extra

```csharp
.Invalidate("/api/reports", "/api/")
```

### Terminal

```csharp
.Create()           // → GenericMessagingEvent (domain event, para AddDomainEvent)
.CreateSpec(ctx)     // → NotificationSpec (para typed events dentro de BuildEffect)
```

## Audiences (álgebra de destinatarios)

Cada recipient tiene un `Audience` que define a quién va dirigido:

```csharp
// Primitivas
t.ToSelf(Severity.Success, "Listo!")                           // Actor actual
t.ToBranch(Severity.Info, "Algo pasó")                         // Toda la sede
t.ToBranchExceptSelf(Severity.Info, "Alguien hizo algo")       // Sede menos el actor
t.ToAll(Severity.Warning, "Mantenimiento programado")          // Todos los usuarios
t.ToAllExceptSelf(Severity.Info, ctx => $"{ctx.ActorFullName} se unió")
t.ToUser(userId, Severity.Info, "Te asignaron una tarea")      // Usuario específico

// Composición avanzada (via .To())
t.To(Audience.Role("admin"), Severity.Warning, "Revisar")
t.To(Audience.Except(Audience.Branch(id), Audience.Self), ...)
t.To(Audience.Union(Audience.Role("admin"), Audience.SpecificUser(directorId)), ...)
```

Las audiences se resuelven a grupos SignalR:
- `Self` → `"user:{actorId}"`
- `Branch(id)` → `"branch:{id}"`
- `Role(code)` → `"role:{code}"`
- `AllUsers` → `"all"`
- `Except(base, excluded)` → grupos base + connection IDs excluidos
- `Union(...)` → unión de grupos

## Severity

```csharp
Severity.Info       // Informativo (azul)
Severity.Success    // Acción exitosa (verde)
Severity.Warning    // Advertencia (amarillo)
Severity.Error      // Error (rojo)
```

## Content types

```csharp
// Texto plano (soporta todos los canales)
new SimpleContent("Texto del mensaje")

// Estructurado (título, descripción, acción)
new ComposedContent
{
    Title = "Nuevo traslado",
    Description = "Se registró un traslado externo",
    ActionLabel = "Ver detalle",
    ActionUrl = "/transfers/123"
}

// Markdown (frontend renderiza con react-markdown)
new MarkdownContent("**Importante:** revisar el documento adjunto")

// Rich text (ProseMirror/Tiptap JSON, para chatter)
new RichTextContent(proseMirrorDoc)
```

Cada content type declara qué canales soporta vía `SupportedChannels` (flags enum).

## Actions

Se adjuntan al último recipient agregado:

```csharp
.Toast(t => t
    .ToSelf(Severity.Success, "Comprobante emitido.")
        .WithAction(new LinkAction(FrontendPaths.SaleDetail(saleId), "Ver servicio"))
)
```

Tipos:
- **`LinkAction(url, label)`** — el click navega a la URL
- **`ApprovalAction(approveEndpoint, rejectEndpoint, body?)`** — botones Aprobar/Rechazar que hacen POST

**Importante — rutas frontend centralizadas:** nunca hardcodear rutas del frontend en los handlers. Usar `FrontendPaths` (`src/Colver.Domain/Constants/FrontendPaths.cs`) que centraliza todas las rutas con métodos tipados:

```csharp
FrontendPaths.SaleDetail(saleId)              // "/services/{id}"
FrontendPaths.EnrollmentFirst(enrollmentId)    // "/enrollments/first/{id}/step-1"
FrontendPaths.EnrollmentControl(enrollmentId)  // "/enrollments/control/{id}/step-1"
FrontendPaths.PeriodDetail(periodId)           // "/curriculum-management/{id}"
FrontendPaths.GradesSections                   // "/grades-sections"
```

Cada módulo que necesite rutas nuevas agrega sus métodos ahí — compile-time safe, un solo lugar para actualizar si cambian las rutas.

## NotificationCategories — SSOT de categorías

Las categorías para el canal Persistent viven en `src/Colver.Domain/NotificationCategories.cs`. Nunca crear categorías inline:

```csharp
// src/Colver.Domain/NotificationCategories.cs
public static class NotificationCategories
{
    public static readonly NotificationCategory Enrollments = new("Enrollments", new("Matrícula") { Plural = "Matrículas" });
    public static readonly NotificationCategory Sales = new("Sales", new("Venta") { Plural = "Ventas" });
    public static readonly NotificationCategory ExternalTransfers = new("ExternalTransfers", new("Traslado externo") { Plural = "Traslados externos" });
    public static readonly NotificationCategory Admissions = new("Admissions", new("Admisión") { Plural = "Admisiones" });
    public static readonly NotificationCategory AcademicYears = new("AcademicYears", new("Año académico") { Plural = "Años académicos" });
}
```

Cada módulo nuevo agrega su categoría aquí. El frontend usa `GET /api/notifications/categories` que devuelve `NotificationCategories.All`.

## Persistent channel — metadata extra

El canal Persistent (campana/inbox) requiere `NotificationCategory` y acepta metadata adicional:

```csharp
.Persistent(NotificationCategories.Sales, t => t
    .ToSelf(Severity.Success, "Creaste la venta.")
        .WithPriority(NotificationPriority.High)
        .WithType(NotificationType.Approval)
        .WithAction(new LinkAction(FrontendPaths.SaleDetail(saleId), "Ver"))
    .ToBranchExceptSelf(
        Severity.Info,
        ctx => $"{ctx.ActorFullName} creó una venta."
    )
)
```

## INotificationContext

Contexto del actor disponible en content factories y typed events:

```csharp
ctx.ActorUserId       // Guid
ctx.ActorFullName     // string?
ctx.ActorEmail        // string?
ctx.ActorAlias        // string?
ctx.ActorOrgArea      // string?
ctx.ActiveBranchId    // Guid
ctx.IsAuthenticated   // bool
```

Se resuelve desde `IOrganizationalUserContext` vía `IHttpContextAccessor`.

## Flujo completo

```
1. Handler agrega domain event
   entity.AddDomainEvent(MessagingEvent.Build(...).Toast(...).Create())

2. UnitOfWork.SaveChangesAsync() → DomainEventInterceptor

3. PostCommitTransactionInterceptor drena eventos post-commit

4. GenericMessagingEventHandler<T> captura IMessagingEvent
   → BuildEffect(ctx) → MessagingEffect { InvalidationPaths, Notification }

5. Si hay InvalidationPaths → IRealtimeBroadcaster.SendInvalidateAsync(paths)

6. Si hay Notification → INotifier.DispatchAsync(spec)
   → NotificationDispatcher rutea a cada canal con recipients

7. Cada canal resuelve Audience → ResolvedAudience (grupos SignalR)
   → strategy.SendAsync(recipient, resolved, ctx)

8. Toast  → WebSocket inmediato
   Push   → Web Push Protocol
   Email  → SMTP
   Persistent → IPersistentNotificationSink → DB → SignalR invalidation
```

## Relación con Realtime (IBroadcastable + cache invalidation)

Messaging y Realtime son **complementarios pero independientes**. `IBroadcastable` **NO es requisito** para enviar notificaciones:

| | IBroadcastable | AddDomainEvent(MessagingEvent...) |
|---|---|---|
| **Propósito** | Cache invalidation automática | Notificaciones dirigidas (toast/bell/push/email) |
| **Trigger** | Automático en SaveChanges | Explícito en el handler |
| **Requisito** | Implementar IBroadcastable en la entidad | Solo que la entidad soporte domain events (AggregateRoot) |
| **Destino** | Todos los clientes (refetch queries) | Audiencias específicas (Self, Branch, User, Role) |

Una entidad puede usar uno, otro, o ambos:
- **Solo IBroadcastable** → cache invalidation, sin notificaciones
- **Solo MessagingEvent** → notificaciones, sin cache invalidation automática
- **Ambos** → cache invalidation + notificaciones (Sale, Enrollment, etc.)

```
Entity cambia en SaveChanges
├── Realtime (automático): IBroadcastable.GetBroadcastPaths() → "invalidate" a todos
└── Messaging (explícito): AddDomainEvent(MessagingEvent...) → toast/bell/push/email a audiencias
```

### Cache invalidation extra desde Messaging

Para paths que no vienen de IBroadcastable sino de una operación puntual, usar `.Invalidate()`:

```csharp
MessagingEvent
    .Build(branchId)
    .Toast(t => t.ToSelf(Severity.Success, "Reporte generado."))
    .Invalidate(ApiPaths.Reports, ApiPaths.Dashboard)  // ← paths extra
    .Create()
```

Estos paths se envían vía `IRealtimeBroadcaster.SendInvalidateAsync()` junto con el dispatch de notificaciones.

### IBroadcastable — NotificationCategory

Las entidades que implementan `IBroadcastable` también pueden declarar una `NotificationCategory` que categoriza sus notificaciones en el inbox:

```csharp
public class Sale : AggregateRoot, IBroadcastable
{
    public IReadOnlyCollection<string> GetBroadcastPaths() => [ApiPaths.Sales];
    public NotificationCategory? NotificationCategory => NotificationCategories.Sales;
}
```

Ver **libs/Realtime/README.md** para documentación completa de IBroadcastable, ApiPaths, BroadcastSubscriptions, y el flujo de invalidation.

## Registro

```csharp
// Program.cs (orden importa: Realtime antes de Messaging)
builder.Services.AddRealtime();      // IRealtimeBroadcaster, IUserConnectionTracker
builder.Services.AddMessaging();     // Channels, Dispatcher, AudienceResolver
```

## Interfaces que los módulos implementan

| Interfaz | Implementado por | Propósito |
|----------|-----------------|-----------|
| `IPersistentNotificationSink` | Notifications module | Persistir notificaciones de campana |
| `IAccountsByGroupResolver` | Auth module | Expandir grupos SignalR a account IDs |
| `IAccountEmailResolver` | Auth module | Resolver account IDs a emails |
| `IRealtimeBroadcaster` | Realtime module | Enviar por WebSocket |
| `IUserConnectionTracker` | Realtime module | Tracking de conexiones por usuario |

## Agregar un canal nuevo

Ver **docs/ROADMAP.md §27** para la guía paso a paso (6 pasos: flag enum, lista en spec, strategy, método builder, bloque en dispatcher, registro DI).
