# Documentos: exportar a PDF, Excel y CSV

Guía para colgarle un documento a un módulo usando `libs/Documents`. Cubre el caso simple
(exportar un listado) y el caso completo (un documento con diseño propio), con el detalle de dónde
va cada archivo y por qué.

La librería en sí está descrita en [`libs/Documents/README.md`](../libs/Documents/README.md).

---

## 1. La regla que gobierna todo

**El caso de uso no conoce el motor de render.**

Un PDF de voucher y uno de estado de cuenta no se parecen en nada, así que quien dibuja un
documento usa la API completa de QuestPDF o ClosedXML, sin intermediarios. Lo que se aísla es la
capa Application, que sólo pide *"dame el documento X en formato Y"*.

De ahí sale dónde vive cada cosa:

| Capa | Qué puede referenciar | Qué hace |
| :--- | :--- | :--- |
| `*.Application` | `Documents.Abstractions` (cero paquetes) | Arma los datos y llama a `IDocumentExporter` |
| `*.Infrastructure` | `Documents.Pdf`, `Documents.Spreadsheet`, `Documents.Csv` | **Escribe el renderer.** Acá sí vive QuestPDF |
| `*.Api` | nada nuevo | Devuelve el archivo |
| `TourismHub.Infrastructure` | los formatos que la app use | Registra el exporter y los formatos |

> **Si te encontrás importando `QuestPDF.Fluent` en un archivo de `*.Application`, la decisión está
> mal tomada.** Ese es exactamente el error que arrastraba la librería de la que salió ésta.

---

## 2. Antes de escribir nada: ¿cuál de los dos caminos?

```
¿El documento es una grilla de filas y columnas,
 como lo que ya se ve en una tabla del admin?
   │
   ├── SÍ  → Camino A: TabularDocument.
   │         No se escribe ningún renderer. 15 líneas en el handler.
   │
   └── NO  → Camino B: renderer propio.
             Voucher, estado de cuenta, factura, contrato,
             cualquier cosa con layout.
```

No fuerces el camino A. Si necesitás un bloque de KPIs arriba, dos tablas, un recuadro con los
datos del cliente o cualquier cosa que no sea *una* tabla, andá al camino B: es más código pero es
código que se lee.

---

## 3. Camino A — exportar un listado

Lo hacemos sobre un caso real: **Cuentas por cobrar**, que hoy ya tiene
`SearchReceivablesQuery` devolviendo `PagedResponse<ReceivableResponse>`.

### 3.1 Referencia en el `.csproj` de Application

`modules/business/Billing/Billing.Application/Billing.Application.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="..\..\..\..\libs\Documents\Documents.Abstractions\Documents.Abstractions.csproj" />
</ItemGroup>
```

`Documents.Abstractions` no tiene `PackageReference` ninguno. Por eso Application puede usarlo sin
arrastrar un motor de render, y por eso esta referencia no rompe la regla de capas.

### 3.2 El caso de uso

Un caso de uso = un archivo, como todo en el repo.
`Billing.Application/PaymentHolders/Queries/ExportReceivables.cs`:

```csharp
using Billing.Domain.Repositories;
using Documents.Abstractions;
using Documents.Abstractions.Tabular;
using FluentValidation;
using MediatR;

namespace Billing.Application.PaymentHolders.Queries;

/// <summary>
/// Cuentas por cobrar en un archivo. Mismos filtros que la vista, para que lo exportado sea
/// exactamente lo que la persona está mirando.
/// </summary>
public sealed record ExportReceivablesQuery(
    string? Search,
    bool OnlyWithBalance,
    ExportFormat Format
) : IRequest<RenderedDocument>;

public sealed class ExportReceivablesQueryValidator : AbstractValidator<ExportReceivablesQuery>
{
    public ExportReceivablesQueryValidator()
    {
        RuleFor(x => x.Format).IsInEnum();
    }
}

public sealed class ExportReceivablesQueryHandler(
    IPaymentHolderRepository holders,
    IDocumentExporter exporter,
    IValidator<ExportReceivablesQuery> validator
) : IRequestHandler<ExportReceivablesQuery, RenderedDocument>
{
    // Un export no se pagina: se lleva todo lo que matchea el filtro. El tope existe para que
    // nadie tumbe el proceso pidiendo la base entera.
    private const int MaxRows = 20_000;

    public async Task<RenderedDocument> Handle(
        ExportReceivablesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var (rows, _) = await holders.SearchReceivablesAsync(
            request.Search,
            request.OnlyWithBalance,
            page: 1,
            pageSize: MaxRows,
            ct
        );

        var table = TabularDocument
            .From(rows, "Cuentas por cobrar")
            .Description(
                request.OnlyWithBalance
                    ? "Reservas con saldo pendiente, ordenadas por fecha de viaje."
                    : "Todas las reservas con titular, ordenadas por fecha de viaje."
            )
            .Column("Reserva", x => x.BookingCode)
            .Column("Cliente", x => x.CustomerName)
            .Column("Moneda", x => x.Currency)
            .Date("Viaje", x => x.TravelDate)
            .Money("Total", x => x.TotalAmount, TabularTotal.Sum)
            .Money("Cobrado", x => x.PaidAmount, TabularTotal.Sum)
            .Money("Saldo", x => x.TotalAmount - x.PaidAmount, TabularTotal.Sum)
            .Column("Estado", x => x.BookingStatus)
            .Build();

        return await exporter.ExportAsync(table, request.Format, ct);
    }
}
```

Puntos que importan:

- **`Money(...)` y `Date(...)` no son adorno.** Le dicen al renderer que ese valor es plata o
  fecha, y de ahí sale el formato en los tres formatos a la vez, la alineación a la derecha y —en
  Excel— que la celda quede como número y se pueda sumar en la hoja.
- **`TabularTotal.Sum`** acumula mientras escribe. La fila de totales sale sola.
- **El título alimenta el nombre del archivo**: `cuentas-por-cobrar-20260912-1731.xlsx`. Si querés
  otro, `.FileBaseName("receivables")`.
- **No hay `ToList()`** sobre la proyección: `TabularDocument` recorre las filas una sola vez,
  mientras escribe.

### 3.3 El endpoint

En `Billing.Api/Controllers/PaymentHoldersController.cs`, junto al `GET /api/receivables`:

```csharp
/// <summary>Cuentas por cobrar en archivo, con los mismos filtros que la vista.</summary>
[HttpGet("receivables/export")]
[AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.ViewResource)]
[ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
public async Task<IActionResult> ExportReceivables(
    [FromQuery] string? search,
    [FromQuery] bool onlyWithBalance,
    [FromQuery] ExportFormat format,
    CancellationToken ct
)
{
    var file = await sender.Send(
        new ExportReceivablesQuery(search, onlyWithBalance, format),
        ct
    );

    return File(file.Content, file.ContentType, file.FileName);
}
```

- **El permiso es el mismo que el de ver.** Exportar no es una acción distinta: si podés ver la
  lista, podés bajarla. Crear un `Export` aparte sugiere un control que no existe.
- **`File(stream, ...)` cierra el stream solo.** No hay que envolverlo en `using` — hacerlo lo
  cierra antes de que ASP.NET lo escriba.
- **`ExportFormat` en el query string** se bindea por nombre: `?format=Xlsx`. Es `ExportFormat` y
  **no** `DocumentFormat`; el porqué está en la sección 7.

Eso es todo. Sin renderer, sin registro: `TabularDocument` ya tiene los tres registrados.

---

## 4. Camino B — un documento con diseño propio

Ahora un **estado de cuenta de reserva** en PDF: cabecera con los datos de la reserva, resumen de
plata, tabla de titulares, tabla de movimientos.

### 4.1 Dónde va

`modules/business/Billing/Billing.Infrastructure/Documents/BookingAccountPdf.cs`

En **Infrastructure**, no en Application. Es la línea que no se cruza.

### 4.1.b Primero: el DTO del documento

Un documento casi nunca se alimenta del DTO que ya devuelve el endpoint, y forzarlo termina en un
renderer lleno de `??` y datos faltantes. `BookingAccountResponse`, por ejemplo, **no trae el
código de la reserva ni el nombre del cliente** —la pantalla ya los tiene del contexto—, pero un
PDF que se manda por correo los necesita sí o sí.

Así que se define un DTO propio, en `Billing.Application/Dtos/`:

```csharp
/// <summary>Lo que el estado de cuenta necesita para imprimirse por su cuenta.</summary>
public sealed record BookingAccountDocument(
    string BookingCode,
    string CustomerName,
    DateOnly TravelDate,
    BookingAccountResponse Account
);
```

Regla: **el renderer no consulta nada.** Recibe todo masticado y sólo dibuja. Si te encontrás
queriendo inyectarle un repositorio, el dato tiene que resolverse en el handler.

### 4.2 Referencias en el `.csproj` de Infrastructure

```xml
<ItemGroup>
  <ProjectReference Include="..\..\..\..\libs\Documents\Documents.Abstractions\Documents.Abstractions.csproj" />
  <ProjectReference Include="..\..\..\..\libs\Documents\Documents.Infrastructure\Documents.Infrastructure.csproj" />
  <ProjectReference Include="..\..\..\..\libs\Documents\Documents.Pdf\Documents.Pdf.csproj" />
</ItemGroup>
```

`Documents.Infrastructure` entra sólo por `AddDocumentRenderer<T>()`.

### 4.3 El renderer

```csharp
using Billing.Application.Dtos;
using Documents.Abstractions;
using Documents.Abstractions.Tabular;
using Documents.Pdf;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Billing.Infrastructure.Documents;

/// <summary>Estado de cuenta de una reserva: qué se vendió, quién debe y qué se cobró.</summary>
internal sealed class BookingAccountPdf : PdfRenderer<BookingAccountDocument>
{
    public override string Key => "booking-account";

    protected override string FileBaseName(
        BookingAccountDocument data,
        DocumentContext context
    ) => $"estado-cuenta-{DocumentText.Slug(data.BookingCode, "reserva")}";

    protected override string Title(BookingAccountDocument data, DocumentContext context) =>
        $"Estado de cuenta · {data.BookingCode}";

    protected override string? Subtitle(BookingAccountDocument data, DocumentContext context) =>
        $"{data.CustomerName} · viaje {data.TravelDate:dd/MM/yyyy}";

    protected override void Compose(
        IContainer content,
        BookingAccountDocument data,
        DocumentContext context
    )
    {
        var palette = context.Theme.Palette;
        var account = data.Account;

        content.Column(column =>
        {
            column.Spacing(14);

            // Resumen. Layout libre: esto no entra en ningún modelo de bloques.
            column
                .Item()
                .Background(palette.SurfaceMuted)
                .Padding(10)
                .Row(row =>
                {
                    Figure(row, "Total", account.TotalAmount, context);
                    Figure(row, "Asignado", account.AssignedAmount, context);
                    Figure(row, "Cobrado", account.PaidAmount, context);
                    Figure(row, "Saldo", account.Balance, context, highlight: true);
                });

            column.Item().Text("Titulares").SemiBold().FontColor(palette.Heading);
            column
                .Item()
                .Element(container =>
                    PdfKit.Table(
                        container,
                        [
                            new TabularColumn("Titular"),
                            new TabularColumn("Asignado", DocumentValueKind.Money),
                            new TabularColumn("Cobrado", DocumentValueKind.Money),
                            new TabularColumn("Saldo", DocumentValueKind.Money),
                        ],
                        account.Holders.Select(h => new object?[]
                        {
                            h.FullName,
                            h.AssignedAmount,
                            h.PaidAmount,
                            h.Balance,
                        }),
                        context,
                        "Esta reserva todavía no tiene titulares."
                    )
                );

            // …la tabla de movimientos igual, o dibujada a mano si necesita otra cosa.
        });
    }

    private static void Figure(
        RowDescriptor row,
        string label,
        decimal value,
        DocumentContext context,
        bool highlight = false
    )
    {
        var palette = context.Theme.Palette;

        row.RelativeItem()
            .Column(cell =>
            {
                cell.Item().Text(label).FontSize(8).FontColor(palette.Secondary);
                cell.Item()
                    .Text(DocumentValues.Text(value, DocumentValueKind.Money, context))
                    .FontSize(13)
                    .Bold()
                    .FontColor(highlight ? palette.Negative : palette.Heading);
            });
    }
}
```

Lo que aporta `PdfRenderer<T>` y lo que no:

| Lo pone la base | Lo decidís vos |
| :--- | :--- |
| Tamaño de página, márgenes, fuente y colores del tema | **Todo el contenido** |
| Cabecera con marca, logo, título y subtítulo | Si querés otra cabecera, implementás `IDocumentRenderer<T>` directo |
| Pie con marca y "Página N de M" | |
| Nombre del archivo y content-type | |

`PdfKit` es **opcional**: `Table`, `HeaderCell`, `BodyCell`, `TotalCell`. Están para que doce
documentos se vean de la misma familia, no para encerrarte. Ignoralos cuando estorben.

### 4.4 Registrar el renderer

En `Billing.Infrastructure/DependencyInjection.cs`:

```csharp
using Documents.Infrastructure;

public static IServiceCollection AddBillingInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration
)
{
    _ = configuration;
    services.AddScoped<IPaymentHolderRepository, PaymentHolderRepository>();
    services.AddScoped<IPaymentRepository, PaymentRepository>();

    services.AddDocumentRenderer<BookingAccountPdf>();   // ← nuevo

    return services;
}
```

Los renderers son **singleton**: no tienen estado y reciben los datos por parámetro. Si uno
necesita un servicio con scope, el dato se resuelve en el handler y se le pasa ya masticado — un
renderer que consulta la base es un renderer mal ubicado.

### 4.5 Usarlo desde el caso de uso

```csharp
public sealed record ExportBookingAccountQuery(Guid BookingId, ExportFormat Format)
    : IRequest<RenderedDocument>;

public sealed class ExportBookingAccountQueryHandler(
    ISender sender,
    IBookingRepository bookings,
    IDocumentExporter exporter
) : IRequestHandler<ExportBookingAccountQuery, RenderedDocument>
{
    public async Task<RenderedDocument> Handle(ExportBookingAccountQuery request, CancellationToken ct)
    {
        var account = await sender.Send(new GetBookingAccountQuery(request.BookingId), ct);

        // Los datos de cabecera que el DTO de pantalla no trae, porque la pantalla ya los tenía.
        var booking = await bookings.GetByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException("Reserva", request.BookingId);

        var document = new BookingAccountDocument(
            booking.Code,
            booking.Customer.Person.DisplayName,
            booking.TravelDate,
            account
        );

        return await exporter.ExportAsync("booking-account", request.Format, document, ct);
    }
}
```

> `DisplayName` se calcula en C# y **no baja a SQL**: acá funciona porque la entidad ya está
> materializada, pero no lo metas dentro de una proyección de EF. Está documentado en
> [`billing.md`](billing.md).

La clave `"booking-account"` es la misma que declara el renderer. Si pedís
`ExportFormat.Xlsx` y sólo registraste el PDF, el error te lo dice:

```
El documento 'booking-account' existe pero no en formato Xlsx. Disponibles: Pdf.
```

Nunca cae en otro formato por su cuenta.

---

## 5. Registro en el composition root (una sola vez, para toda la app)

`src/TourismHub.Infrastructure/TourismHub.Infrastructure.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="..\..\libs\Documents\Documents.Infrastructure\Documents.Infrastructure.csproj" />
  <ProjectReference Include="..\..\libs\Documents\Documents.Pdf\Documents.Pdf.csproj" />
  <ProjectReference Include="..\..\libs\Documents\Documents.Spreadsheet\Documents.Spreadsheet.csproj" />
  <ProjectReference Include="..\..\libs\Documents\Documents.Csv\Documents.Csv.csproj" />
</ItemGroup>
```

`src/TourismHub.Infrastructure/DependencyInjection.cs`:

```csharp
using Documents.Csv;
using Documents.Infrastructure;
using Documents.Pdf;
using Documents.Spreadsheet;

// …junto a AddEmailInfrastructure
services.AddDocuments(configuration);   // exporter + tema. Siempre primero.
services.AddPdfDocuments();             // sólo los formatos que la app use
services.AddXlsxDocuments();
services.AddCsvDocuments();
```

`AddDocuments` registra `IDocumentExporter` y el tema; cada `Add*Documents` suma el renderer
tabular de ese formato y, en el caso del PDF, **fija la licencia de QuestPDF al arrancar** — no en
la primera descarga.

### Configuración

`appsettings.json` (sección `Branding` transversal para PDFs, hojas de cálculo, etc.):

```json
{
  "Branding": {
    "BrandName": "Tourism Hub",
    "Primary": "#3F5D4A",
    "Secondary": "#58534E",
    "Accent": "#C5A880",
    "Heading": "#1A1817",
    "Text": "#1A1817",
    "Surface": "#FFFFFF",
    "SurfaceMuted": "#F7F3EC",
    "Border": "#D9D2C6",
    "Positive": "#2F7A55",
    "Negative": "#A83A32",
    "Warning": "#9A6B12",
    "Information": "#2F6285",
    "LogoPath": "assets/branding/logo-tourism-hub.png",
    "FontFamily": "Helvetica",
    "Culture": "es-PE",
    "TimeZone": "America/Lima"
  }
}
```

Todo es opcional (fallback retrocompatible a `Documents`). Sin sección, sale con la paleta de Tourism Hub por defecto.

- Los colores pasan por `DocumentPalette.Create`, que normaliza el hex (acepta `#ABC`) y
  **descarta el que no llegue a 4.5:1 de contraste sobre blanco**, cayendo al del sistema. Un color
  de marca lindo en pantalla puede ser ilegible impreso, y ahí no hay modo oscuro que valga.
- `LogoPath` ilegible **no tumba nada**: se loguea un warning y el documento sale sin logo.
- `Culture` define cómo se escriben números y fechas, no el idioma de los textos.
- `TimeZone` es la zona en que se muestran las fechas; en la base están en UTC.

Si algún día el branding pasa a ser por organización, se registra un `IDocumentThemeProvider`
propio y el de configuración queda de lado sin tocar ningún documento.

---

## 6. Exports grandes: `ExportToAsync`

`ExportAsync` arma el archivo en un `MemoryStream`. Cómodo, y suficiente hasta unos pocos miles de
filas. Para un listado grande, escribí directo sobre la respuesta:

```csharp
[HttpGet("receivables/export")]
[AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.ViewResource)]
public async Task<IActionResult> ExportReceivables(
    [FromQuery] string? search,
    [FromQuery] ExportFormat format,
    CancellationToken ct
)
{
    var table = await sender.Send(new BuildReceivablesTableQuery(search), ct);

    // La cabecera va antes del primer byte: una vez que empezó a escribir ya no se puede
    // cambiar el status code, así que cualquier validación tiene que haber corrido antes.
    var descriptor = await exporter.ExportToAsync(table, format, Response.Body, ct);
    Response.ContentType = descriptor.ContentType;
    Response.Headers.ContentDisposition = $"attachment; filename=\"{descriptor.FileName}\"";
    return new EmptyResult();
}
```

**El límite honesto:** `TabularDocument.Rows` es `IEnumerable`, no `IAsyncEnumerable`. Se recorre
una sola vez y no se materializa, pero si la fuente es una consulta EF, la enumeración es
**síncrona** y bloquea el hilo. En la práctica:

- **Hasta ~20 mil filas**: traé la página con el repositorio y pasá la lista. Es lo normal.
- **Más que eso**: paginá dentro del `IEnumerable` con un bloque iterador que pida de a mil, o
  aceptá el bloqueo si es un reporte que se corre una vez al mes.
- **CSV y XLSX** van por streaming de verdad. **El PDF no**: QuestPDF necesita conocer las filas
  para paginar, así que `PdfKit.Table` las materializa. Un export enorme se pide en xlsx o csv.

---

## 7. Errores que vas a cometer

**`DocumentFormat` no existe; es `ExportFormat`.** ClosedXML arrastra el SDK de OpenXML, cuyo
espacio de nombres raíz *es* `DocumentFormat`. El nombre obvio colisiona en todo proyecto que
además genere `.xlsx`, incluido el composition root. Por eso el enum se llama distinto.

**`using` sobre el `RenderedDocument` que devolvés.** `File(stream, …)` lo cierra ASP.NET. Si lo
envolvés vos, el stream está cerrado cuando lo van a leer.

**Enumerar `Rows` dos veces.** Es un `IEnumerable` con proyección perezosa: recorrerlo para contar
y después para escribir ejecuta la consulta dos veces. Los totales ya se acumulan en la pasada de
escritura, no hagas una tuya.

**Olvidarte de `AddDocumentRenderer`.** Falla en la primera descarga, no al arrancar, y el mensaje
dice exactamente qué falta. Dos renderers con la misma `(Key, Format)` sí revientan al levantar.

**Un `DateTime` con `Kind = Unspecified`.** Se trata como si ya estuviera en la zona del documento.
Si viene de la base, tiene que ser `DateTimeOffset` o `DateTime` con `Kind = Utc` para que la
conversión de zona corra.

**Escribir texto del usuario sin pasar por `DocumentText.Safe`.** El nombre de un titular o una
referencia de pago los escribe un cliente; una celda que arranca con `=` la ejecuta Excel al abrir
el archivo. `TabularDocument` y `SheetWriter` ya lo hacen; si escribís celdas a mano con la API de
ClosedXML, lo hacés vos.

**Formatear plata a mano.** `value.ToString("N2")` en un documento y `DocumentValues` en otro es
cómo se desincronizaron los doce documentos de la librería anterior. Usá `DocumentValueKind`.

---

## 8. Probarlo

Un renderer se prueba llamándolo directo, sin contenedor:

```csharp
[Fact]
public async Task BookingAccountPdf_genera_un_pdf_valido()
{
    var renderer = new BookingAccountPdf();
    var context = DocumentContext.ForTheme(DocumentTheme.Default);
    var data = SampleAccountDocument();          // el DTO armado a mano, sin base de datos
    using var output = new MemoryStream();

    await renderer.RenderAsync(data, context, output, CancellationToken.None);

    var bytes = output.ToArray();
    Assert.True(bytes.Length > 1000);
    Assert.Equal("%PDF"u8.ToArray(), bytes[..4]);          // es un PDF de verdad
    Assert.StartsWith("estado-cuenta-bk-2026", renderer.FileName(data, context));
}
```

Para el camino A no hace falta probar el renderer —ya está probado— sino **el armado de la tabla**:
que las columnas sean las que se esperan, que los `DocumentValueKind` sean los correctos y que los
totales estén en las columnas de plata. Eso se verifica sobre el `TabularDocument` que devuelve el
builder, sin renderizar nada.

Un CSV es el más fácil de aseverar de punta a punta, porque se lee como texto: sirve para
confirmar el escapado y los totales sin abrir un binario.

---

## 9. Checklist

Camino A — listado:

- [ ] `Documents.Abstractions` referenciado en el `.csproj` de Application
- [ ] Un archivo por caso de uso, en `Queries/`
- [ ] `DocumentValueKind` correcto en cada columna (`Money`, `Date`, …)
- [ ] Totales en las columnas de plata
- [ ] Tope de filas
- [ ] Endpoint con **el mismo permiso que ver**, devolviendo `File(...)`
- [ ] `ExportFormat` en el query string

Camino B — documento propio:

- [ ] El renderer en `*.Infrastructure/Documents/`, **nunca** en Application
- [ ] `Key` único y estable; es parte del contrato
- [ ] `FileBaseName` con algo que identifique el documento (el código de la reserva, no "documento")
- [ ] `AddDocumentRenderer<T>()` en el `DependencyInjection` del módulo
- [ ] Texto de usuario pasado por `DocumentText.Safe` si escribís celdas a mano
- [ ] Un test que verifique la cabecera mágica del archivo

Y siempre:

- [ ] `dotnet build TourismHub.slnx` en 0 warnings
- [ ] `dotnet csharpier format .`
- [ ] Abrir el archivo generado **con Excel y con un lector de PDF de verdad**. El build prueba que
      compila, no que se ve bien.

---

## 10. Lo que la librería todavía no hace

Dicho de frente, para que no lo descubras a mitad de camino:

- **No lee Excel.** No hay importador; la librería sólo escribe. Si aparece una carga masiva, el
  lector se agrega como `Documents.Spreadsheet.Import`.
- **No hay bloque de KPIs en PDF.** `SheetWriter.Kpis` existe para Excel; en PDF se dibuja a mano
  (como el `Figure` del ejemplo). Si se repite en tres documentos, subilo a `PdfKit`.
- **No hay plantillas HTML→PDF.** Todo es composición en C#.
- **No hay firma digital ni PDF/A**, que es lo que pediría una factura electrónica formal.
- **No hay tests propios** en el repo todavía: la librería se verificó con una app de humo externa
  que generó los tres formatos y comprobó cabeceras, totales y escapado. El primer módulo que la
  use debería dejar los suyos.
