using Catalog.Application.Itineraries.Dtos;
using Catalog.Infrastructure.Documents;
using Documents.Abstractions;
using Xunit;

namespace Catalog.UnitTests.Itineraries;

public sealed class TourGuidePdfRendererTests
{
    [Fact]
    public async Task RenderAsync_ProducesValidPdfBytes()
    {
        var renderer = new TourGuidePdfRenderer();
        var sampleImage = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAoAAAAKCAYAAACNMs+9AAAAFUlEQVR42mNk+M9QzwAEjDAGYzAKAwA5bA/5Qv856QAAAABJRU5ErkJggg=="
        );

        var model = new TourGuideDocumentModel(
            TourId: Guid.NewGuid(),
            TourTitle: "Camino Inca Clásico a Machu Picchu",
            TourOverview: "<p>Una experiencia <strong>inolvidable</strong> por senderos incas milenarios.</p>",
            TotalDays: 4,
            TotalNights: 3,
            EffectiveLocale: "es",
            Days:
            [
                new TourGuideDayModel(
                    1,
                    "Cusco - Km 82 - Wayllabamba",
                    "• Salida temprano en transporte privado.\n• Inicio del trekking.",
                    [
                        new TourGuideImageModel(
                            "Trekking inicial",
                            "https://example.com/day1.jpg",
                            sampleImage
                        ),
                    ]
                ),
                new TourGuideDayModel(
                    2,
                    "Wayllabamba - Warmiwañusqa - Pacaymayo",
                    "Ascenso al paso más alto de la ruta.",
                    [
                        new TourGuideImageModel(
                            "Paso Warmiwañusqa",
                            "https://example.com/day2a.jpg",
                            sampleImage
                        ),
                        new TourGuideImageModel(
                            "Campamento Pacaymayo",
                            "https://example.com/day2b.jpg",
                            sampleImage
                        ),
                    ]
                ),
                new TourGuideDayModel(
                    3,
                    "Pacaymayo - Wiñayhuayna",
                    "Visita a complejos arqueológicos intermedios."
                ),
                new TourGuideDayModel(
                    4,
                    "Wiñayhuayna - Intipunku - Machu Picchu",
                    "Llegada al amanecer a la ciudadela inca."
                ),
            ],
            Images:
            [
                new TourGuideImageModel(
                    "Vista panorámica de Machu Picchu",
                    "https://example.com/img1.jpg",
                    sampleImage
                ),
                new TourGuideImageModel(
                    "Valle Sagrado",
                    "https://example.com/img2.jpg",
                    sampleImage
                ),
            ]
        );

        var context = DocumentContext.ForTheme(DocumentTheme.Default);

        using var ms = new MemoryStream();
        await renderer.RenderAsync(model, context, ms);

        Assert.True(ms.Length > 1000);
        var fileName = renderer.FileName(model, context);
        Assert.Equal("Guia-Tour-camino-inca-clasico-a-machu-picchu-4D3N-ES.pdf", fileName);

        // Export sample to brain directory for visual inspection
        var outDir = "/home/usuario/.gemini/antigravity/brain/efd8a322-9d74-469b-8622-5e8cc6b48129";
        var sampleJpgPath = Path.Combine(outDir, "machu_picchu_sample.jpg");
        var realJpg = File.Exists(sampleJpgPath) ? File.ReadAllBytes(sampleJpgPath) : sampleImage;

        var visualModel = model with
        {
            IncludedServices =
            [
                "Transporte turístico privado ida y vuelta",
                "Guía oficial de turismo bilingüe",
                "Boleto de tren panorámico Expedition",
                "Entrada oficial a la Llaqta de Machu Picchu",
                "Almuerzo buffet campestre en Urubamba",
            ],
            Images =
            [
                new TourGuideImageModel("Machu Picchu", "https://example.com/cover.jpg", realJpg),
            ],
            Days =
            [
                new TourGuideDayModel(
                    1,
                    "Cusco - Valle Sagrado",
                    "• 04:30 AM: Recojo en el hotel de Cusco en transporte privado turístico.\n• 08:30 AM - 10:00 AM: Visita guiada por el Templo del Sol y la fortaleza de Sacsayhuamán.\n• 11:30 AM: Parada panorámica en el mirador de Taray.\n• 01:00 PM: Almuerzo buffet campestre en Urubamba.\n• 03:30 PM: Recorrido por el complejo arqueológico de Ollantaytambo.\n• Noche: Alojamiento en hotel boutique y descanso.",
                    [
                        new TourGuideImageModel(
                            "Valle Sagrado",
                            "https://example.com/d1.jpg",
                            realJpg
                        ),
                    ]
                ),
                new TourGuideDayModel(
                    2,
                    "Aguas Calientes - Machu Picchu",
                    "• Arquitectura: Ascenso a la ciudadela inca para contemplar los templos principales.\n• Cultura: Explicación histórica con guía oficial bilingüe.\n• Gastronomía: Degustación de café orgánico cusqueño.",
                    [new TourGuideImageModel("Machu Picchu", "https://example.com/d2.jpg", realJpg)]
                ),
                new TourGuideDayModel(
                    3,
                    "Machu Picchu - Retorno a Cusco",
                    "[ Mañana ] Mañana libre para compras de artesanías o ascenso a Huayna Picchu.\n[ Tarde ] Tren panorámico Expedition hacia Ollantaytambo.\n[ Noche ] Traslado a la ciudad imperial de Cusco y cena de despedida.",
                    [
                        new TourGuideImageModel(
                            "Ollantaytambo",
                            "https://example.com/d3.jpg",
                            realJpg
                        ),
                    ]
                ),
                new TourGuideDayModel(
                    4,
                    "Día Rich HTML - Formatos Combinados",
                    "<p><strong>titulo</strong></p><p><em>este el s el contenido</em></p><ul><li><p>1fasgag</p></li><li><p>gasgag</p></li><li><p>gag</p></li></ul><p>no</p><ol><li><p>fsafa</p></li><li><p>fasfas</p></li><li><p>afaf</p></li></ol><p></p>",
                    [new TourGuideImageModel("Cusco", "https://example.com/d4.jpg", realJpg)]
                ),
                new TourGuideDayModel(
                    5,
                    "Día Completo de 9 Horarios",
                    "<ul><li><p>04:30 AM: Recojo del hotel en Cusco en transporte turístico.</p></li><li><p>06:00 AM: Desayuno en ruta en Cusipata.</p></li><li><p>07:30 AM: Inicio de caminata hacia el paso principal.</p></li><li><p>09:00 AM: Vista panorámica de los nevados.</p></li><li><p>10:30 AM: Llegada al mirador principal y tiempo libre.</p></li><li><p>12:00 PM: Descenso hacia el campamento base.</p></li><li><p>02:00 PM: Almuerzo buffet andino.</p></li><li><p>04:30 PM: Retorno en unidad privada hacia Cusco.</p></li><li><p>08:30 PM: Llegada al centro histórico de Cusco.</p></li></ul>",
                    [new TourGuideImageModel("Montaña", "https://example.com/d5.jpg", realJpg)]
                ),
            ],
            NotIncludedServices =
            [
                "Boletos aéreos internacionales o domésticos",
                "Seguro de viaje y gastos médicos",
                "Propinas y gastos personales",
            ],
            Recommendations =
            [
                "Llevar pasaporte original vigente y tarjeta de migración.",
                "Usar calzado de trekking cómodo y ropa en capas para cambios de clima.",
                "Mantenerse hidratado durante las caminatas en altura.",
            ],
        };

        var targetPdf = Path.Combine(outDir, "test_brochure.pdf");
        using (var fs = File.Create(targetPdf))
        {
            await renderer.RenderAsync(visualModel, context, fs);
        }

        var minimalModel = new TourGuideDocumentModel(
            TourId: Guid.NewGuid(),
            TourTitle: "City Tour Cusco Exclusivo",
            TourOverview: null,
            TotalDays: 1,
            TotalNights: 0,
            EffectiveLocale: "es",
            Images: [new TourGuideImageModel("Hero", "https://example.com/hero.jpg", realJpg)],
            IncludedServices: [],
            Days: []
        );

        var minimalPdf = Path.Combine(outDir, "test_brochure_minimal_cover.pdf");
        using (var minimalMs = new MemoryStream())
        {
            await renderer.RenderAsync(minimalModel, context, minimalMs);
            Assert.True(minimalMs.Length > 3000);
            await File.WriteAllBytesAsync(minimalPdf, minimalMs.ToArray());
        }
    }
}
