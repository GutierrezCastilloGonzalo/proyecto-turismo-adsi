# Realtime

Librería de cache invalidation automática vía SignalR. Cuando una entidad que implementa `IBroadcastable` se modifica en `SaveChanges`, el sistema notifica a todos los clientes conectados para que refresquen sus queries.

## Arquitectura

```
Realtime.Abstractions/      → IBroadcastable, IRealtimeBroadcaster, IUserConnectionTracker, ApiPaths
Realtime.Infrastructure/     → SignalR hub, interceptor, broadcaster, tracker
```

## Flujo completo

```
1. Handler modifica Sale (IBroadcastable) → SaveChangesAsync()

2. EntityChangedEventInterceptor (SavingChangesAsync):
   - Escanea ChangeTracker → filtra entidades IBroadcastable (Added/Modified/Deleted)
   - Recolecta union de GetBroadcastPaths() → ["/api/sales"]
   - Expande con BroadcastSubscriptionRegistry → ["/api/sales", "/api/enrollments", ...]
   - Encola EntityChangedEvent en IPostCommitEventBuffer

3. PostCommitTransactionInterceptor (TransactionCommittedAsync):
   - Consolida todos los EntityChangedEvent en uno solo (dedup de paths)
   - Publica via MediatR en nuevo scope

4. EntityChangedEventHandler:
   - Obtiene connection IDs del actor vía IUserConnectionTracker
   - Llama IRealtimeBroadcaster.SendInvalidateAsync(paths, excludedConnections)

5. SignalRBroadcaster:
   - hub.Clients.Group("all").Except(actorConnections).SendAsync("invalidate", payload)

6. Frontend (TanStack Query):
   - useRealtimeInvalidation hook recibe "invalidate"
   - Invalida queries cuyo key matchea algún path (substring match)
   - Queries refetchean automáticamente

ROLLBACK: buffer.Clear() → no se publica nada
```

## IBroadcastable

Interface marker para entidades que participan en cache invalidation automática.

```csharp
public interface IBroadcastable
{
    /// <summary>
    /// API paths que se invalidan cuando esta entidad cambia.
    /// El frontend matchea por substring: "/api/sales" invalida
    /// "/api/sales/{id}", "/api/sales/beneficiary/{id}/debts", etc.
    /// </summary>
    IReadOnlyCollection<string> GetBroadcastPaths();

    /// <summary>
    /// Categoría de notificación para el inbox. Override opcional.
    /// </summary>
    NotificationCategory? NotificationCategory => null;
}
```

### Implementar IBroadcastable en una entidad

```csharp
public class Sale : AggregateRoot, IBroadcastable
{
    // ... propiedades

    public IReadOnlyCollection<string> GetBroadcastPaths() => [ApiPaths.Sales];
    public NotificationCategory? NotificationCategory => NotificationCategories.Sales;
}
```

**Reglas:**
- Los paths deben ser constantes de `ApiPaths` (source-generated desde `openapi.json`)
- El frontend matchea por **substring** — `/api/sales` invalida todo lo que empiece con eso
- `NotificationCategory` es opcional — solo necesario si la entidad participa en notificaciones Persistent
- Una entidad puede retornar múltiples paths (ej: `Applicant` retorna `[ApiPaths.Applicants, ApiPaths.Sales]`)

### Entidades que lo implementan hoy

| Entidad | Paths | Category |
|---------|-------|----------|
| Sale | `[Sales]` | Sales |
| Invoice | `[Sales]` | Sales |
| Payment | `[Sales]` | Sales |
| Enrollment | `[Enrollments]` | Enrollments |'
| Applicant | `[Applicants, Sales]` | Admissions |
| ExternalTransfer | `[ExternalTransfers]` | ExternalTransfers |

## Broadcast Subscriptions (dependencias cross-módulo)

Cuando un módulo depende de datos de otro (ej: Enrollments muestra el FinancialSummary de Sales), necesita invalidarse cuando el módulo fuente cambia. Se registra con `AddBroadcastSubscription`:

```csharp
// En DependencyInjection.cs de cada módulo consumidor:
services.AddBroadcastSubscription(ApiPaths.Sales, ApiPaths.Enrollments);
services.AddBroadcastSubscription(ApiPaths.Sales, ApiPaths.ExternalTransfers);
services.AddBroadcastSubscription(ApiPaths.Sales, ApiPaths.Applicants);
```

**Efecto:** cuando Sale/Invoice/Payment cambia y broadcastea `/api/sales`, el registry expande automáticamente a:
```
/api/sales → [/api/sales, /api/enrollments, /api/external-transfers, /api/applicants]
```

Un solo broadcast invalida todos los módulos que dependen de Sales.

## ApiPaths (source-generated)

Constantes generadas automáticamente desde `openapi.json` por `ApiPathsGenerator`:

```csharp
public static class ApiPaths
{
    public const string Sales = "/api/sales";
    public const string Enrollments = "/api/enrollments";
    public const string Applicants = "/api/applicants";
    public const string ExternalTransfers = "/api/external-transfers";
    // ... generado desde openapi.json
}
```

**Convención de nombres:**
- `/api/sales` → `Sales`
- `/api/academic-years` → `AcademicYears`
- `/api/sales/{id}` → `Sales` (dedup: gana el más corto)

**Regenerar:** `make regenerate-openapi`

## SignalR Hub

### Grupos

| Grupo | Formato | Propósito |
|-------|---------|-----------|
| `all` | — | Canal global para invalidaciones |
| `user:{userId}` | `user:a1b2-...` | Per-user, multi-tab |
| `branch:{branchId}` | `branch:6f5e-...` | Per-sede (cambia en runtime) |
| `role:{role}` | `role:Teacher` | Per-rol |

### Métodos del hub

- `OnConnectedAsync()` — registra conexión, agrega a grupos según claims + `?branch=` query
- `OnDisconnectedAsync()` — limpia conexión del tracker
- `SwitchBranch(oldBranchId, newBranchId)` — cambia de sede sin reconectar

### Mensajes al cliente

| Método | Payload | Propósito |
|--------|---------|-----------|
| `"invalidate"` | `InvalidatePayload(Paths)` | Cache invalidation (Realtime) |
| `"notify"` | `NotifyPayload(Content)` | Toast notifications (Messaging) |

## IUserConnectionTracker

Singleton que rastrea qué conexiones tiene cada usuario (multi-tab aware):

```
ConcurrentDictionary<userId, HashSet<connectionId>>
  user1 → ["conn-A", "conn-B"]   ← 2 pestañas abiertas
  user2 → ["conn-C"]              ← 1 pestaña
```

- Thread-safe: `ConcurrentDictionary` + `lock` per-user en el `HashSet`
- Cleanup automático: cuando la última conexión se desconecta, se elimina la entrada
- Usado por `EntityChangedEventHandler` para excluir al actor de broadcasts

## Consolidación de eventos

Si un request hace múltiples `SaveChangesAsync` (flushes intermedios dentro de una transacción), el `PostCommitTransactionInterceptor` **consolida** todos los `EntityChangedEvent` en uno solo antes de publicar. Resultado: un solo mensaje `"invalidate"` por request, no importa cuántos flushes hubo.

## Registro

```csharp
// Program.cs
builder.Services.AddRealtime();  // SignalR, broadcaster, tracker, interceptor, handler

// Endpoint mapping
app.MapHub<RealtimeHub>("/realtime");
```

## Invalidación extra desde Messaging

Para paths que no vienen de una entidad sino de una operación específica, usar `.Invalidate()` en el builder de Messaging:

```csharp
entity.AddDomainEvent(
    MessagingEvent
        .Build(branchId)
        .Toast(t => t.ToSelf(Severity.Success, "Reporte generado."))
        .Invalidate(ApiPaths.Reports, ApiPaths.Dashboard)
        .Create()
);
```

Estos paths se broadcastean junto con los de IBroadcastable en el mismo mensaje consolidado.
