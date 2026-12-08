# Asistente — Chat IA de Tourism Hub

Asistente conversacional de solo lectura embebido en el admin (widget flotante).
Responde sobre ventas, reservas, clientes, tours, asesores, cobranzas, incidencias,
tipos de cambio y proveedores usando datos vivos de la BD vía function-calling.

## Dónde vive

Módulo `modules/business/Assistant/` (Domain, Application, Infrastructure, Api).
**Sin entidades EF ni esquema propio**: no hay migración ni `DbSet`; el módulo
solo orquesta queries MediatR existentes (regla: las tools solo despachan Queries,
nunca Commands).

Esquema OpenAI-compat: `Assistant.Application/Assistant/AssistantTools.cs`
(catálogo central: nombre, descripción, JSON Schema, permiso requerido, ruta de
ficha para deep links). Añadir una tool = 1 entrada + 1 `case` + tests en
`tests/Assistant.UnitTests/SendChatMessageTests.cs`.

## Endpoint

`POST /api/assistant/chat` → `text/event-stream` (`AssistantController`).

- Auth + `[AuthorizePermission("Assistant", "UseChat")]` + rate limit
  `assistant-chat` (30 req/10 min por IP).
- Request: `{ message: 1..2000 chars, history: [...] (máx 20), conversationId? }`.
- Eventos: `{"tool":"<nombre>"}` por cada tool ejecutada, luego
  `{"text":"<trozo ~100 chars>"}` y cierre con `data: [DONE]`.
- 400 ante validación fallida; 502 genérico ("Asistente no disponible") si el
  proveedor falla — nunca se filtran detalles del proveedor ni la key.

## Permisos

Doble gate: el endpoint exige `Assistant:UseChat`; cada tool exige además su
propio `Resource:ViewResource` (p. ej. `get_sales_kpis` → `Booking:ViewResource`),
verificado contra `IUserPermissionRepository` con bypass `*:*` (igual que el
`PermissionAuthorizationHandler` web). Sin permiso: la tool no se ejecuta y el
modelo recibe un aviso para explicarlo. El catálogo de permisos incluye
`Assistant:UseChat` (`AssistantResource`) y el picker lo agrupa bajo el módulo
"Asistente" (ver hallazgo abajo).

## LLM (OpenCode Go, Responses API)

Cliente `OpenAiCompatibleChatClient` (`IHttpClientFactory` + `IOptions<AssistantSettings>`).
Sección `Assistant` en appsettings (`BaseUrl`, `ApiKey`, `Model`,
`MaxTokens`, `MaxToolIterations`); la key real solo vive en
`appsettings.Development.json` (gitignored), vault de staging o variable de entorno.

- Modelo por defecto: `muse-spark-1.3-contributor` vía
  `POST {BaseUrl}/responses` con `x-opencode-session` por conversación
  (Go lo exige; sin ese header devuelve 400 `MissingSessionID`) y
  `User-Agent: tourism-hub-assistant/1.0`.
- `MaxTokens` (default 16000): cubre razonamiento + texto; con 4000 las
  respuestas largas se cortaban a mitad de frase (verificado).
- `MaxToolIterations` (default 3): tope de rondas modelo→tools por mensaje;
  al agotarse hay un turno de cierre sin tools para no devolver borradores.
- Tools desconocidas o con JSON inválido se ignoran; si nada aplica, nudge
  para responder sin inventar.

## Hallazgos que condicionan el código

- **Descubrimiento de módulos por reflexión** (`PermissionModulesCatalogBuilder`
  escanea el AppDomain): un `typeof()` descartado lo elimina el compilador y
  el módulo caía en "Otros" del picker. Se fija con
  `services.AddSingleton(typeof(...).Assembly)` en el DI del módulo.
- **Formato de tools de la Responses API**: objeto plano
  `{"type":"function","name":...}` — el anidado estilo Chat Completions
  (`function:{...}`) devuelve 400.
- **Muse Spark requiere opt-in** de entrenamiento con tus datos y tiene
  restricción geográfica (ver workspace de OpenCode). Alternativa sin ese
  caveat: `qwen3.8-flash`/`glm-5.3-flash` (Chat Completions).
- `UpdateRoleCommandValidator` no infería nombre de propiedad con
  `RuleForEach(x => x.Permissions ?? ...)` y rompía **toda** edición de roles
  (bug preexistente, descubierto al otorgar el permiso): se pasó a `RuleFor`
  con `OverridePropertyName` implícito por expresión miembro.

## Verificación

`tests/Assistant.UnitTests` (cliente SSE, loop de tools, gate de permisos,
deep links, validación de roles) en verde + `dotnet build TourismHub.slnx`
0 errores. E2E manual contra la API: login → `POST /api/assistant/chat`
(preguntas con y sin tools, comparaciones, negativas 400/401/403/429/502).
