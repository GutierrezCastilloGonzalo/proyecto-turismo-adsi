using System.Globalization;
using Documents.Abstractions;
using Documents.Pdf;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RichContent;
using Sales.Application.Bookings.Dtos;
using SkiaSharp;

namespace Sales.Infrastructure.Documents;

public sealed class BookingItineraryPdfRenderer : PdfRenderer<BookingItineraryDocumentModel>
{
    public override string Key => "booking-itinerary";

    protected override float MarginCentimetres => 0f;
    protected override float BaseFontSize => 9f;

    // 5 Mosaicos Hidráulicos (Panots de Barcelona / Gaudí) en formato SVG vectorial dinámico
    private static string GetTile1Svg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 100 100" fill="none" stroke="{stroke}" stroke-width="3.2">
                <rect x="3" y="3" width="94" height="94" />
                <line x1="26" y1="3" x2="26" y2="97" />
                <line x1="74" y1="3" x2="74" y2="97" />
                <line x1="3" y1="26" x2="97" y2="26" />
                <line x1="3" y1="74" x2="97" y2="74" />
                <path d="M50 3 C62 28, 62 72, 50 97 C38 72, 38 28, 50 3 Z" />
                <path d="M3 50 C28 38, 72 38, 97 50 C72 62, 28 62, 3 50 Z" />
                <line x1="26" y1="26" x2="74" y2="74" />
                <line x1="74" y1="26" x2="26" y2="74" />
            </svg>
            """;

    private static string GetTile2Svg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 100 100" fill="none" stroke="{stroke}" stroke-width="3.2">
                <polygon points="3,3 35,3 50,18 65,3 97,3 97,24 82,36 18,36 3,24" />
                <line x1="50" y1="18" x2="50" y2="36" />
                <rect x="3" y="43" width="94" height="14" />
                <polygon points="3,97 35,97 50,82 65,97 97,97 97,76 82,64 18,64 3,76" />
                <line x1="50" y1="82" x2="50" y2="64" />
            </svg>
            """;

    private static string GetTile3Svg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 100 100" fill="none" stroke="{stroke}" stroke-width="3.2">
                <rect x="3" y="3" width="22" height="22" />
                <rect x="75" y="3" width="22" height="22" />
                <rect x="3" y="75" width="22" height="22" />
                <rect x="75" y="75" width="22" height="22" />
                <polygon points="32,3 68,3 50,36" />
                <polygon points="32,97 68,97 50,64" />
                <polygon points="3,32 3,68 36,50" />
                <polygon points="97,32 97,68 64,50" />
                <line x1="50" y1="3" x2="50" y2="36" />
                <line x1="50" y1="64" x2="50" y2="97" />
                <line x1="3" y1="50" x2="36" y2="50" />
                <line x1="64" y1="50" x2="97" y2="50" />
                <line x1="25" y1="25" x2="75" y2="75" />
                <line x1="75" y1="25" x2="25" y2="75" />
            </svg>
            """;

    private static string GetTile4Svg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 100 100" fill="none" stroke="{stroke}" stroke-width="3.2">
                <polygon points="3,3 35,3 50,20 65,3 97,3 97,24 68,42 32,42 3,24" />
                <polygon points="32,42 68,42 76,50 68,58 32,58 24,50" />
                <polygon points="3,97 35,97 50,80 65,97 97,97 97,76 68,58 32,58 3,76" />
                <line x1="50" y1="20" x2="50" y2="80" />
                <line x1="24" y1="50" x2="76" y2="50" />
            </svg>
            """;

    private static string GetTile5Svg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 100 100" fill="none" stroke="{stroke}" stroke-width="3.2">
                <rect x="3" y="3" width="20" height="20" />
                <rect x="77" y="3" width="20" height="20" />
                <rect x="3" y="77" width="20" height="20" />
                <rect x="77" y="77" width="20" height="20" />
                <rect x="32" y="3" width="15" height="22" />
                <rect x="53" y="3" width="15" height="22" />
                <rect x="32" y="75" width="15" height="22" />
                <rect x="53" y="75" width="15" height="22" />
                <rect x="3" y="32" width="22" height="15" />
                <rect x="3" y="53" width="22" height="15" />
                <rect x="75" y="32" width="22" height="15" />
                <rect x="75" y="53" width="22" height="15" />
                <polygon points="42,32 58,32 68,42 68,58 58,68 42,68 32,58 32,42" />
                <line x1="23" y1="23" x2="32" y2="42" />
                <line x1="77" y1="23" x2="68" y2="42" />
                <line x1="23" y1="77" x2="32" y2="58" />
                <line x1="77" y1="77" x2="68" y2="58" />
            </svg>
            """;

    // Elementos gráficos de la portada estilo afiche vintage / papel rasgado
    private static string GetTornTopSvg(string fill) =>
        $"""
            <svg viewBox="0 0 595 14" xmlns="http://www.w3.org/2000/svg">
                <path d="M0,7 L14,5 L28,8 L44,4 L60,7 L76,3 L92,6 L108,4 L126,8 L142,5 L160,7 L178,4 L196,8 L214,5 L232,7 L250,3 L268,6 L286,4 L304,8 L322,5 L340,7 L358,4 L376,6 L394,3 L412,7 L430,5 L448,8 L466,4 L484,7 L502,5 L520,8 L538,4 L556,7 L574,5 L595,7 L595,14 L0,14 Z" fill="{fill}" />
            </svg>
            """;

    private static string GetTornBottomSvg(string fill) =>
        $"""
            <svg viewBox="0 0 595 14" xmlns="http://www.w3.org/2000/svg">
                <path d="M0,0 L595,0 L595,7 L581,4 L565,7 L549,3 L533,6 L517,4 L499,8 L483,5 L465,7 L447,4 L429,8 L411,5 L393,7 L375,3 L357,6 L339,4 L321,8 L303,5 L285,7 L267,4 L249,6 L231,3 L213,7 L195,5 L177,8 L159,4 L141,7 L123,5 L105,8 L87,4 L69,7 L51,5 L33,8 L17,4 L0,7 Z" fill="{fill}" />
            </svg>
            """;

    private static string GetBotanicalBranchSvg(string stroke, string fill) =>
        $"""
            <svg viewBox="0 0 220 220" fill="none" stroke="{stroke}">
                <path d="M-10,165 C35,145 75,115 125,65 M65,125 C85,130 115,135 150,122 M45,140 C45,105 55,75 45,40" stroke-width="2.5" stroke-linecap="round"/>
                <path d="M98,85 C105,52 135,32 168,25 C158,60 135,82 98,85 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                <path d="M55,112 C42,78 55,42 75,18 C88,52 80,88 55,112 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                <path d="M35,130 C10,102 8,65 20,35 C42,62 48,98 35,130 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                <path d="M102,95 C135,82 168,88 195,105 C162,122 128,118 102,95 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                <path d="M68,142 C105,132 145,142 175,168 C135,182 95,172 68,142 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                <circle cx="82" cy="105" r="9" fill="{fill}" stroke-width="2"/>
                <circle cx="96" cy="112" r="9" fill="{fill}" stroke-width="2"/>
                <circle cx="75" cy="122" r="9" fill="{fill}" stroke-width="2"/>
            </svg>
            """;

    private static string GetBotanicalBranchMirroredSvg(string stroke, string fill) =>
        $"""
            <svg viewBox="0 0 220 220" fill="none" stroke="{stroke}">
                <g transform="translate(220, 0) scale(-1, 1)">
                    <path d="M-10,165 C35,145 75,115 125,65 M65,125 C85,130 115,135 150,122 M45,140 C45,105 55,75 45,40" stroke-width="2.5" stroke-linecap="round"/>
                    <path d="M98,85 C105,52 135,32 168,25 C158,60 135,82 98,85 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                    <path d="M55,112 C42,78 55,42 75,18 C88,52 80,88 55,112 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                    <path d="M35,130 C10,102 8,65 20,35 C42,62 48,98 35,130 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                    <path d="M102,95 C135,82 168,88 195,105 C162,122 128,118 102,95 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                    <path d="M68,142 C105,132 145,142 175,168 C135,182 95,172 68,142 Z" fill="{fill}" stroke-width="2.2" stroke-linejoin="round"/>
                    <circle cx="82" cy="105" r="9" fill="{fill}" stroke-width="2"/>
                    <circle cx="96" cy="112" r="9" fill="{fill}" stroke-width="2"/>
                    <circle cx="75" cy="122" r="9" fill="{fill}" stroke-width="2"/>
                </g>
            </svg>
            """;

    private static string GetAirplaneSvg(string fill) =>
        $"""
            <svg viewBox="0 0 24 24" fill="{fill}">
                <path d="M21 16v-2l-8-5V3.5c0-.83-.67-1.5-1.5-1.5S10 2.67 10 3.5V9l-8 5v2l8-2.5V19l-2 1.5V22l3.5-1 3.5 1v-1.5L13 19v-5.5l8 2.5z" />
            </svg>
            """;

    private static string GetCheckIconSvg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 24 24" fill="none" stroke="{stroke}" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round">
                <polyline points="20 6 9 17 4 12" />
            </svg>
            """;

    private static string GetCrossIconSvg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 24 24" fill="none" stroke="{stroke}" stroke-width="3" stroke-linecap="round" stroke-linejoin="round">
                <line x1="18" y1="6" x2="6" y2="18" />
                <line x1="6" y1="6" x2="18" y2="18" />
            </svg>
            """;

    private static string GetPhoneIconSvg(string fill) =>
        $"""
            <svg viewBox="0 0 24 24" fill="{fill}">
                <path d="M6.62 10.79c1.44 2.83 3.76 5.14 6.59 6.59l2.2-2.2c.27-.27.67-.36 1.02-.24 1.12.37 2.33.57 3.57.57.55 0 1 .45 1 1V20c0 .55-.45 1-1 1-9.39 0-17-7.61-17-17 0-.55.45-1 1-1h3.5c.55 0 1 .45 1 1 0 1.25.2 2.45.57 3.57.11.35.03.74-.25 1.02l-2.2 2.2z" />
            </svg>
            """;

    private static string GetChatIconSvg(string fill) =>
        $"""
            <svg viewBox="0 0 24 24" fill="{fill}">
                <path d="M15 4v7H5.17L4 12.17V4h11m1-2H3c-.55 0-1 .45-1 1v14l4-4h10c.55 0 1-.45 1-1V3c0-.55-.45-1-1-1zm5 4h-2v9H6v2c0 .55.45 1 1 1h11l4 4V7c0-.55-.45-1-1-1z" />
            </svg>
            """;

    private static string GetCalendarIconSvg(string stroke = "#FFFFFF") =>
        $"""
            <svg viewBox="0 0 24 24" fill="none" stroke="{stroke}" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                <rect x="3" y="4" width="18" height="18" rx="2" ry="2" />
                <line x1="16" y1="2" x2="16" y2="6" />
                <line x1="8" y1="2" x2="8" y2="6" />
                <line x1="3" y1="10" x2="21" y2="10" />
            </svg>
            """;

    public override string FileName(BookingItineraryDocumentModel data, DocumentContext context)
    {
        var isQuote = data.Status.Equals("QUOTE", StringComparison.OrdinalIgnoreCase);
        var prefix = isQuote ? "Cotizacion" : "Voucher";
        var code = DocumentText.Slug(data.Code, "reserva");
        var firstTour = data.ContractedItems.FirstOrDefault(x =>
            !string.IsNullOrWhiteSpace(x.TourName)
        );
        var tour = firstTour is not null
            ? $"-{DocumentText.Slug(firstTour.TourName, "tour")}"
            : string.Empty;
        var customer = !string.IsNullOrWhiteSpace(data.Customer?.FullName)
            ? $"-{DocumentText.Slug(data.Customer.FullName, "cliente")}"
            : string.Empty;
        var lang = data.EffectiveLocale.ToUpperInvariant();

        return $"{prefix}-{code}{tour}{customer}-{lang}.pdf";
    }

    protected override string FileBaseName(
        BookingItineraryDocumentModel data,
        DocumentContext context
    )
    {
        var isQuote = data.Status.Equals("QUOTE", StringComparison.OrdinalIgnoreCase);
        var prefix = isQuote ? "Cotizacion" : "Voucher";
        var code = DocumentText.Slug(data.Code, "reserva");
        var firstTour = data.ContractedItems.FirstOrDefault(x =>
            !string.IsNullOrWhiteSpace(x.TourName)
        );
        var tour = firstTour is not null
            ? $"-{DocumentText.Slug(firstTour.TourName, "tour")}"
            : string.Empty;
        var customer = !string.IsNullOrWhiteSpace(data.Customer?.FullName)
            ? $"-{DocumentText.Slug(data.Customer.FullName, "cliente")}"
            : string.Empty;

        return $"{prefix}-{code}{tour}{customer}-{data.EffectiveLocale.ToUpperInvariant()}";
    }

    protected override string Title(BookingItineraryDocumentModel data, DocumentContext context)
    {
        var isQuote = data.Status.Equals("QUOTE", StringComparison.OrdinalIgnoreCase);
        if (isQuote)
        {
            return data.EffectiveLocale == "en"
                ? "TRAVEL PROPOSAL & TOUR ITINERARY"
                : "PROPUESTA DE VIAJE & ITINERARIO COTIZADO";
        }

        return data.EffectiveLocale == "en"
            ? "OFFICIAL TRAVEL SERVICES VOUCHER & ITINERARY"
            : "VOUCHER OFICIAL & ITINERARIO DE VIAJE";
    }

    protected override string? Subtitle(BookingItineraryDocumentModel data, DocumentContext context)
    {
        var isQuote = data.Status.Equals("QUOTE", StringComparison.OrdinalIgnoreCase);
        if (isQuote)
        {
            return data.EffectiveLocale == "en"
                ? $"Travel Quote · Code: {data.Code} · {data.PaxCount} Passenger(s)"
                : $"Cotización de Viaje · Código: {data.Code} · {data.PaxCount} Pasajero(s)";
        }

        return data.EffectiveLocale == "en"
            ? $"Official Voucher · Code: {data.Code} · {data.PaxCount} Passenger(s)"
            : $"Voucher Oficial · Código: {data.Code} · {data.PaxCount} Pasajero(s)";
    }

    public override ValueTask RenderAsync(
        BookingItineraryDocumentModel data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        PdfEngine.EnsureConfigured();

        var theme = context.Theme;
        var palette = theme.Palette;
        var brandName = string.IsNullOrWhiteSpace(theme.BrandName)
            ? "Tourism Hub"
            : theme.BrandName;
        var fontFamily = RichContentPdfExtensions.ResolveBodyFontFamily(theme.FontFamily);
        var logoBytes = theme.Logo;
        var culture = context.Culture;

        var isEn = data.EffectiveLocale == "en";
        var isQuote = data.Status.Equals("QUOTE", StringComparison.OrdinalIgnoreCase);

        var heroPhoto = data.HeroImageBytes;
        var circlePhotos = data.CircleImages?.Take(3).ToList() ?? [];

        Document
            .Create(doc =>
            {
                // =========================================================================
                // 1. PÁGINA 1: PORTADA AFICHE EDITORIAL PERSONALIZADA
                // =========================================================================
                doc.Page(coverPage =>
                {
                    coverPage.Size(PageSizes.A4);
                    coverPage.PageColor(palette.Primary);
                    coverPage.Margin(0);
                    coverPage.DefaultTextStyle(s =>
                        s.FontFamily(fontFamily).FontSize(9.5f).FontColor(palette.SurfaceMuted)
                    );

                    coverPage
                        .Content()
                        .Column(col =>
                        {
                            // 1. Hero banner superior
                            col.Item()
                                .Element(c =>
                                    ComposeCoverHeroBanner(
                                        c,
                                        heroPhoto,
                                        brandName,
                                        logoBytes,
                                        isQuote,
                                        fontFamily,
                                        palette
                                    )
                                );

                            // 2. Banda de papel crema con bordes rasgados y título del paquete
                            col.Item()
                                .Element(c =>
                                    ComposeCoverTitleRibbon(
                                        c,
                                        data.Title,
                                        isQuote,
                                        isEn,
                                        fontFamily,
                                        palette
                                    )
                                );

                            // 3. Sección de fotos circulares
                            if (circlePhotos.Count > 0)
                            {
                                col.Item()
                                    .Element(c =>
                                        ComposeCircularPhotosSection(c, circlePhotos, palette)
                                    );
                            }
                            else
                            {
                                col.Item().PaddingTop(8);
                            }

                            // 4. Bloque de dedicatoria exclusiva y fichas ejecutivas del viaje
                            col.Item()
                                .Element(c =>
                                    ComposeCoverDedicationSection(
                                        c,
                                        data,
                                        isQuote,
                                        isEn,
                                        circlePhotos.Count > 0,
                                        fontFamily,
                                        culture,
                                        palette
                                    )
                                );
                        });

                    // Barra inferior con marca dinámica
                    coverPage
                        .Footer()
                        .Element(c =>
                        {
                            c.Background(palette.Secondary)
                                .PaddingVertical(5)
                                .PaddingHorizontal(20)
                                .AlignCenter()
                                .Text($"{brandName} · {data.Code} · {data.Title}")
                                .FontFamily(fontFamily)
                                .FontSize(8f)
                                .FontColor(palette.SurfaceMuted);
                        });
                });

                // =========================================================================
                // 2. ITINERARIO DÍA POR DÍA (ANTES DE INFORMACIÓN Y PRESUPUESTO)
                // =========================================================================
                foreach (var day in data.Days)
                {
                    doc.Page(dayPage =>
                    {
                        dayPage.Size(PageSizes.A4);
                        dayPage.PageColor(palette.Accent);
                        dayPage.Margin(0);
                        dayPage.DefaultTextStyle(s =>
                            s.FontFamily(fontFamily).FontSize(9.5f).FontColor(palette.Heading)
                        );

                        dayPage
                            .Header()
                            .Element(h =>
                                ComposeDayHeader(
                                    h,
                                    day.DayNumber,
                                    day.Title,
                                    isEn,
                                    fontFamily,
                                    palette
                                )
                            );

                        dayPage
                            .Content()
                            .Element(c =>
                                ComposeDayBody(
                                    c,
                                    day,
                                    data.Title,
                                    isEn,
                                    brandName,
                                    fontFamily,
                                    palette
                                )
                            );

                        dayPage
                            .Footer()
                            .Element(f =>
                                ComposeFooterSection(
                                    f,
                                    $"{brandName} · {data.Code} · {data.Title}",
                                    fontFamily,
                                    palette
                                )
                            );
                    });
                }

                // =========================================================================
                // 3. INFORMACIÓN PRÁCTICA, MANIFIESTO Y SOPORTE
                // =========================================================================
                var hasClosingInfo =
                    data.Guidelines.Count > 0
                    || data.Inclusions.Count > 0
                    || data.Exclusions.Count > 0
                    || (!isQuote && data.Passengers.Count > 0);

                if (hasClosingInfo)
                {
                    doc.Page(infoPage =>
                    {
                        infoPage.Size(PageSizes.A4);
                        infoPage.PageColor(palette.Accent);
                        infoPage.Margin(0);
                        infoPage.DefaultTextStyle(s =>
                            s.FontFamily(fontFamily).FontSize(9f).FontColor(palette.Heading)
                        );

                        infoPage
                            .Header()
                            .Element(h =>
                                ComposePageEditorialHeader(
                                    h,
                                    isEn ? "Practical Guidelines" : "Información Esencial",
                                    isQuote || data.Passengers.Count == 0
                                        ? (
                                            isEn
                                                ? "RECOMMENDATIONS, INCLUDED SERVICES & SUPPORT"
                                                : "RECOMENDACIONES, SERVICIOS & SOPORTE"
                                        )
                                        : (
                                            isEn
                                                ? "PASSENGER MANIFEST, GUIDELINES & TOURIST SUPPORT"
                                                : "MANIFIESTO DE VIAJE, RECOMENDACIONES & SOPORTE"
                                        ),
                                    data.Code,
                                    fontFamily,
                                    palette
                                )
                            );

                        infoPage
                            .Content()
                            .Element(c =>
                                ComposeClosingPageBody(
                                    c,
                                    data,
                                    isQuote,
                                    isEn,
                                    brandName,
                                    fontFamily,
                                    palette
                                )
                            );

                        infoPage
                            .Footer()
                            .Element(f =>
                                ComposeFooterSection(
                                    f,
                                    $"{brandName} · {data.Code} · {data.Title}",
                                    fontFamily,
                                    palette
                                )
                            );
                    });
                }

                // =========================================================================
                // 4. ESPECIFICACIÓN ECONÓMICA Y PRESUPUESTO DE SERVICIOS (AL FINAL DEL DOCUMENTO)
                // =========================================================================
                doc.Page(budgetPage =>
                {
                    budgetPage.Size(PageSizes.A4);
                    budgetPage.PageColor(palette.Accent);
                    budgetPage.Margin(0);
                    budgetPage.DefaultTextStyle(s =>
                        s.FontFamily(fontFamily).FontSize(9f).FontColor(palette.Heading)
                    );

                    budgetPage
                        .Header()
                        .Element(h =>
                            ComposePageEditorialHeader(
                                h,
                                isEn ? "Financial Specification" : "Especificación Económica",
                                isEn
                                    ? "ITEMIZED INVESTMENT BREAKDOWN & CONTRACTED SERVICES"
                                    : "PRESUPUESTO DETALLADO & COMPROMISO DE SERVICIOS",
                                data.Code,
                                fontFamily,
                                palette
                            )
                        );

                    budgetPage
                        .Content()
                        .Element(c =>
                            ComposeBudgetAndServicesBody(
                                c,
                                data,
                                isQuote,
                                isEn,
                                brandName,
                                includeContactSupport: !hasClosingInfo,
                                fontFamily,
                                culture,
                                palette
                            )
                        );

                    budgetPage
                        .Footer()
                        .Element(f =>
                            ComposeFooterSection(
                                f,
                                $"{brandName} · {data.Code} · {data.Title}",
                                fontFamily,
                                palette
                            )
                        );
                });
            })
            .GeneratePdf(output);

        return ValueTask.CompletedTask;
    }

    // =========================================================================
    // COMPOSICIÓN DE LA PORTADA EDITORIAL
    // =========================================================================

    private static void ComposeCoverHeroBanner(
        IContainer container,
        byte[]? heroBytes,
        string brandName,
        byte[]? logoBytes,
        bool isQuote,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container
            .Height(230)
            .Layers(layers =>
            {
                layers
                    .PrimaryLayer()
                    .Element(bg =>
                    {
                        if (heroBytes is { Length: > 0 })
                        {
                            var banner = CreateBannerImage(heroBytes, palette.Primary, 1190, 460);
                            bg.Image(banner).FitArea();
                        }
                        else
                        {
                            bg.Background(palette.Primary)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(brandName.ToUpperInvariant())
                                .FontFamily(fontFamily)
                                .FontSize(14f)
                                .Bold()
                                .FontColor(palette.SurfaceMuted);
                        }
                    });

                // Badge o Logo de la agencia superior izquierdo
                layers
                    .Layer()
                    .AlignTop()
                    .AlignLeft()
                    .CornerRadiusBottomRight(16)
                    .Background(palette.Primary)
                    .BorderBottom(1f)
                    .BorderRight(1f)
                    .BorderColor(palette.Border)
                    .PaddingVertical(6)
                    .PaddingHorizontal(14)
                    .Row(badge =>
                    {
                        if (logoBytes is { Length: > 0 })
                        {
                            badge.AutoItem().Height(20).Image(logoBytes).FitArea();
                        }
                        else
                        {
                            badge.Spacing(6);
                            badge
                                .AutoItem()
                                .Width(13)
                                .Height(13)
                                .Svg(GetAirplaneSvg(palette.SurfaceMuted));
                            badge
                                .AutoItem()
                                .AlignMiddle()
                                .Text(brandName.ToUpperInvariant())
                                .FontFamily(fontFamily)
                                .FontSize(8.5f)
                                .Bold()
                                .FontColor(palette.Surface);
                        }
                    });

                // Badge superior derecho con el estado del documento
                layers
                    .Layer()
                    .AlignTop()
                    .AlignRight()
                    .CornerRadiusBottomLeft(16)
                    .Background(isQuote ? palette.Warning : palette.Positive)
                    .BorderBottom(1f)
                    .BorderLeft(1f)
                    .BorderColor(palette.Border)
                    .PaddingVertical(6)
                    .PaddingHorizontal(14)
                    .Text(isQuote ? "COTIZACIÓN" : "CONFIRMADA")
                    .FontFamily(fontFamily)
                    .FontSize(8.5f)
                    .Bold()
                    .FontColor(palette.Surface);
            });
    }

    private static void ComposeCoverTitleRibbon(
        IContainer container,
        string packageTitle,
        bool isQuote,
        bool isEn,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item().Height(14).Svg(GetTornTopSvg(palette.SurfaceMuted));

            col.Item()
                .Background(palette.SurfaceMuted)
                .PaddingVertical(6)
                .PaddingHorizontal(20)
                .Row(row =>
                {
                    row.ConstantItem(55)
                        .AlignMiddle()
                        .Height(44)
                        .Svg(GetBotanicalBranchSvg(palette.Secondary, palette.SurfaceMuted));

                    row.RelativeItem()
                        .AlignCenter()
                        .AlignMiddle()
                        .Column(titles =>
                        {
                            var topLabel = isQuote
                                ? (isEn ? "TRAVEL PROPOSAL" : "PROPUESTA DE VIAJE")
                                : (isEn ? "TRAVEL VOUCHER" : "VOUCHER DE VIAJE");

                            titles
                                .Item()
                                .AlignCenter()
                                .Text(topLabel)
                                .FontFamily(fontFamily)
                                .FontSize(8.5f)
                                .Bold()
                                .FontColor(palette.Secondary);

                            var titleFontSize =
                                packageTitle.Length > 32
                                    ? 17f
                                    : (packageTitle.Length > 22 ? 20f : 24f);

                            titles
                                .Item()
                                .PaddingTop(2)
                                .AlignCenter()
                                .Text(packageTitle)
                                .FontFamily("Georgia")
                                .FontSize(titleFontSize)
                                .Italic()
                                .FontColor(palette.Secondary);
                        });

                    row.ConstantItem(55)
                        .AlignMiddle()
                        .Height(44)
                        .Svg(
                            GetBotanicalBranchMirroredSvg(palette.Secondary, palette.SurfaceMuted)
                        );
                });

            col.Item().Height(14).Svg(GetTornBottomSvg(palette.SurfaceMuted));
        });
    }

    private static void ComposeCircularPhotosSection(
        IContainer container,
        List<byte[]> photos,
        DocumentPalette palette
    )
    {
        if (photos.Count == 0)
            return;

        container
            .PaddingTop(4)
            .PaddingBottom(4)
            .AlignCenter()
            .Row(row =>
            {
                row.Spacing(16);
                if (photos.Count == 1)
                {
                    ComposeCircleItem(row.AutoItem(), photos[0], 84, palette);
                }
                else if (photos.Count == 2)
                {
                    ComposeCircleItem(row.AutoItem(), photos[0], 78, palette);
                    ComposeCircleItem(row.AutoItem(), photos[1], 78, palette);
                }
                else
                {
                    row.AutoItem()
                        .PaddingTop(2)
                        .Element(c => ComposeCircleItem(c, photos[0], 74, palette));
                    row.AutoItem()
                        .PaddingTop(10)
                        .Element(c => ComposeCircleItem(c, photos[1], 84, palette));
                    row.AutoItem()
                        .PaddingTop(2)
                        .Element(c => ComposeCircleItem(c, photos[2], 74, palette));
                }
            });
    }

    private static void ComposeCircleItem(
        IContainer container,
        byte[]? imageBytes,
        float size,
        DocumentPalette palette
    )
    {
        var roundBytes = imageBytes is { Length: > 0 }
            ? CreateCircularImage(imageBytes, (int)(size * 2.5f))
            : null;

        container
            .Width(size)
            .Height(size)
            .CornerRadius(size / 2f)
            .Border(3f)
            .BorderColor(palette.SurfaceMuted)
            .Element(c =>
            {
                if (roundBytes is { Length: > 0 })
                {
                    c.Image(roundBytes).FitArea();
                }
                else
                {
                    c.Background(palette.Primary)
                        .AlignCenter()
                        .AlignMiddle()
                        .Width(size * 0.45f)
                        .Height(size * 0.45f)
                        .Svg(GetTile1Svg(palette.SurfaceMuted));
                }
            });
    }

    private static void ComposeCoverDedicationSection(
        IContainer container,
        BookingItineraryDocumentModel data,
        bool isQuote,
        bool isEn,
        bool hasCircles,
        string fontFamily,
        CultureInfo culture,
        DocumentPalette palette
    )
    {
        container
            .PaddingHorizontal(36)
            .PaddingTop(hasCircles ? 8 : 20)
            .PaddingBottom(16)
            .Column(col =>
            {
                col.Spacing(12);

                col.Item()
                    .CornerRadius(10)
                    .Background(palette.SurfaceMuted)
                    .Border(1.2f)
                    .BorderColor(palette.Border)
                    .Padding(16)
                    .Column(card =>
                    {
                        card.Item()
                            .AlignCenter()
                            .Text(
                                isEn ? "PREPARED EXCLUSIVELY FOR" : "DISEÑADO EXCLUSIVAMENTE PARA"
                            )
                            .FontFamily(fontFamily)
                            .FontSize(8.5f)
                            .Bold()
                            .FontColor(palette.Secondary);

                        card.Item()
                            .PaddingTop(2)
                            .AlignCenter()
                            .Text(data.Customer?.FullName ?? "-")
                            .FontFamily("Georgia")
                            .FontSize(22f)
                            .Italic()
                            .FontColor(palette.Secondary);

                        if (!isQuote && data.PaxCount > 1)
                        {
                            card.Item()
                                .PaddingTop(2)
                                .AlignCenter()
                                .Text(
                                    isEn
                                        ? $"& Companions ({data.PaxCount} Passengers)"
                                        : $"& Acompañantes ({data.PaxCount} Pasajeros)"
                                )
                                .FontFamily(fontFamily)
                                .FontSize(9.5f)
                                .Italic()
                                .FontColor(palette.Secondary);
                        }

                        card.Item().PaddingTop(10).LineHorizontal(0.8f).LineColor(palette.Border);

                        // Ficha técnica en 4 columnas
                        card.Item()
                            .PaddingTop(10)
                            .Row(meta =>
                            {
                                meta.RelativeItem()
                                    .AlignCenter()
                                    .Column(m =>
                                    {
                                        m.Item()
                                            .Text(isEn ? "RECORD CODE" : "EXPEDIENTE")
                                            .FontFamily(fontFamily)
                                            .FontSize(7.5f)
                                            .Bold()
                                            .FontColor(palette.Secondary);
                                        m.Item()
                                            .PaddingTop(2)
                                            .Text(data.Code)
                                            .FontFamily(fontFamily)
                                            .FontSize(10f)
                                            .SemiBold()
                                            .FontColor(palette.Primary);
                                    });

                                meta.RelativeItem()
                                    .AlignCenter()
                                    .Column(m =>
                                    {
                                        m.Item()
                                            .Text(isEn ? "TRAVEL DATE" : "FECHA DE VIAJE")
                                            .FontFamily(fontFamily)
                                            .FontSize(7.5f)
                                            .Bold()
                                            .FontColor(palette.Secondary);
                                        m.Item()
                                            .PaddingTop(2)
                                            .Text(
                                                data.TravelDate?.ToString("d", culture)
                                                    ?? (isEn ? "To schedule" : "Por definir")
                                            )
                                            .FontFamily(fontFamily)
                                            .FontSize(10f)
                                            .SemiBold()
                                            .FontColor(palette.Secondary);
                                    });

                                meta.RelativeItem()
                                    .AlignCenter()
                                    .Column(m =>
                                    {
                                        m.Item()
                                            .Text(isEn ? "STATUS" : "ESTADO")
                                            .FontFamily(fontFamily)
                                            .FontSize(7.5f)
                                            .Bold()
                                            .FontColor(palette.Secondary);
                                        m.Item()
                                            .PaddingTop(2)
                                            .Text(
                                                isQuote
                                                    ? (isEn ? "Proposal" : "Cotización")
                                                    : (isEn ? "Confirmed" : "Confirmada")
                                            )
                                            .FontFamily(fontFamily)
                                            .FontSize(10f)
                                            .SemiBold()
                                            .FontColor(
                                                isQuote ? palette.Warning : palette.Positive
                                            );
                                    });

                                meta.RelativeItem()
                                    .AlignCenter()
                                    .Column(m =>
                                    {
                                        m.Item()
                                            .Text(isEn ? "SPECIALIST" : "ASESOR")
                                            .FontFamily(fontFamily)
                                            .FontSize(7.5f)
                                            .Bold()
                                            .FontColor(palette.Secondary);
                                        m.Item()
                                            .PaddingTop(2)
                                            .Text(data.Seller?.FullName ?? "-")
                                            .FontFamily(fontFamily)
                                            .FontSize(10f)
                                            .SemiBold()
                                            .FontColor(palette.Secondary);
                                    });
                            });

                        card.Item().PaddingTop(10).LineHorizontal(0.8f).LineColor(palette.Border);

                        // Barra inferior: Duración y Monto
                        card.Item()
                            .PaddingTop(10)
                            .Row(b =>
                            {
                                b.RelativeItem()
                                    .AlignMiddle()
                                    .Row(d =>
                                    {
                                        d.Spacing(6);
                                        d.AutoItem()
                                            .Width(13)
                                            .Height(13)
                                            .Svg(GetCalendarIconSvg(palette.Primary));
                                        d.AutoItem()
                                            .AlignMiddle()
                                            .Text(
                                                data.Days.Count > 0
                                                    ? (
                                                        isEn
                                                            ? $"{data.Days.Count} Days"
                                                            : $"{data.Days.Count} Días"
                                                    )
                                                    : "-"
                                            )
                                            .FontFamily(fontFamily)
                                            .FontSize(8.8f)
                                            .SemiBold()
                                            .FontColor(palette.Heading);
                                    });

                                b.AutoItem()
                                    .AlignRight()
                                    .AlignMiddle()
                                    .Row(tot =>
                                    {
                                        tot.Spacing(6);
                                        tot.AutoItem()
                                            .AlignMiddle()
                                            .Text(isEn ? "TOTAL:" : "TOTAL:")
                                            .FontFamily(fontFamily)
                                            .FontSize(8.5f)
                                            .Bold()
                                            .FontColor(palette.Secondary);

                                        tot.AutoItem()
                                            .AlignMiddle()
                                            .Text(
                                                $"{data.TotalAmount.ToString("N2", culture)} {data.Currency}"
                                            )
                                            .FontFamily(fontFamily)
                                            .FontSize(11.5f)
                                            .Bold()
                                            .FontColor(palette.Primary);
                                    });
                            });
                    });
            });
    }

    // =========================================================================
    // COMPOSICIÓN DE LA PÁGINA 2: ESPECIFICACIÓN Y PRESUPUESTO
    // =========================================================================

    private static void ComposePageEditorialHeader(
        IContainer container,
        string badgeText,
        string pageTitle,
        string code,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item()
                .PaddingTop(32)
                .PaddingBottom(12)
                .PaddingHorizontal(38)
                .Row(row =>
                {
                    row.RelativeItem()
                        .Column(h =>
                        {
                            h.Item()
                                .Text(badgeText)
                                .FontFamily("Georgia")
                                .Italic()
                                .FontSize(26f)
                                .FontColor(palette.Surface);

                            h.Item()
                                .PaddingTop(2)
                                .Text(pageTitle)
                                .FontFamily(fontFamily)
                                .FontSize(9.5f)
                                .SemiBold()
                                .FontColor(palette.Heading);
                        });

                    row.AutoItem()
                        .AlignMiddle()
                        .CornerRadius(8)
                        .Background(palette.Surface)
                        .Border(1.2f)
                        .BorderColor(palette.Border)
                        .PaddingVertical(4)
                        .PaddingHorizontal(12)
                        .Text($"REF: {code}")
                        .FontFamily(fontFamily)
                        .FontSize(9f)
                        .Bold()
                        .FontColor(palette.Heading);
                });

            col.Item().LineHorizontal(1.5f).LineColor(palette.Heading);
        });
    }

    private static void ComposeBudgetAndServicesBody(
        IContainer container,
        BookingItineraryDocumentModel data,
        bool isQuote,
        bool isEn,
        string brandName,
        bool includeContactSupport,
        string fontFamily,
        CultureInfo culture,
        DocumentPalette palette
    )
    {
        container
            .PaddingHorizontal(38)
            .PaddingVertical(16)
            .Column(col =>
            {
                col.Spacing(12);

                // 1. Cabecera resumida del titular
                col.Item()
                    .CornerRadius(8)
                    .Background(palette.Surface)
                    .Border(1f)
                    .BorderColor(palette.Border)
                    .Padding(10)
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .Column(text =>
                            {
                                text.Item()
                                    .Text(
                                        isEn
                                            ? $"Customer: {data.Customer?.FullName ?? "-"}"
                                            : $"Titular: {data.Customer?.FullName ?? "-"}"
                                    )
                                    .FontFamily("Georgia")
                                    .Italic()
                                    .FontSize(11.5f)
                                    .Bold()
                                    .FontColor(palette.Heading);

                                text.Item()
                                    .PaddingTop(2)
                                    .Text(
                                        isQuote
                                            ? (
                                                isEn
                                                    ? "Financial breakdown of requested travel services and rates."
                                                    : "Desglose económico de los servicios turísticos cotizados."
                                            )
                                            : (
                                                isEn
                                                    ? "Official summary of confirmed travel services and rates."
                                                    : "Resumen oficial de servicios turísticos contratados y tarifas."
                                            )
                                    )
                                    .FontFamily(fontFamily)
                                    .FontSize(8.5f)
                                    .FontColor(palette.Secondary);
                            });
                    });

                // 2. Tabla de Presupuesto e Inversión
                col.Item()
                    .CornerRadius(8)
                    .Background(palette.Surface)
                    .Border(1.2f)
                    .BorderColor(palette.Border)
                    .Padding(10)
                    .Column(table =>
                    {
                        table
                            .Item()
                            .Background(palette.SurfaceMuted)
                            .PaddingVertical(6)
                            .PaddingHorizontal(8)
                            .Row(th =>
                            {
                                th.RelativeItem(2.2f)
                                    .Text(isEn ? "EXPERIENCE / SERVICE" : "EXPERIENCIA / SERVICIO")
                                    .FontFamily(fontFamily)
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Secondary);

                                th.RelativeItem(1.4f)
                                    .Text(isEn ? "DETAILS / VARIANT" : "MODALIDAD / VARIANTE")
                                    .FontFamily(fontFamily)
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Secondary);

                                th.RelativeItem(0.7f)
                                    .AlignCenter()
                                    .Text(isEn ? "QTY" : "CANT.")
                                    .FontFamily(fontFamily)
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Secondary);

                                th.RelativeItem(1.1f)
                                    .AlignRight()
                                    .Text(isEn ? "UNIT PRICE" : "TARIFA UNIT.")
                                    .FontFamily(fontFamily)
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Secondary);

                                th.RelativeItem(1.2f)
                                    .AlignRight()
                                    .Text(
                                        isEn
                                            ? $"TOTAL ({data.Currency})"
                                            : $"SUBTOTAL ({data.Currency})"
                                    )
                                    .FontFamily(fontFamily)
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Secondary);
                            });

                        foreach (var item in data.ContractedItems)
                        {
                            table.Item().LineHorizontal(0.6f).LineColor(palette.Border);

                            table
                                .Item()
                                .PaddingVertical(5)
                                .PaddingHorizontal(8)
                                .Row(tr =>
                                {
                                    tr.RelativeItem(2.2f)
                                        .Text(item.TourName)
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .SemiBold()
                                        .FontColor(palette.Heading);

                                    tr.RelativeItem(1.4f)
                                        .Text(
                                            string.IsNullOrWhiteSpace(item.VariantLabel)
                                                ? "-"
                                                : item.VariantLabel
                                        )
                                        .FontFamily(fontFamily)
                                        .FontSize(8f)
                                        .FontColor(palette.Heading);

                                    tr.RelativeItem(0.7f)
                                        .AlignCenter()
                                        .Text(item.Quantity.ToString())
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .FontColor(palette.Heading);

                                    tr.RelativeItem(1.1f)
                                        .AlignRight()
                                        .Text(item.UnitPrice.ToString("N2", culture))
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .FontColor(palette.Heading);

                                    tr.RelativeItem(1.2f)
                                        .AlignRight()
                                        .Text(item.TotalPrice.ToString("N2", culture))
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .Bold()
                                        .FontColor(palette.Heading);
                                });
                        }

                        table.Item().LineHorizontal(1.2f).LineColor(palette.Heading);

                        table
                            .Item()
                            .Background(palette.SurfaceMuted)
                            .PaddingVertical(8)
                            .PaddingHorizontal(10)
                            .Row(tot =>
                            {
                                tot.RelativeItem();

                                tot.AutoItem()
                                    .AlignRight()
                                    .AlignMiddle()
                                    .Row(t =>
                                    {
                                        t.Spacing(8);
                                        t.AutoItem()
                                            .AlignMiddle()
                                            .Text(isEn ? "TOTAL INVESTMENT:" : "TOTAL PRESUPUESTO:")
                                            .FontFamily(fontFamily)
                                            .FontSize(9f)
                                            .Bold()
                                            .FontColor(palette.Secondary);

                                        t.AutoItem()
                                            .AlignMiddle()
                                            .Text(
                                                $"{data.TotalAmount.ToString("N2", culture)} {data.Currency}"
                                            )
                                            .FontFamily(fontFamily)
                                            .FontSize(14f)
                                            .Bold()
                                            .FontColor(palette.Primary);
                                    });
                            });
                    });

                // 3. Nota concisa de validez
                col.Item()
                    .CornerRadius(6)
                    .Background(palette.SurfaceMuted)
                    .Border(1f)
                    .BorderColor(palette.Border)
                    .Padding(8)
                    .Row(cond =>
                    {
                        cond.Spacing(6);
                        cond.AutoItem().Width(13).Height(13).Svg(GetChatIconSvg(palette.Secondary));

                        cond.RelativeItem()
                            .AlignMiddle()
                            .Text(
                                isQuote
                                    ? (
                                        isEn
                                            ? "Quote validity: 7 calendar days. Rates subject to availability until deposit."
                                            : "Vigencia: 7 días calendario. Tarifas sujetas a disponibilidad hasta abono de reserva."
                                    )
                                    : (
                                        isEn
                                            ? "Confirmed voucher: Services guaranteed according to itinerary."
                                            : "Voucher confirmado: Servicios garantizados según itinerario."
                                    )
                            )
                            .FontFamily(fontFamily)
                            .FontSize(8f)
                            .FontColor(palette.Secondary);
                    });

                if (includeContactSupport)
                {
                    ComposeContactSupportRow(col, data, isEn, brandName, fontFamily, palette);
                }
            });
    }

    // =========================================================================
    // COMPOSICIÓN DEL ITINERARIO DÍA POR DÍA (VENTANA EN ARCO & TIMELINE)
    // =========================================================================

    private static void ComposeDayHeader(
        IContainer container,
        int dayNumber,
        string dayTitle,
        bool isEn,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item()
                .PaddingTop(34)
                .PaddingBottom(14)
                .PaddingHorizontal(38)
                .Column(h =>
                {
                    h.Item()
                        .Row(row =>
                        {
                            row.AutoItem()
                                .Text(isEn ? $"Day {dayNumber:00}" : $"Día {dayNumber:00}")
                                .FontFamily("Georgia")
                                .Italic()
                                .FontSize(30f)
                                .FontColor(palette.Surface);

                            row.RelativeItem()
                                .AlignMiddle()
                                .PaddingLeft(18)
                                .LineHorizontal(1.5f)
                                .LineColor(palette.Heading);
                        });

                    h.Item()
                        .PaddingTop(5)
                        .Text(dayTitle)
                        .FontFamily(fontFamily)
                        .FontSize(15.5f)
                        .LineHeight(1.25f)
                        .SemiBold()
                        .FontColor(palette.Heading);
                });

            col.Item().LineHorizontal(1.5f).LineColor(palette.Heading);
        });
    }

    private static void ComposeDayBody(
        IContainer container,
        BookingItineraryDayModel day,
        string packageTitle,
        bool isEn,
        string brandName,
        string fontFamily,
        DocumentPalette palette
    )
    {
        var activeBlocks = ItineraryActivityParser.Parse(day.Description, isEn);
        var typo = RichContentPdfExtensions.GetItineraryTypography(activeBlocks.Count);

        var dayPhotos = (
            day.Images is { Count: > 0 }
                ? day.Images
                : (
                    day.MainImageBytes is { Length: > 0 }
                        ? [day.MainImageBytes]
                        : (IReadOnlyList<byte[]>)[]
                )
        )
            .Take(3)
            .ToList();

        container
            .PaddingHorizontal(38)
            .PaddingVertical(typo.BodyVerticalPadding)
            .Row(row =>
            {
                row.ConstantItem(225)
                    .Column(left =>
                    {
                        ComposeDayPictures(
                            left,
                            dayPhotos,
                            day.Title,
                            brandName,
                            fontFamily,
                            palette
                        );
                    });

                row.RelativeItem()
                    .PaddingLeft(28)
                    .Column(right =>
                    {
                        right.Spacing(typo.BlockSpacing);
                        foreach (var block in activeBlocks)
                        {
                            right.RenderItinerarySectionBlock(
                                block,
                                typo,
                                fontFamily,
                                palette.Surface,
                                palette.Heading,
                                palette.Secondary
                            );
                        }
                    });
            });
    }

    private static void ComposeDayPictures(
        ColumnDescriptor left,
        IReadOnlyList<byte[]> photos,
        string caption,
        string brandName,
        string fontFamily,
        DocumentPalette palette
    )
    {
        const float totalWidth = 220f;
        const float totalHeight = 325f;
        const float radius = 8f;

        if (photos.Count == 0)
        {
            left.Item()
                .AlignCenter()
                .Width(totalWidth)
                .Height(totalHeight)
                .Border(1.5f)
                .BorderColor(palette.Surface)
                .CornerRadius(radius)
                .Background(palette.Primary)
                .AlignCenter()
                .AlignMiddle()
                .Padding(18)
                .Column(c =>
                {
                    c.Item().AlignCenter().Width(54).Height(54).Svg(GetTile5Svg(palette.Surface));
                    c.Item()
                        .PaddingTop(16)
                        .AlignCenter()
                        .Text(brandName.ToUpperInvariant())
                        .FontFamily(fontFamily)
                        .FontSize(9f)
                        .Bold()
                        .FontColor(palette.Surface);
                    c.Item()
                        .PaddingTop(8)
                        .AlignCenter()
                        .Text(caption)
                        .FontFamily(fontFamily)
                        .FontSize(10.5f)
                        .Italic()
                        .FontColor(palette.Surface);
                });
            return;
        }

        if (photos.Count == 1)
        {
            var rounded = CreateRoundedImage(photos[0], 550, 812, 20f);
            left.Item()
                .AlignCenter()
                .Width(totalWidth)
                .Height(totalHeight)
                .Border(1.5f)
                .BorderColor(palette.Surface)
                .CornerRadius(radius)
                .Image(rounded)
                .FitArea();
            return;
        }

        if (photos.Count == 2)
        {
            // 2 cuadros rectangulares iguales apilados simétricamente
            const float itemHeight = 157f; // 157 + 11 + 157 = 325
            left.Item()
                .Column(c =>
                {
                    c.Spacing(11);
                    foreach (var p in photos.Take(2))
                    {
                        var rounded = CreateRoundedImage(p, 550, 392, 20f);
                        c.Item()
                            .AlignCenter()
                            .Width(totalWidth)
                            .Height(itemHeight)
                            .Border(1.5f)
                            .BorderColor(palette.Surface)
                            .CornerRadius(radius)
                            .Image(rounded)
                            .FitArea();
                    }
                });
            return;
        }

        // 3 cuadros: 1 panorámico superior + 2 cuadros inferiores en cuadrícula
        // 165 + 10 + 150 = 325 de altura total
        left.Item()
            .Column(c =>
            {
                c.Spacing(10);

                var topRounded = CreateRoundedImage(photos[0], 550, 412, 20f);
                c.Item()
                    .AlignCenter()
                    .Width(totalWidth)
                    .Height(165)
                    .Border(1.5f)
                    .BorderColor(palette.Surface)
                    .CornerRadius(radius)
                    .Image(topRounded)
                    .FitArea();

                c.Item()
                    .Row(row =>
                    {
                        row.Spacing(10);
                        for (var i = 1; i <= 2 && i < photos.Count; i++)
                        {
                            var bottomRounded = CreateRoundedImage(photos[i], 262, 375, 20f);
                            row.RelativeItem()
                                .Height(150)
                                .Border(1.5f)
                                .BorderColor(palette.Surface)
                                .CornerRadius(radius)
                                .Image(bottomRounded)
                                .FitArea();
                        }
                    });
            });
    }

    // =========================================================================
    // COMPOSICIÓN DE LA PÁGINA DE INFORMACIÓN, MANIFIESTO Y SOPORTE
    // =========================================================================

    private static void ComposeClosingPageBody(
        IContainer container,
        BookingItineraryDocumentModel data,
        bool isQuote,
        bool isEn,
        string brandName,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container
            .PaddingHorizontal(38)
            .PaddingVertical(14)
            .Column(col =>
            {
                col.Spacing(12);

                // 1. Recomendaciones registradas en la reserva (no se muestra nada si no existen)
                if (data.Guidelines.Count > 0)
                {
                    col.Item()
                        .CornerRadius(8)
                        .Background(palette.Surface)
                        .Border(1.2f)
                        .BorderColor(palette.Border)
                        .Padding(12)
                        .Column(rec =>
                        {
                            rec.Item()
                                .Row(h =>
                                {
                                    h.AutoItem()
                                        .CornerRadius(4)
                                        .Background(palette.Primary)
                                        .PaddingVertical(2)
                                        .PaddingHorizontal(8)
                                        .Text(isEn ? "RECOMMENDATIONS" : "RECOMENDACIONES DE VIAJE")
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .Bold()
                                        .FontColor(palette.Surface);
                                });

                            rec.Item().PaddingTop(8);
                            rec.Spacing(5);

                            foreach (var g in data.Guidelines)
                            {
                                rec.Item()
                                    .Row(r =>
                                    {
                                        r.ConstantItem(12)
                                            .Height(12)
                                            .AlignMiddle()
                                            .CornerRadius(6)
                                            .Background(palette.Primary)
                                            .Padding(2.5f)
                                            .Svg(GetCheckIconSvg(palette.Surface));

                                        r.RelativeItem()
                                            .PaddingLeft(6)
                                            .AlignMiddle()
                                            .Text(g)
                                            .FontFamily(fontFamily)
                                            .FontSize(8.5f)
                                            .LineHeight(1.35f)
                                            .FontColor(palette.Heading);
                                    });
                            }
                        });
                }

                // 2. Incluidos y No Incluidos después de las recomendaciones (solo los que tengan registros reales)
                if (data.Inclusions.Count > 0 || data.Exclusions.Count > 0)
                {
                    col.Item()
                        .Row(boxes =>
                        {
                            boxes.Spacing(12);

                            if (data.Inclusions.Count > 0)
                            {
                                ComposeServiceScopeCard(
                                    boxes.RelativeItem(),
                                    isEn ? "WHAT'S INCLUDED" : "LO QUE INCLUYE SU RESERVA",
                                    data.Inclusions,
                                    isInclusion: true,
                                    fontFamily,
                                    palette
                                );
                            }

                            if (data.Exclusions.Count > 0)
                            {
                                ComposeServiceScopeCard(
                                    boxes.RelativeItem(),
                                    isEn ? "NOT INCLUDED" : "NO INCLUIDO",
                                    data.Exclusions,
                                    isInclusion: false,
                                    fontFamily,
                                    palette
                                );
                            }
                        });
                }

                // 3. Manifiesto de Pasajeros Registrados (solo para reservas confirmadas con pasajeros)
                if (!isQuote && data.Passengers.Count > 0)
                {
                    col.Item()
                        .CornerRadius(8)
                        .Background(palette.Surface)
                        .Border(1.2f)
                        .BorderColor(palette.Border)
                        .Padding(12)
                        .Column(roster =>
                        {
                            roster
                                .Item()
                                .Row(h =>
                                {
                                    h.AutoItem()
                                        .CornerRadius(4)
                                        .Background(palette.Positive)
                                        .PaddingVertical(2)
                                        .PaddingHorizontal(8)
                                        .Text(
                                            isEn
                                                ? "PASSENGER MANIFEST"
                                                : "MANIFIESTO DE PASAJEROS REGISTRADOS"
                                        )
                                        .FontFamily(fontFamily)
                                        .FontSize(8.5f)
                                        .Bold()
                                        .FontColor(palette.Surface);
                                });

                            roster.Item().PaddingTop(6);

                            roster
                                .Item()
                                .Background(palette.SurfaceMuted)
                                .PaddingVertical(4)
                                .PaddingHorizontal(8)
                                .Row(th =>
                                {
                                    th.RelativeItem(2.2f)
                                        .Text(isEn ? "PASSENGER NAME" : "NOMBRE DEL VIAJERO")
                                        .FontFamily(fontFamily)
                                        .FontSize(7.5f)
                                        .Bold()
                                        .FontColor(palette.Secondary);

                                    th.RelativeItem(1.4f)
                                        .Text(isEn ? "DOCUMENT" : "DOCUMENTO")
                                        .FontFamily(fontFamily)
                                        .FontSize(7.5f)
                                        .Bold()
                                        .FontColor(palette.Secondary);

                                    th.RelativeItem(1.2f)
                                        .Text(isEn ? "NATIONALITY" : "NACIONALIDAD")
                                        .FontFamily(fontFamily)
                                        .FontSize(7.5f)
                                        .Bold()
                                        .FontColor(palette.Secondary);

                                    th.RelativeItem(1.8f)
                                        .Text(isEn ? "NOTES / PICK-UP" : "NOTAS / RECOJO")
                                        .FontFamily(fontFamily)
                                        .FontSize(7.5f)
                                        .Bold()
                                        .FontColor(palette.Secondary);
                                });

                            foreach (var p in data.Passengers)
                            {
                                roster.Item().LineHorizontal(0.5f).LineColor(palette.Border);

                                roster
                                    .Item()
                                    .PaddingVertical(4)
                                    .PaddingHorizontal(8)
                                    .Row(tr =>
                                    {
                                        tr.RelativeItem(2.2f)
                                            .Text(p.FullName)
                                            .FontFamily(fontFamily)
                                            .FontSize(8f)
                                            .SemiBold()
                                            .FontColor(palette.Heading);

                                        var docText = !string.IsNullOrWhiteSpace(p.DocumentNumber)
                                            ? $"{p.DocumentType} {p.DocumentNumber}".Trim()
                                            : "-";

                                        tr.RelativeItem(1.4f)
                                            .Text(docText)
                                            .FontFamily(fontFamily)
                                            .FontSize(7.8f)
                                            .FontColor(palette.Heading);

                                        tr.RelativeItem(1.2f)
                                            .Text(p.Nationality ?? "-")
                                            .FontFamily(fontFamily)
                                            .FontSize(7.8f)
                                            .FontColor(palette.Heading);

                                        var noteText =
                                            p.SpecialNotes ?? p.DietaryRestrictions ?? "-";

                                        tr.RelativeItem(1.8f)
                                            .Text(noteText)
                                            .FontFamily(fontFamily)
                                            .FontSize(7.8f)
                                            .FontColor(palette.Heading);
                                    });
                            }
                        });
                }

                // 3. Tarjeta de Contacto y Asistencia (con datos reales del asesor y la marca)
                ComposeContactSupportRow(col, data, isEn, brandName, fontFamily, palette);
            });
    }

    private static void ComposeContactSupportRow(
        ColumnDescriptor col,
        BookingItineraryDocumentModel data,
        bool isEn,
        string brandName,
        string fontFamily,
        DocumentPalette palette
    )
    {
        col.Item()
            .Row(contactRow =>
            {
                contactRow.Spacing(12);

                // Asesor Responsable
                contactRow
                    .RelativeItem()
                    .CornerRadius(8)
                    .Background(palette.SurfaceMuted)
                    .Border(1f)
                    .BorderColor(palette.Border)
                    .Padding(10)
                    .Column(seller =>
                    {
                        seller
                            .Item()
                            .Text(isEn ? "ASSIGNED TRAVEL ADVISOR" : "ASESOR DE VIAJES ASIGNADO")
                            .FontFamily(fontFamily)
                            .FontSize(7.5f)
                            .Bold()
                            .FontColor(palette.Secondary);

                        seller
                            .Item()
                            .PaddingTop(2)
                            .Text(data.Seller?.FullName ?? "-")
                            .FontFamily("Georgia")
                            .Italic()
                            .FontSize(11f)
                            .Bold()
                            .FontColor(palette.Heading);

                        if (!string.IsNullOrWhiteSpace(data.Seller?.Phone))
                        {
                            seller
                                .Item()
                                .PaddingTop(4)
                                .Row(p =>
                                {
                                    p.Spacing(4);
                                    p.AutoItem()
                                        .Width(10)
                                        .Height(10)
                                        .Svg(GetPhoneIconSvg(palette.Primary));
                                    p.RelativeItem()
                                        .Text(data.Seller.Phone)
                                        .FontFamily(fontFamily)
                                        .FontSize(7.8f)
                                        .FontColor(palette.Heading);
                                });
                        }

                        if (!string.IsNullOrWhiteSpace(data.Seller?.Email))
                        {
                            seller
                                .Item()
                                .PaddingTop(2)
                                .Row(e =>
                                {
                                    e.Spacing(4);
                                    e.AutoItem()
                                        .Width(10)
                                        .Height(10)
                                        .Svg(GetChatIconSvg(palette.Secondary));
                                    e.RelativeItem()
                                        .Text(data.Seller.Email)
                                        .FontFamily(fontFamily)
                                        .FontSize(7.8f)
                                        .FontColor(palette.Heading);
                                });
                        }
                    });

                // Atención y Consultas
                contactRow
                    .RelativeItem()
                    .CornerRadius(8)
                    .Background(palette.SurfaceMuted)
                    .Border(1f)
                    .BorderColor(palette.Border)
                    .Padding(10)
                    .Column(ops =>
                    {
                        ops.Item()
                            .Text(isEn ? "CUSTOMER SUPPORT" : "ATENCIÓN & CONSULTAS")
                            .FontFamily(fontFamily)
                            .FontSize(7.5f)
                            .Bold()
                            .FontColor(palette.Secondary);

                        ops.Item()
                            .PaddingTop(2)
                            .Text(brandName)
                            .FontFamily("Georgia")
                            .Italic()
                            .FontSize(11f)
                            .Bold()
                            .FontColor(palette.Heading);

                        if (!string.IsNullOrWhiteSpace(data.Seller?.Phone))
                        {
                            ops.Item()
                                .PaddingTop(4)
                                .Row(p =>
                                {
                                    p.Spacing(4);
                                    p.AutoItem()
                                        .Width(10)
                                        .Height(10)
                                        .Svg(GetPhoneIconSvg(palette.Primary));
                                    p.RelativeItem()
                                        .Text(data.Seller.Phone)
                                        .FontFamily(fontFamily)
                                        .FontSize(7.8f)
                                        .FontColor(palette.Heading);
                                });
                        }

                        if (!string.IsNullOrWhiteSpace(data.Seller?.Email))
                        {
                            ops.Item()
                                .PaddingTop(2)
                                .Row(w =>
                                {
                                    w.Spacing(4);
                                    w.AutoItem()
                                        .Width(10)
                                        .Height(10)
                                        .Svg(GetChatIconSvg(palette.Secondary));
                                    w.RelativeItem()
                                        .Text(data.Seller.Email)
                                        .FontFamily(fontFamily)
                                        .FontSize(7.8f)
                                        .FontColor(palette.Heading);
                                });
                        }
                    });
            });
    }

    private static void ComposeServiceScopeCard(
        IContainer container,
        string badgeTitle,
        IReadOnlyList<string> items,
        bool isInclusion,
        string fontFamily,
        DocumentPalette palette
    )
    {
        var accentColor = isInclusion ? palette.Positive : palette.Secondary;

        container
            .CornerRadius(8)
            .Background(palette.Surface)
            .Border(1f)
            .BorderColor(palette.Border)
            .Padding(10)
            .Column(card =>
            {
                card.Item()
                    .Row(h =>
                    {
                        h.AutoItem()
                            .CornerRadius(4)
                            .Background(accentColor)
                            .PaddingVertical(2)
                            .PaddingHorizontal(8)
                            .Row(r =>
                            {
                                r.Spacing(4);
                                r.AutoItem()
                                    .Width(8)
                                    .Height(8)
                                    .AlignMiddle()
                                    .Svg(
                                        isInclusion
                                            ? GetCheckIconSvg(palette.Surface)
                                            : GetCrossIconSvg(palette.Surface)
                                    );
                                r.AutoItem()
                                    .AlignMiddle()
                                    .Text(badgeTitle)
                                    .FontFamily(fontFamily)
                                    .FontSize(7.8f)
                                    .Bold()
                                    .FontColor(palette.Surface);
                            });
                    });

                card.Item().PaddingTop(6);
                card.Spacing(4.5f);

                foreach (var entry in items)
                {
                    card.Item()
                        .Row(r =>
                        {
                            r.ConstantItem(12)
                                .Height(12)
                                .AlignMiddle()
                                .CornerRadius(6)
                                .Background(accentColor)
                                .Padding(isInclusion ? 2f : 2.5f)
                                .Svg(
                                    isInclusion
                                        ? GetCheckIconSvg(palette.Surface)
                                        : GetCrossIconSvg(palette.Surface)
                                );

                            r.RelativeItem()
                                .PaddingLeft(6)
                                .AlignMiddle()
                                .Text(entry)
                                .FontFamily(fontFamily)
                                .FontSize(8.2f)
                                .LineHeight(1.3f)
                                .FontColor(palette.Heading);
                        });
                }
            });
    }

    // =========================================================================
    // FOOTER & MOSAICOS
    // =========================================================================

    private static void ComposeFooterSection(
        IContainer container,
        string footerText,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item().Element(c => ComposeMosaicSection(c, palette));
            col.Item().Element(c => ComposePosterFooter(c, footerText, fontFamily, palette));
        });
    }

    private static void ComposeMosaicSection(IContainer container, DocumentPalette palette)
    {
        container
            .PaddingTop(4)
            .PaddingBottom(12)
            .AlignCenter()
            .Width(380)
            .Row(row =>
            {
                row.Spacing(12);
                row.RelativeItem().Height(44).Svg(GetTile1Svg(palette.Surface));
                row.RelativeItem().Height(44).Svg(GetTile2Svg(palette.Surface));
                row.RelativeItem().Height(44).Svg(GetTile3Svg(palette.Surface));
                row.RelativeItem().Height(44).Svg(GetTile4Svg(palette.Surface));
                row.RelativeItem().Height(44).Svg(GetTile5Svg(palette.Surface));
            });
    }

    private static void ComposePosterFooter(
        IContainer container,
        string footerText,
        string fontFamily,
        DocumentPalette palette
    )
    {
        container
            .Background(palette.Secondary)
            .BorderTop(1.5f)
            .BorderBottom(1.5f)
            .BorderColor(palette.Heading)
            .PaddingVertical(5)
            .PaddingHorizontal(20)
            .AlignCenter()
            .Text(footerText)
            .FontFamily(fontFamily)
            .FontSize(8.5f)
            .SemiBold()
            .FontColor(palette.SurfaceMuted);
    }

    // =========================================================================
    // SKIASHARP HELPERS (ROUNDED, BANNER, CIRCULAR)
    // =========================================================================

    private static byte[] CreateRoundedImage(
        byte[] imageBytes,
        int targetWidth,
        int targetHeight,
        float cornerRadius = 20f
    )
    {
        try
        {
            using var srcBitmap = SKBitmap.Decode(imageBytes);
            if (srcBitmap is null)
                return imageBytes;

            var info = new SKImageInfo(
                targetWidth,
                targetHeight,
                SKColorType.Rgba8888,
                SKAlphaType.Premul
            );
            using var surface = SKSurface.Create(info);
            if (surface is null)
                return imageBytes;

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            using var path = new SKPath();
            path.AddRoundRect(
                new SKRect(0, 0, targetWidth, targetHeight),
                cornerRadius,
                cornerRadius
            );

            canvas.ClipPath(path, SKClipOperation.Intersect, antialias: true);

            var scale = Math.Max(
                (float)targetWidth / srcBitmap.Width,
                (float)targetHeight / srcBitmap.Height
            );
            var drawWidth = srcBitmap.Width * scale;
            var drawHeight = srcBitmap.Height * scale;
            var offsetX = (targetWidth - drawWidth) / 2.0f;
            var offsetY = (targetHeight - drawHeight) / 2.0f;

            var destRect = new SKRect(offsetX, offsetY, offsetX + drawWidth, offsetY + drawHeight);
            using var paint = new SKPaint { IsAntialias = true };
            using var skImage = SKImage.FromBitmap(srcBitmap);
            canvas.DrawImage(skImage, destRect, new SKSamplingOptions(SKFilterMode.Linear), paint);
            canvas.Flush();

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 95);
            return data.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CreateRoundedImage ERROR] {ex.Message}");
            return imageBytes;
        }
    }

    private static byte[] CreateBannerImage(
        byte[] imageBytes,
        string tintHex,
        int targetWidth = 1190,
        int targetHeight = 440
    )
    {
        try
        {
            using var srcBitmap = SKBitmap.Decode(imageBytes);
            if (srcBitmap is null)
                return imageBytes;

            var info = new SKImageInfo(
                targetWidth,
                targetHeight,
                SKColorType.Rgba8888,
                SKAlphaType.Premul
            );
            using var surface = SKSurface.Create(info);
            if (surface is null)
                return imageBytes;

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            var scale = Math.Max(
                (float)targetWidth / srcBitmap.Width,
                (float)targetHeight / srcBitmap.Height
            );
            var drawWidth = srcBitmap.Width * scale;
            var drawHeight = srcBitmap.Height * scale;
            var offsetX = (targetWidth - drawWidth) / 2.0f;
            var offsetY = (targetHeight - drawHeight) / 2.0f;

            var destRect = new SKRect(offsetX, offsetY, offsetX + drawWidth, offsetY + drawHeight);
            using var paint = new SKPaint { IsAntialias = true };
            using var skImage = SKImage.FromBitmap(srcBitmap);
            canvas.DrawImage(skImage, destRect, new SKSamplingOptions(SKFilterMode.Linear), paint);

            if (SKColor.TryParse(tintHex, out var tintColor))
            {
                using var tintPaint = new SKPaint
                {
                    Color = tintColor.WithAlpha(38),
                    Style = SKPaintStyle.Fill,
                };
                canvas.DrawRect(new SKRect(0, 0, targetWidth, targetHeight), tintPaint);
            }

            canvas.Flush();

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 92);
            return data.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CreateBannerImage ERROR] {ex}");
            return imageBytes;
        }
    }

    private static byte[] CreateCircularImage(byte[] imageBytes, int size = 260)
    {
        try
        {
            using var srcBitmap = SKBitmap.Decode(imageBytes);
            if (srcBitmap is null)
                return imageBytes;

            var info = new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info);
            if (surface is null)
                return imageBytes;

            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            using var path = new SKPath();
            path.AddCircle(size / 2.0f, size / 2.0f, size / 2.0f);
            canvas.ClipPath(path, SKClipOperation.Intersect, antialias: true);

            var scale = Math.Max((float)size / srcBitmap.Width, (float)size / srcBitmap.Height);
            var drawWidth = srcBitmap.Width * scale;
            var drawHeight = srcBitmap.Height * scale;
            var offsetX = (size - drawWidth) / 2.0f;
            var offsetY = (size - drawHeight) / 2.0f;

            var destRect = new SKRect(offsetX, offsetY, offsetX + drawWidth, offsetY + drawHeight);
            using var paint = new SKPaint { IsAntialias = true };
            using var skImage = SKImage.FromBitmap(srcBitmap);
            canvas.DrawImage(skImage, destRect, new SKSamplingOptions(SKFilterMode.Linear), paint);
            canvas.Flush();

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 95);
            return data.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CreateCircularImage ERROR] {ex}");
            return imageBytes;
        }
    }

    protected override void Compose(
        IContainer content,
        BookingItineraryDocumentModel data,
        DocumentContext context
    )
    {
        // Implementación requerida por PdfRenderer base. El renderizado real se realiza en RenderAsync.
    }
}
