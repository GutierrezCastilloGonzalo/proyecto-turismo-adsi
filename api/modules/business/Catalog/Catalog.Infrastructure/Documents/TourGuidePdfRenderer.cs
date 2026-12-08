using Catalog.Application.Itineraries.Dtos;
using Documents.Abstractions;
using Documents.Pdf;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RichContent;
using SkiaSharp;

namespace Catalog.Infrastructure.Documents;

public sealed class TourGuidePdfRenderer : PdfRenderer<TourGuideDocumentModel>
{
    public override string Key => "tour-guide";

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
            <svg viewBox="0 0 24 24" fill="none" stroke="{stroke}" stroke-width="3.2" stroke-linecap="round" stroke-linejoin="round">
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

    public override string FileName(TourGuideDocumentModel data, DocumentContext context)
    {
        var slug = DocumentText.Slug(data.TourTitle, "tour");
        var duration = data.TotalDays > 0 ? $"-{data.TotalDays}D{data.TotalNights}N" : string.Empty;
        var lang = data.EffectiveLocale.ToUpperInvariant();
        return $"Guia-Tour-{slug}{duration}-{lang}.pdf";
    }

    protected override string FileBaseName(TourGuideDocumentModel data, DocumentContext context) =>
        $"Guia-Tour-{DocumentText.Slug(data.TourTitle, "tour")}-{data.EffectiveLocale.ToUpperInvariant()}";

    protected override string Title(TourGuideDocumentModel data, DocumentContext context) =>
        data.TourTitle;

    protected override string? Subtitle(TourGuideDocumentModel data, DocumentContext context) =>
        data.EffectiveLocale == "en"
            ? $"Official Travel Brochure · {data.TotalDays} Days / {data.TotalNights} Nights"
            : $"Guía Turística Oficial · {data.TotalDays} Días / {data.TotalNights} Noches";

    public override ValueTask RenderAsync(
        TourGuideDocumentModel data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        PdfEngine.EnsureConfigured();

        var palette = context.Theme.Palette;
        var brandName = context.Theme.BrandName;
        var isEn = data.EffectiveLocale == "en";

        // Recolectar fotos disponibles para la portada: hero + hasta 3 secundarias
        var allTourPhotos = new List<TourGuideImageModel>();
        if (data.Images is { Count: > 0 })
        {
            allTourPhotos.AddRange(data.Images.Where(i => i.ImageBytes is { Length: > 0 }));
        }
        if (allTourPhotos.Count < 4)
        {
            foreach (var d in data.Days)
            {
                if (d.Images is { Count: > 0 })
                {
                    foreach (var img in d.Images.Where(i => i.ImageBytes is { Length: > 0 }))
                    {
                        if (!string.IsNullOrWhiteSpace(img.Url))
                        {
                            if (!allTourPhotos.Any(x => x.Url == img.Url))
                            {
                                allTourPhotos.Add(img);
                            }
                        }
                        else
                        {
                            allTourPhotos.Add(img);
                        }

                        if (allTourPhotos.Count >= 4)
                            break;
                    }
                }

                if (allTourPhotos.Count >= 4)
                    break;
            }
        }

        var heroPhoto = allTourPhotos.FirstOrDefault();
        var circlePhotos = allTourPhotos.Skip(1).Take(3).ToList();

        Document
            .Create(doc =>
            {
                // 1. PÁGINA 1: PORTADA AFICHE PROMOCIONAL (ESTILO FLYER EDITORIAL / PAPEL RASGADO)
                doc.Page(coverPage =>
                {
                    coverPage.Size(PageSizes.A4);
                    coverPage.PageColor(palette.Primary);
                    coverPage.Margin(0);
                    coverPage.DefaultTextStyle(s =>
                        s.FontFamily("Lato").FontSize(9.5f).FontColor(palette.SurfaceMuted)
                    );

                    coverPage
                        .Content()
                        .Column(col =>
                        {
                            // 1. Sección Superior: Foto hero de fondo + Logo badge
                            col.Item()
                                .Element(c =>
                                    ComposeCoverHeroBanner(
                                        c,
                                        heroPhoto?.ImageBytes,
                                        brandName,
                                        palette
                                    )
                                );

                            // 2. Sección Central: Banda de papel crema con bordes rasgados y título
                            col.Item()
                                .Element(c =>
                                    ComposeCoverTitleRibbon(c, data.TourTitle, isEn, palette)
                                );

                            // 3. Sección de Fotos Circulares (0 a 3 fotos según disponibilidad)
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

                            // 4. Sección Inferior: Descripción, ¿Qué incluye? y Caja de Duración/Contacto
                            col.Item()
                                .Element(c =>
                                    ComposeCoverLowerSection(
                                        c,
                                        data,
                                        context,
                                        isEn,
                                        circlePhotos.Count > 0,
                                        palette
                                    )
                                );
                        });

                    // Barra inferior sutil con el sitio web
                    coverPage
                        .Footer()
                        .Element(c =>
                        {
                            c.Background(palette.Secondary)
                                .PaddingVertical(4)
                                .PaddingHorizontal(20)
                                .AlignCenter()
                                .Text($"tourismhub.pe · {data.TourTitle}")
                                .FontFamily("Lato")
                                .FontSize(8f)
                                .FontColor(palette.SurfaceMuted);
                        });
                });

                // 2. PÁGINAS DE ITINERARIO (DÍA POR DÍA - ESTILO POSTER EDITORIAL)
                foreach (var day in data.Days)
                {
                    doc.Page(dayPage =>
                    {
                        dayPage.Size(PageSizes.A4);
                        dayPage.PageColor(palette.Accent);
                        dayPage.Margin(0);
                        dayPage.DefaultTextStyle(s =>
                            s.FontFamily("Lato").FontSize(9.5f).FontColor(palette.Heading)
                        );

                        dayPage
                            .Header()
                            .Element(h =>
                                ComposeDayHeader(h, day.DayNumber, day.Title, isEn, palette)
                            );

                        dayPage
                            .Content()
                            .Element(c => ComposeDayBody(c, day, data.TourTitle, isEn, palette));

                        dayPage
                            .Footer()
                            .Element(f =>
                                ComposeFooterSection(
                                    f,
                                    $"tourismhub.pe · {data.TourTitle}",
                                    palette
                                )
                            );
                    });
                }

                // 3. PÁGINA DE RECOMENDACIONES, INCLUIDOS Y NO INCLUIDOS (solo si existen datos)
                var hasClosingDetails =
                    data.Recommendations is { Count: > 0 }
                    || data.IncludedServices is { Count: > 0 }
                    || data.NotIncludedServices is { Count: > 0 };

                if (hasClosingDetails)
                {
                    doc.Page(detailsPage =>
                    {
                        detailsPage.Size(PageSizes.A4);
                        detailsPage.PageColor(palette.Accent);
                        detailsPage.Margin(0);
                        detailsPage.DefaultTextStyle(s =>
                            s.FontFamily("Lato").FontSize(9.5f).FontColor(palette.Heading)
                        );

                        detailsPage
                            .Header()
                            .Element(h =>
                                ComposeClosingDetailsHeader(h, data.TourTitle, isEn, palette)
                            );

                        detailsPage
                            .Content()
                            .Element(c => ComposeClosingDetailsBody(c, data, isEn, palette));

                        detailsPage
                            .Footer()
                            .Element(f =>
                                ComposeFooterSection(
                                    f,
                                    $"tourismhub.pe · {data.TourTitle}",
                                    palette
                                )
                            );
                    });
                }
            })
            .GeneratePdf(output);

        return ValueTask.CompletedTask;
    }

    private static void ComposeDayHeader(
        IContainer container,
        int dayNumber,
        string dayTitle,
        bool isEn,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item()
                .PaddingTop(36)
                .PaddingBottom(16)
                .PaddingHorizontal(38)
                .Column(h =>
                {
                    // Fila 1: "Día 01" en Serif Itálico blanco + Línea horizontal derecha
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

                    // Fila 2: Título de la jornada
                    h.Item()
                        .PaddingTop(5)
                        .Text(dayTitle)
                        .FontFamily("Lato")
                        .FontSize(15.5f)
                        .LineHeight(1.25f)
                        .SemiBold()
                        .FontColor(palette.Heading);
                });

            // Línea divisoria completa horizontal
            col.Item().LineHorizontal(1.5f).LineColor(palette.Heading);
        });
    }

    private static void ComposeCoverHeroBanner(
        IContainer container,
        byte[]? heroBytes,
        string brandName,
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
                                .Text(
                                    string.IsNullOrWhiteSpace(brandName)
                                        ? "TOURISM HUB"
                                        : brandName.ToUpperInvariant()
                                )
                                .FontFamily("Lato")
                                .FontSize(14f)
                                .Bold()
                                .FontColor(palette.SurfaceMuted);
                        }
                    });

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
                        badge.Spacing(6);
                        badge
                            .AutoItem()
                            .Width(13)
                            .Height(13)
                            .Svg(GetAirplaneSvg(palette.SurfaceMuted));
                        badge
                            .AutoItem()
                            .AlignMiddle()
                            .Text(
                                string.IsNullOrWhiteSpace(brandName)
                                    ? "TOURISM HUB"
                                    : brandName.ToUpperInvariant()
                            )
                            .FontFamily("Lato")
                            .FontSize(8.5f)
                            .Bold()
                            .FontColor(palette.Surface);
                    });
            });
    }

    private static void ComposeCoverTitleRibbon(
        IContainer container,
        string tourTitle,
        bool isEn,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            // 1. Jagged torn paper top edge
            col.Item().Height(14).Svg(GetTornTopSvg(palette.SurfaceMuted));

            // 2. Central cream ribbon
            col.Item()
                .Background(palette.SurfaceMuted)
                .PaddingVertical(6)
                .PaddingHorizontal(20)
                .Row(row =>
                {
                    // Botanical branch engraving left
                    row.ConstantItem(55)
                        .AlignMiddle()
                        .Height(44)
                        .Svg(GetBotanicalBranchSvg(palette.Secondary, palette.SurfaceMuted));

                    // Central titles
                    row.RelativeItem()
                        .AlignCenter()
                        .AlignMiddle()
                        .Column(titles =>
                        {
                            titles
                                .Item()
                                .AlignCenter()
                                .Text(isEn ? "EXCLUSIVE EXPEDITION" : "EXPEDICIÓN EXCLUSIVA")
                                .FontFamily("Lato")
                                .FontSize(8.5f)
                                .Bold()
                                .FontColor(palette.Secondary);

                            var titleFontSize =
                                tourTitle.Length > 32 ? 17f : (tourTitle.Length > 22 ? 20f : 24f);
                            titles
                                .Item()
                                .PaddingTop(2)
                                .AlignCenter()
                                .Text(tourTitle)
                                .FontFamily("Georgia")
                                .FontSize(titleFontSize)
                                .Italic()
                                .FontColor(palette.Secondary);
                        });

                    // Botanical branch engraving right (mirrored)
                    row.ConstantItem(55)
                        .AlignMiddle()
                        .Height(44)
                        .Svg(
                            GetBotanicalBranchMirroredSvg(palette.Secondary, palette.SurfaceMuted)
                        );
                });

            // 3. Jagged torn paper bottom edge
            col.Item().Height(14).Svg(GetTornBottomSvg(palette.SurfaceMuted));
        });
    }

    private static void ComposeCircularPhotosSection(
        IContainer container,
        List<TourGuideImageModel> photos,
        DocumentPalette palette
    )
    {
        if (photos.Count == 0)
            return;

        container
            .PaddingTop(4)
            .PaddingBottom(6)
            .AlignCenter()
            .Row(row =>
            {
                row.Spacing(16);
                if (photos.Count == 1)
                {
                    ComposeCircleItem(row.AutoItem(), photos[0].ImageBytes, 86, palette);
                }
                else if (photos.Count == 2)
                {
                    ComposeCircleItem(row.AutoItem(), photos[0].ImageBytes, 80, palette);
                    ComposeCircleItem(row.AutoItem(), photos[1].ImageBytes, 80, palette);
                }
                else
                {
                    // 3 fotos: la del medio más grande y ligeramente desplazada hacia abajo
                    row.AutoItem()
                        .PaddingTop(2)
                        .Element(c => ComposeCircleItem(c, photos[0].ImageBytes, 76, palette));
                    row.AutoItem()
                        .PaddingTop(10)
                        .Element(c => ComposeCircleItem(c, photos[1].ImageBytes, 86, palette));
                    row.AutoItem()
                        .PaddingTop(2)
                        .Element(c => ComposeCircleItem(c, photos[2].ImageBytes, 76, palette));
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

    private static void ComposeCoverLowerSection(
        IContainer container,
        TourGuideDocumentModel data,
        DocumentContext context,
        bool isEn,
        bool hasCircles,
        DocumentPalette palette
    )
    {
        var overviewBlocks = RichContentParser.Parse(data.TourOverview);
        var hasOverview = overviewBlocks.Count > 0;
        var hasIncluded = data.IncludedServices is { Count: > 0 };
        var isMinimalCover = !hasCircles && !hasOverview && !hasIncluded;

        container
            .PaddingHorizontal(34)
            .PaddingTop(isMinimalCover ? 58 : (hasCircles ? 6 : 22))
            .PaddingBottom(12)
            .Column(col =>
            {
                // 1. Resumen general / Overview centrado en texto crema cálido (soporta HTML enriquecido)
                if (hasOverview)
                {
                    col.Item()
                        .AlignCenter()
                        .PaddingBottom(hasCircles ? 12 : 20)
                        .Width(460)
                        .Column(overviewCol =>
                            overviewCol.RenderRichBlocks(
                                overviewBlocks,
                                new RichPdfTextStyle(
                                    FontFamily: "Lato",
                                    FontSize: 9.2f,
                                    TextColor: palette.SurfaceMuted,
                                    LineHeight: 1.44f,
                                    ParagraphSpacing: 4f,
                                    ListItemSpacing: 2.5f,
                                    CenterAlign: true
                                )
                            )
                        );
                }

                // 2. Bloque inferior de portada:
                //    - Con servicios incluidos: 2 columnas equilibradas (¿Qué incluye? + Tarjeta de duración)
                //    - Sin servicios incluidos (o solo título): tarjeta editorial centrada y mosaicos decorativos si la carátula es minimalista
                if (hasIncluded)
                {
                    col.Item()
                        .Row(row =>
                        {
                            row.RelativeItem(1.15f)
                                .Column(left =>
                                {
                                    left.Item()
                                        .Row(r =>
                                        {
                                            r.AutoItem()
                                                .CornerRadius(10)
                                                .Background(palette.SurfaceMuted)
                                                .PaddingVertical(4)
                                                .PaddingHorizontal(14)
                                                .Text(isEn ? "What's Included" : "¿Qué incluye?")
                                                .FontFamily("Lato")
                                                .FontSize(10f)
                                                .Bold()
                                                .FontColor(palette.Secondary);
                                        });

                                    var includedList = data.IncludedServices!.Take(5).ToList();
                                    var itemSpacing = includedList.Count >= 5 ? 5.5f : 7f;

                                    left.Item()
                                        .PaddingTop(8)
                                        .Column(list =>
                                        {
                                            list.Spacing(itemSpacing);
                                            foreach (var itemText in includedList)
                                            {
                                                ComposeCheckItem(list, itemText, palette);
                                            }
                                        });
                                });

                            row.RelativeItem(0.95f)
                                .PaddingLeft(16)
                                .Element(c => ComposeCoverCalloutCard(c, data, isEn, palette));
                        });
                }
                else
                {
                    col.Item()
                        .PaddingTop(hasOverview ? 8 : 14)
                        .AlignCenter()
                        .Width(330)
                        .Element(c => ComposeCoverCalloutCard(c, data, isEn, palette));

                    if (isMinimalCover)
                    {
                        col.Item().PaddingTop(60).Element(c => ComposeMosaicSection(c, palette));
                    }
                }
            });
    }

    private static void ComposeCoverCalloutCard(
        IContainer container,
        TourGuideDocumentModel data,
        bool isEn,
        DocumentPalette palette
    )
    {
        container
            .CornerRadius(10)
            .Background(palette.SurfaceMuted)
            .Border(1.2f)
            .BorderColor(palette.Border)
            .Padding(14)
            .Column(card =>
            {
                card.Spacing(6);

                var durationText = FormatDurationLabel(data.TotalDays, data.TotalNights, isEn);

                card.Item()
                    .AlignCenter()
                    .Text(durationText)
                    .FontFamily("Lato")
                    .FontSize(9.5f)
                    .Bold()
                    .FontColor(palette.Secondary);

                card.Item().LineHorizontal(0.8f).LineColor(palette.Border);

                card.Item()
                    .AlignCenter()
                    .Text(isEn ? "Book your spot!" : "¡Reserva tu cupo!")
                    .FontFamily("Georgia")
                    .FontSize(16f)
                    .Italic()
                    .FontColor(palette.Secondary);

                card.Item()
                    .PaddingTop(2)
                    .Row(contact =>
                    {
                        contact.Spacing(6);
                        contact
                            .AutoItem()
                            .Width(12)
                            .Height(12)
                            .Svg(GetPhoneIconSvg(palette.Primary));
                        contact
                            .RelativeItem()
                            .AlignMiddle()
                            .Text(isEn ? "Inquiries & Reservations" : "Informes & Reservas")
                            .FontFamily("Lato")
                            .FontSize(8f)
                            .Bold()
                            .FontColor(palette.Primary);
                    });

                card.Item()
                    .Row(web =>
                    {
                        web.Spacing(6);
                        web.AutoItem().Width(12).Height(12).Svg(GetChatIconSvg(palette.Secondary));
                        web.RelativeItem()
                            .AlignMiddle()
                            .Text("www.tourismhub.pe")
                            .FontFamily("Lato")
                            .FontSize(8f)
                            .FontColor(palette.Secondary);
                    });
            });
    }

    private static string FormatDurationLabel(int totalDays, int totalNights, bool isEn)
    {
        if (totalDays <= 0)
            return isEn ? "EXCLUSIVE PROGRAM" : "PROGRAMA EXCLUSIVO";

        var dayPart = isEn
            ? $"{totalDays} {(totalDays == 1 ? "DAY" : "DAYS")}"
            : $"{totalDays} {(totalDays == 1 ? "DÍA" : "DÍAS")}";

        if (totalNights <= 0)
            return totalDays == 1 ? $"{dayPart} · FULL DAY" : dayPart;

        var nightPart = isEn
            ? $"{totalNights} {(totalNights == 1 ? "NIGHT" : "NIGHTS")}"
            : $"{totalNights} {(totalNights == 1 ? "NOCHE" : "NOCHES")}";

        return $"{dayPart} / {nightPart}";
    }

    private static void ComposeCheckItem(
        ColumnDescriptor list,
        string text,
        DocumentPalette palette
    )
    {
        list.Item()
            .Row(row =>
            {
                row.ConstantItem(15)
                    .Height(15)
                    .AlignMiddle()
                    .CornerRadius(7.5f)
                    .Background(palette.Positive)
                    .Padding(2.5f)
                    .Svg(GetCheckIconSvg(palette.Surface));

                row.RelativeItem()
                    .PaddingLeft(8)
                    .AlignMiddle()
                    .Text(text)
                    .FontFamily("Lato")
                    .FontSize(8.5f)
                    .FontColor(palette.SurfaceMuted);
            });
    }

    private static void ComposeDayBody(
        IContainer container,
        TourGuideDayModel day,
        string tourTitle,
        bool isEn,
        DocumentPalette palette
    )
    {
        var activeBlocks = ItineraryActivityParser.Parse(day.Description, isEn);
        var typo = RichContentPdfExtensions.GetItineraryTypography(activeBlocks.Count);

        container
            .PaddingHorizontal(38)
            .PaddingVertical(typo.BodyVerticalPadding)
            .Row(row =>
            {
                var dayPhotos =
                    day.Images?.Where(img => img.ImageBytes is { Length: > 0 })
                        .Select(img => img.ImageBytes!)
                        .Take(3)
                        .ToList()
                    ?? [];

                // Columna Izquierda: Fotografías del día (1, 2 o 3 cuadros equilibrados)
                row.ConstantItem(225)
                    .Column(left =>
                    {
                        ComposeDayPictures(left, dayPhotos, day.Title, palette);
                    });

                // Columna Derecha: Actividades en píldoras blancas con tipografía editorial adaptativa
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
                                RichContentPdfExtensions.DefaultBodyFontFamily,
                                palette.Surface,
                                palette.Heading,
                                palette.Secondary
                            );
                        }
                    });
            });
    }

    private static void ComposeFooterSection(
        IContainer container,
        string footerText,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item().Element(c => ComposeMosaicSection(c, palette));
            col.Item().Element(c => ComposePosterFooter(c, footerText, palette));
        });
    }

    private static void ComposeClosingDetailsHeader(
        IContainer container,
        string tourTitle,
        bool isEn,
        DocumentPalette palette
    )
    {
        container.Column(col =>
        {
            col.Item()
                .PaddingTop(36)
                .PaddingBottom(16)
                .PaddingHorizontal(38)
                .Column(h =>
                {
                    h.Item()
                        .Row(row =>
                        {
                            row.AutoItem()
                                .Text(isEn ? "Tour Details" : "Detalles del Tour")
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
                        .PaddingTop(6)
                        .Text(tourTitle)
                        .FontFamily("Lato")
                        .FontSize(16f)
                        .SemiBold()
                        .FontColor(palette.Heading);
                });

            col.Item().LineHorizontal(1.5f).LineColor(palette.Heading);
        });
    }

    private static void ComposeClosingDetailsBody(
        IContainer container,
        TourGuideDocumentModel data,
        bool isEn,
        DocumentPalette palette
    )
    {
        var recommendations = data.Recommendations ?? [];
        var included = data.IncludedServices ?? [];
        var notIncluded = data.NotIncludedServices ?? [];

        container
            .PaddingHorizontal(38)
            .PaddingVertical(22)
            .Column(col =>
            {
                col.Spacing(14);

                if (recommendations.Count > 0)
                {
                    col.Item()
                        .CornerRadius(8)
                        .Background(palette.Surface)
                        .Border(1.2f)
                        .BorderColor(palette.Border)
                        .Padding(14)
                        .Column(rec =>
                        {
                            rec.Item()
                                .Row(h =>
                                {
                                    h.AutoItem()
                                        .CornerRadius(4)
                                        .Background(palette.Primary)
                                        .PaddingVertical(3)
                                        .PaddingHorizontal(9)
                                        .Text(isEn ? "RECOMMENDATIONS" : "RECOMENDACIONES DE VIAJE")
                                        .FontFamily("Lato")
                                        .FontSize(8.5f)
                                        .Bold()
                                        .FontColor(palette.Surface);
                                });

                            rec.Item().PaddingTop(8);
                            rec.Spacing(5.5f);

                            foreach (var entry in recommendations)
                            {
                                rec.Item()
                                    .Row(r =>
                                    {
                                        r.ConstantItem(13)
                                            .Height(13)
                                            .AlignMiddle()
                                            .CornerRadius(6.5f)
                                            .Background(palette.Primary)
                                            .Padding(2.5f)
                                            .Svg(GetCheckIconSvg(palette.Surface));

                                        r.RelativeItem()
                                            .PaddingLeft(7)
                                            .AlignMiddle()
                                            .Text(entry)
                                            .FontFamily("Lato")
                                            .FontSize(9f)
                                            .LineHeight(1.38f)
                                            .FontColor(palette.Heading);
                                    });
                            }
                        });
                }

                if (included.Count > 0 || notIncluded.Count > 0)
                {
                    col.Item()
                        .Row(boxes =>
                        {
                            boxes.Spacing(12);

                            if (included.Count > 0)
                            {
                                ComposeServiceScopeCard(
                                    boxes.RelativeItem(),
                                    isEn ? "WHAT'S INCLUDED" : "LO QUE INCLUYE EL TOUR",
                                    included,
                                    isInclusion: true,
                                    palette
                                );
                            }

                            if (notIncluded.Count > 0)
                            {
                                ComposeServiceScopeCard(
                                    boxes.RelativeItem(),
                                    isEn ? "NOT INCLUDED" : "NO INCLUIDO",
                                    notIncluded,
                                    isInclusion: false,
                                    palette
                                );
                            }
                        });
                }
            });
    }

    private static void ComposeServiceScopeCard(
        IContainer container,
        string badgeTitle,
        IReadOnlyList<string> items,
        bool isInclusion,
        DocumentPalette palette
    )
    {
        var accentColor = isInclusion ? palette.Positive : palette.Secondary;

        container
            .CornerRadius(8)
            .Background(palette.Surface)
            .Border(1.2f)
            .BorderColor(palette.Border)
            .Padding(12)
            .Column(card =>
            {
                card.Item()
                    .Row(h =>
                    {
                        h.AutoItem()
                            .CornerRadius(4)
                            .Background(accentColor)
                            .PaddingVertical(2.5f)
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
                                    .FontFamily("Lato")
                                    .FontSize(8f)
                                    .Bold()
                                    .FontColor(palette.Surface);
                            });
                    });

                card.Item().PaddingTop(7);
                card.Spacing(5);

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
                                .Padding(2.5f)
                                .Svg(
                                    isInclusion
                                        ? GetCheckIconSvg(palette.Surface)
                                        : GetCrossIconSvg(palette.Surface)
                                );

                            r.RelativeItem()
                                .PaddingLeft(6)
                                .AlignMiddle()
                                .Text(entry)
                                .FontFamily("Lato")
                                .FontSize(8.8f)
                                .LineHeight(1.35f)
                                .FontColor(palette.Heading);
                        });
                }
            });
    }

    private static void ComposeDayPictures(
        ColumnDescriptor left,
        IReadOnlyList<byte[]> photos,
        string caption,
        DocumentPalette palette
    )
    {
        const float totalWidth = 220f;
        const float totalHeight = 325f;
        const float radius = 8f;

        if (photos.Count == 0)
        {
            // Fallback elegante con monograma e identidad cuando no hay foto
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
                        .Text("TOURISM HUB")
                        .FontFamily("Lato")
                        .FontSize(9f)
                        .Bold()
                        .FontColor(palette.Surface);
                    c.Item()
                        .PaddingTop(8)
                        .AlignCenter()
                        .Text(caption)
                        .FontFamily("Georgia")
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

            // Center-crop (object-fit: cover)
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

            // Tinte cálido sutil (15% opacidad) usando el color primario de la marca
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

            // Center-crop (object-fit: cover)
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

    private static void ComposeMosaicSection(IContainer container, DocumentPalette palette)
    {
        container
            .PaddingTop(4)
            .PaddingBottom(14)
            .AlignCenter()
            .Width(380)
            .Row(row =>
            {
                row.Spacing(12);
                row.RelativeItem().Height(48).Svg(GetTile1Svg(palette.Surface));
                row.RelativeItem().Height(48).Svg(GetTile2Svg(palette.Surface));
                row.RelativeItem().Height(48).Svg(GetTile3Svg(palette.Surface));
                row.RelativeItem().Height(48).Svg(GetTile4Svg(palette.Surface));
                row.RelativeItem().Height(48).Svg(GetTile5Svg(palette.Surface));
            });
    }

    private static void ComposePosterFooter(
        IContainer container,
        string footerText,
        DocumentPalette palette
    )
    {
        container
            .Background(palette.Information)
            .BorderTop(1.5f)
            .BorderBottom(1.5f)
            .BorderColor(palette.Heading)
            .PaddingVertical(6)
            .PaddingHorizontal(20)
            .AlignCenter()
            .Text(footerText)
            .FontFamily("Lato")
            .FontSize(8.5f)
            .SemiBold()
            .FontColor(palette.Surface);
    }

    protected override void Compose(
        IContainer content,
        TourGuideDocumentModel data,
        DocumentContext context
    )
    {
        // Implementación requerida por la clase abstracta base
    }
}
