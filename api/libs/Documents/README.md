# Documents

Exportar documentos en PDF, Excel y CSV. **Todavía no la usa ningún módulo**: entró sola para
poder revisar la forma antes de colgarle el primer documento.

## La idea

La librería **no modela el documento**. Modela todo lo que lo rodea.

Un PDF de voucher y uno de estado de cuenta no se parecen en nada, y un modelo declarativo de
bloques —`KpiGrid`, `DataTable`— que pretenda cubrirlos a los dos termina estorbando. Así que el
autor del documento usa la API completa del motor (QuestPDF, ClosedXML). Lo que se aísla es **el
caso de uso**, que sólo pide "dame el documento X en formato Y".

| Costura | Qué pasa |
| :--- | :--- |
| Caso de uso → documento | `IDocumentExporter`. Application **no** conoce QuestPDF ni ClosedXML. |
| Autor del documento → motor | Sin intermediarios. El renderer vive en el `*.Infrastructure` del módulo dueño. |

Lo que sí comparten los doce documentos, y es lo que la librería aporta: el tema, la cabecera y el
pie, el formato de plata y fechas, el sanitizado contra inyección de fórmulas, el sobre de salida
y la configuración del motor.

## Proyectos

| Proyecto | Depende de | Para qué |
| :--- | :--- | :--- |
| `Documents.Abstractions` | **nada** | Contratos, tema, formato de valores, modelo tabular |
| `Documents.Infrastructure` | Abstractions | Registro de renderers, tema por configuración, DI |
| `Documents.Pdf` | QuestPDF | `PdfRenderer<T>`, `PdfKit` |
| `Documents.Spreadsheet` | ClosedXML | `XlsxRenderer<T>`, `SheetWriter` |
| `Documents.Csv` | — | `CsvWriter`, RFC 4180 |

`Documents.Abstractions` no referencia **ningún** paquete a propósito. Es lo que permite que la
capa Application la use sin arrastrar un motor de render, y es la diferencia real entre una
librería y una carpeta compartida.

## Dos niveles de uso

### 1 · El atajo tabular

"Exportá esta grilla" no tiene layout variable, es el 80% de los exports y escribirlo doce veces
es absurdo. El mismo `TabularDocument` sale en los tres formatos sin tocarlo:

```csharp
var table = TabularDocument
    .From(rows, "Cuentas por cobrar")
    .Description("Reservas con saldo pendiente, por fecha de viaje.")
    .Column("Reserva", r => r.BookingCode)
    .Date("Viaje", r => r.TravelDate)
    .Money("Saldo", r => r.Balance, TabularTotal.Sum)
    .Build();

await using var file = await exporter.ExportAsync(table, ExportFormat.Xlsx, ct);
return File(file.Content, file.ContentType, file.FileName);
```

`Rows` es un `IEnumerable` que se recorre **una sola vez, mientras se escribe**: un export de 200
mil filas no se carga entero en memoria. Los totales se acumulan en esa misma pasada
(`TabularTotalsAccumulator`), porque una segunda pasada obligaría a materializar todo.

### 2 · Un documento con diseño propio

```csharp
// Billing.Infrastructure — acá sí vive QuestPDF
internal sealed class BookingAccountPdf : PdfRenderer<BookingAccountDto>
{
    public override string Key => "booking-account";

    protected override string Title(BookingAccountDto data, DocumentContext ctx) =>
        $"Estado de cuenta · {data.BookingCode}";

    protected override void Compose(IContainer content, BookingAccountDto data, DocumentContext ctx)
    {
        // layout libre: columnas, tablas anidadas, imágenes, lo que haga falta.
        // De la librería sólo salen el tema y los formateadores, y son opcionales.
    }
}
```

`PdfRenderer<T>` pone la página, el tema, la cabecera y el pie, y entrega el contenedor. **No
decide nada de adentro.** Un documento que necesite hasta la cabecera distinta implementa
`IDocumentRenderer<T>` directo y se saltea la clase base.

## Registro

```csharp
services.AddDocuments(configuration);   // exporter + tema
services.AddPdfDocuments();             // sólo los formatos que la app use
services.AddXlsxDocuments();
services.AddCsvDocuments();

// en el módulo dueño del documento
services.AddDocumentRenderer<BookingAccountPdf>();
```

Cada renderer se identifica por `(Key, Format)`. Dos renderers en la misma combinación **revientan
al levantar la app**, no en la primera descarga. Pedir una combinación que nadie registró tira
`DocumentRendererNotFoundException` diciendo qué formatos sí existen para esa clave — nunca cae en
un formato por defecto.

## Configuración

`appsettings.json` (sección `Branding` transversal para PDFs, planillas Excel, etc.):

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

Los colores pasan por `DocumentPalette.Create`, que normaliza el hex —acepta `#ABC`— y **descarta
el que no llegue a 4.5:1 de contraste sobre blanco**. Un color de marca lindo en pantalla puede
ser ilegible impreso, y ahí no hay modo oscuro que valga.

Un módulo que necesite branding por organización registra su propio `IDocumentThemeProvider` y el
de configuración queda de lado.

## Detalles que conviene conocer

**El enum se llama `ExportFormat`, no `DocumentFormat`.** ClosedXML arrastra el SDK de OpenXML,
cuyo espacio de nombres raíz *es* `DocumentFormat`: el nombre obvio colisiona en todo proyecto que
además genere `.xlsx`, incluido el composition root. Se descubrió compilando.

**El CSV usa `;` y lleva BOM.** Excel elige el separador según la configuración regional y en es-PE
espera punto y coma; con coma, el archivo se abre con todo apelmazado en la columna A. Sin BOM, los
acentos salen rotos.

**El sanitizado no toca los números.** Una celda que arranca con `=`, `+`, `-` o `@` la ejecuta
Excel al abrir el archivo, y el contenido puede venir de algo que escribió un cliente. Pero
escapar `-150.00` lo convertía en texto y rompía el total de la columna, así que un número se deja
pasar.

**El PDF tabular sí materializa las filas**, porque QuestPDF necesita conocerlas para paginar. Un
export enorme se pide en xlsx o csv.

## De dónde salió

De `libs/Documents` de `backend-hospedaje`, con estos cambios:

- Ahí `Pdf.Core` eran 19 líneas que seteaban la licencia; los PDF se componían en
  `Finance.Application` y `Procurement.Application`, **con `QuestPDF.Fluent` importado en la capa
  de aplicación**. Acá el caso de uso no ve el motor.
- La licencia se llamaba dentro de cada `Generate`, con un `Interlocked` para que no doliera. Ahora
  se fija una vez, al registrar.
- `ExcelReportComposer` devolvía la fila siguiente y el llamador llevaba el cursor
  (`row = WriteKpis(row, ...)`); un olvido y dos secciones se pisaban. Ahora el cursor es de
  `SheetWriter`.
- Cada documento traía su propio `FormatMoney` y su propio `FormatDate`, y con el tiempo dejaron de
  coincidir. Ahora `DocumentValues` es el único lugar.
- Todo devolvía `byte[]`; ahora se escribe sobre un `Stream`.
- El sanitizado rompía los números negativos.
- La paleta por defecto estaba clavada en los colores de un hotel.
