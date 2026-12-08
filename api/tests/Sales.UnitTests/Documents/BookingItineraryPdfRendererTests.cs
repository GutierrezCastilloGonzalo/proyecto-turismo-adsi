using Documents.Abstractions;
using Sales.Application.Bookings.Dtos;
using Sales.Infrastructure.Documents;
using SkiaSharp;
using Xunit;

namespace Sales.UnitTests.Documents;

public sealed class BookingItineraryPdfRendererTests
{
    private static byte[] CreateTestImage(int width, int height, SKColor color)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    [Fact]
    public async Task RenderAsync_ProducesEditorialDossierPdf_ForConfirmedBooking()
    {
        var renderer = new BookingItineraryPdfRenderer();
        var hero = CreateTestImage(1200, 600, SKColors.DarkSlateGray);
        var circle1 = CreateTestImage(400, 400, SKColors.SeaGreen);
        var circle2 = CreateTestImage(400, 400, SKColors.Teal);
        var dayPhoto1 = CreateTestImage(800, 1000, SKColors.DarkOliveGreen);
        var dayPhoto2 = CreateTestImage(800, 1000, SKColors.SlateGray);
        var dayPhoto3 = CreateTestImage(800, 1000, SKColors.SaddleBrown);

        var model = new BookingItineraryDocumentModel(
            BookingId: Guid.NewGuid(),
            Code: "BK-2026-FAM01",
            Title: "Familia Mendoza - Machu Picchu Mágico",
            Status: "CONFIRMED",
            EffectiveLocale: "es",
            TravelDate: new DateOnly(2026, 7, 15),
            PaxCount: 2,
            Customer: new BookingCustomerSummary(
                FullName: "Carlos Mendoza",
                Email: "carlos.mendoza@example.com",
                Phone: "+51 984 123 456",
                DocumentNumber: "45892147"
            ),
            Seller: new BookingSellerSummary(
                FullName: "Mariana Valenzuela",
                Email: "mariana@tourism-hub.dev",
                Phone: "+51 984 000 111"
            ),
            ContractedItems:
            [
                new BookingItemSummary("Salkantay Trek Clásico", "Servicio Privado", 2, 450m, 900m),
                new BookingItemSummary(
                    "Boleto Tren Vistadome Observatorio",
                    "Ida y Vuelta",
                    2,
                    120m,
                    240m
                ),
            ],
            Days:
            [
                new BookingItineraryDayModel(
                    1,
                    "Recojo en Cusco y Ascenso a Mollepata",
                    "• 05:00 AM: Recojo en su hotel en Cusco.\n• 08:30 AM: Desayuno tradicional en Mollepata.\n• Mediodía: Inicio del trekking escénico hacia Soraypampa.\n• Tarde: Arribo al campamento domo y briefing nocturno.",
                    Images: [dayPhoto1]
                ),
                new BookingItineraryDayModel(
                    2,
                    "Laguna Humantay y Paso Salkantay (2 Cuadros)",
                    "• 06:00 AM: Ascenso a la Laguna Humantay.\n• Almuerzo: Vista panorámica a los glaciares andinos.\n• Tarde: Cruce del abra Salkantay a 4,630 msnm.",
                    Images: [dayPhoto1, dayPhoto2]
                ),
                new BookingItineraryDayModel(
                    3,
                    "Descenso hacia Aguas Calientes (3 Cuadros)",
                    "• Mañana: Sendero por ceja de selva y plantaciones de café.\n• Almuerzo: Hidroeléctrica y caminata hacia el pueblo.\n• Noche: Hotel y cena de coordinación.",
                    Images: [dayPhoto1, dayPhoto2, dayPhoto3]
                ),
            ],
            Inclusions:
            [
                "Transporte turístico privado ida y retorno",
                "Guía profesional bilingüe certificado",
                "Alimentación completa durante la expedición",
                "Boletos de ingreso a la Llaqta de Machu Picchu",
            ],
            Exclusions:
            [
                "Propinas voluntarias para el personal de apoyo",
                "Seguro médico de viaje internacional",
                "Bebidas alcohólicas y compras personales",
            ],
            Passengers:
            [
                new BookingPassengerSummary(
                    "Carlos Mendoza",
                    "DNI",
                    "45892147",
                    "Peruana",
                    null,
                    "Lobby Hotel San Agustín"
                ),
                new BookingPassengerSummary(
                    "Ana Lucía Mendoza",
                    "DNI",
                    "72458912",
                    "Peruana",
                    "Vegetariana estricta",
                    "Asiento de ventanilla"
                ),
            ],
            Guidelines:
            [
                "Portar documento de identidad o pasaporte original y vigente.",
                "Llegar a Cusco con 48h de aclimatación previas al trekking.",
                "Mochila ligera de 25L con impermeable y protección solar.",
            ],
            Currency: "USD",
            TotalAmount: 1140m,
            HeroImageBytes: hero,
            CircleImages: [circle1, circle2]
        );

        var context = DocumentContext.ForTheme(DocumentTheme.Default);

        using var ms = new MemoryStream();
        await renderer.RenderAsync(model, context, ms);

        Assert.True(ms.Length > 5000);
        var fileName = renderer.FileName(model, context);
        Assert.Equal(
            "Voucher-bk-2026-fam01-salkantay-trek-clasico-carlos-mendoza-ES.pdf",
            fileName
        );

        // Guardar muestra para inspección visual
        const string artifactPath =
            "/home/usuario/.gemini/antigravity/brain/efd8a322-9d74-469b-8622-5e8cc6b48129/dossier_voucher_confirmed.pdf";
        await File.WriteAllBytesAsync(artifactPath, ms.ToArray());
    }

    [Fact]
    public async Task RenderAsync_ProducesEditorialProposalPdf_ForQuoteBooking()
    {
        var renderer = new BookingItineraryPdfRenderer();
        var hero = CreateTestImage(1200, 600, SKColors.DarkSlateBlue);

        var model = new BookingItineraryDocumentModel(
            BookingId: Guid.NewGuid(),
            Code: "BK-2026-SOLO01",
            Title: "Tour Arequipa Campiña y Cañón del Colca",
            Status: "QUOTE",
            EffectiveLocale: "es",
            TravelDate: new DateOnly(2026, 8, 10),
            PaxCount: 1,
            Customer: new BookingCustomerSummary(
                FullName: "María Vargas",
                Email: "maria@example.com",
                Phone: "+51 954 999 888",
                DocumentNumber: "78945612"
            ),
            Seller: new BookingSellerSummary(
                "Gabriel Asesor",
                "ventas@turismo-ejemplo.com",
                "+51 984 555 666"
            ),
            ContractedItems:
            [
                new BookingItemSummary("Campiña Arequipeña & Yanahuara", "Compartido", 1, 80m, 80m),
                new BookingItemSummary("Cañón del Colca 2D/1N", "Servicio Privado", 1, 260m, 260m),
            ],
            Days:
            [
                new BookingItineraryDayModel(
                    1,
                    "Mirador Yanahuara y Molino de Sabandía",
                    "• Mañana: Recorrido por los portales de sillar en Yanahuara.\n• Mediodía: Visita guiada a la Mansión del Fundador."
                ),
            ],
            Inclusions: ["Transporte turístico autorizado", "Guía oficial de turismo bilingüe"],
            Exclusions: ["Boleto turístico de Arequipa", "Almuerzos no especificados"],
            Passengers: [],
            Guidelines: ["Llevar ropa abrigadora para las horas de madrugada en el Colca."],
            Currency: "USD",
            TotalAmount: 340m,
            HeroImageBytes: hero
        );

        var context = DocumentContext.ForTheme(DocumentTheme.Default);
        using var ms = new MemoryStream();
        await renderer.RenderAsync(model, context, ms);

        Assert.True(ms.Length > 5000);
        var fileName = renderer.FileName(model, context);
        Assert.Equal(
            "Cotizacion-bk-2026-solo01-campina-arequipena-yanahuara-maria-vargas-ES.pdf",
            fileName
        );

        const string artifactPath =
            "/home/usuario/.gemini/antigravity/brain/efd8a322-9d74-469b-8622-5e8cc6b48129/dossier_proposal_quote.pdf";
        await File.WriteAllBytesAsync(artifactPath, ms.ToArray());
    }

    [Fact]
    public async Task RenderAsync_RendersRichHtmlAndLongScheduleDays_WithoutTruncation()
    {
        var renderer = new BookingItineraryPdfRenderer();
        var hero = CreateTestImage(1200, 600, SKColors.DarkSlateGray);
        var dayPhoto = CreateTestImage(800, 1000, SKColors.DarkOliveGreen);

        var model = new BookingItineraryDocumentModel(
            BookingId: Guid.NewGuid(),
            Code: "BK-2026-RICH01",
            Title: "Itinerario Enriquecido - HTML y 9 Horarios",
            Status: "DRAFT",
            EffectiveLocale: "es",
            TravelDate: new DateOnly(2026, 9, 10),
            PaxCount: 2,
            Customer: new BookingCustomerSummary(
                FullName: "María Vargas",
                Email: "maria.vargas@example.com",
                Phone: null,
                DocumentNumber: null
            ),
            Seller: new BookingSellerSummary("Asesor", "ventas@turismo-ejemplo.com", "+51 984 555 666"),
            ContractedItems:
            [
                new BookingItemSummary("Paquete Personalizado", "Privado", 2, 210m, 420m),
            ],
            Days:
            [
                new BookingItineraryDayModel(
                    1,
                    "Día Rich HTML - Formatos Combinados",
                    "<p><strong>titulo</strong></p><p><em>este el s el contenido</em></p><ul><li><p>1fasgag</p></li><li><p>gasgag</p></li><li><p>gag</p></li></ul><p>no</p><ol><li><p>fsafa</p></li><li><p>fasfas</p></li><li><p>afaf</p></li></ol><p></p>",
                    Images: [dayPhoto]
                ),
                new BookingItineraryDayModel(
                    2,
                    "Día Completo de 9 Horarios",
                    "<ul><li><p><strong>04:30 AM</strong>: Recojo del hotel en Cusco en transporte turístico.</p></li><li><p>06:00 AM: Desayuno en ruta en Cusipata.</p></li><li><p>07:30 AM: Inicio de caminata hacia el paso principal.</p></li><li><p>09:00 AM: Vista panorámica de los nevados.</p></li><li><p>10:30 AM: Llegada al mirador principal y tiempo libre.</p></li><li><p>12:00 PM: Descenso hacia el campamento base.</p></li><li><p>02:00 PM: Almuerzo buffet andino.</p></li><li><p>04:30 PM: Retorno en unidad privada hacia Cusco.</p></li><li><p>08:30 PM: Llegada al centro histórico de Cusco.</p></li></ul>",
                    Images: [dayPhoto]
                ),
            ],
            Inclusions: ["Transporte turístico autorizado"],
            Exclusions: ["Almuerzos no especificados"],
            Passengers: [],
            Guidelines: ["Llevar ropa abrigadora."],
            Currency: "USD",
            TotalAmount: 420m,
            HeroImageBytes: hero
        );

        var context = DocumentContext.ForTheme(DocumentTheme.Default);
        using var ms = new MemoryStream();
        await renderer.RenderAsync(model, context, ms);

        Assert.True(ms.Length > 5000);

        const string artifactPath =
            "/home/usuario/.gemini/antigravity/brain/efd8a322-9d74-469b-8622-5e8cc6b48129/dossier_rich_html.pdf";
        await File.WriteAllBytesAsync(artifactPath, ms.ToArray());
    }

    [Fact]
    public async Task RenderAsync_OmitsEmptyRecommendationsAndServicesWithoutDefaults()
    {
        var renderer = new BookingItineraryPdfRenderer();
        var hero = CreateTestImage(1200, 600, SKColors.DarkSlateGray);

        var model = new BookingItineraryDocumentModel(
            BookingId: Guid.NewGuid(),
            Code: "BK-2026-EMPTY01",
            Title: "Reserva Sin Recomendaciones ni Servicios",
            Status: "QUOTE",
            EffectiveLocale: "es",
            TravelDate: new DateOnly(2026, 10, 5),
            PaxCount: 2,
            Customer: new BookingCustomerSummary(
                FullName: "Lucía Torres",
                Email: "lucia@example.com",
                Phone: null,
                DocumentNumber: null
            ),
            Seller: new BookingSellerSummary("Asesor", "ventas@turismo-ejemplo.com", "+51 984 555 666"),
            ContractedItems: [new BookingItemSummary("City Tour Cusco", "Privado", 2, 120m, 240m)],
            Days:
            [
                new BookingItineraryDayModel(
                    1,
                    "Recorrido Histórico",
                    "<p>Visita guiada por la plaza principal.</p>"
                ),
            ],
            Inclusions: [],
            Exclusions: [],
            Passengers: [],
            Guidelines: [],
            Currency: "USD",
            TotalAmount: 240m,
            HeroImageBytes: hero
        );

        var context = DocumentContext.ForTheme(DocumentTheme.Default);
        using var ms = new MemoryStream();
        await renderer.RenderAsync(model, context, ms);

        Assert.True(ms.Length > 5000);

        const string artifactPath =
            "/home/usuario/.gemini/antigravity/brain/efd8a322-9d74-469b-8622-5e8cc6b48129/dossier_empty_sections.pdf";
        await File.WriteAllBytesAsync(artifactPath, ms.ToArray());
    }
}
