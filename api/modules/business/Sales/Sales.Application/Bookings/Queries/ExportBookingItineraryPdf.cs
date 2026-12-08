using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Documents.Abstractions;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;
using Passengers.Application.Passengers.Queries;
using Pricing.Domain.I18n;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Queries;

public sealed record ExportBookingItineraryPdfQuery(Guid BookingId, string? PreferredLocale)
    : IRequest<RenderedDocument>;

public sealed class ExportBookingItineraryPdfQueryHandler(
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IBookingItineraryRepository itineraries,
    IBookingServiceRepository bookingServices,
    IBookingRecommendationRepository bookingRecommendations,
    ITourImageRepository tourImages,
    IHttpClientFactory httpClientFactory,
    IDocumentExporter exporter,
    ISender sender
) : IRequestHandler<ExportBookingItineraryPdfQuery, RenderedDocument>
{
    public async Task<RenderedDocument> Handle(
        ExportBookingItineraryPdfQuery request,
        CancellationToken ct
    )
    {
        // 1. Cargar reserva con cliente, vendedor e idioma
        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var requestedLocale =
            TranslatableRegistry.CanonicalLocale(request.PreferredLocale)
            ?? TranslatableRegistry.CanonicalLocale(booking.Language?.Code)
            ?? TranslatableRegistry.AdminLocale;

        var fallbackLocale = string.Equals(
            requestedLocale,
            TranslatableRegistry.AdminLocale,
            StringComparison.OrdinalIgnoreCase
        )
            ? "en"
            : TranslatableRegistry.AdminLocale;

        var isEn = string.Equals(requestedLocale, "en", StringComparison.OrdinalIgnoreCase);

        // 2. Líneas contratadas e itinerarios de la reserva
        var items = await bookingItems.ListByBookingIdAsync(booking.Id, ct);
        var activeItems = items.OrderBy(x => x.SortOrder).ToList();
        var hasTourLine = activeItems.Any(x => x.IsTourLine);

        DomainException.ThrowIf(
            !hasTourLine,
            "No se puede generar el itinerario o voucher de una reserva sin ningún tour agregado."
        );

        var days = await itineraries.ListByBookingAsync(booking.Id, ct);
        var activeDays = days.OrderBy(d => d.DayNumber).ToList();

        string TranslateVariantLabel(string? label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return string.Empty;
            if (!isEn)
                return label;

            var parts = label.Split(" · ", StringSplitOptions.TrimEntries);
            var translated = parts.Select(p =>
                p.Trim() switch
                {
                    "Compartido" => "Shared",
                    "Privado" => "Private",
                    "Adulto" => "Adult",
                    "Niño" => "Child",
                    "Estudiante" => "Student",
                    "Infante" => "Infant",
                    "Nacional" => "National",
                    "Extranjero" => "Foreigner",
                    "Comunidad Andina" => "Andean Community",
                    "Simple" => "Single room",
                    "Doble" => "Double room",
                    "Triple" => "Triple room",
                    "Matrimonial" => "Matrimonial room",
                    _ => p,
                }
            );

            return string.Join(" · ", translated);
        }

        // Líneas contratadas con precios de venta para presupuesto (usando solo datos de la reserva)
        var contractedItems = activeItems
            .Select(i =>
            {
                var tourName = i.TourName;
                var variantLabel =
                    string.IsNullOrWhiteSpace(i.VariantLabel) ? string.Empty
                    : i.IsTourLine && isEn ? TranslateVariantLabel(i.VariantLabel)
                    : i.VariantLabel;

                return new BookingItemSummary(
                    TourName: tourName,
                    VariantLabel: variantLabel,
                    Quantity: i.Quantity,
                    UnitPrice: i.UnitAmount,
                    TotalPrice: i.Subtotal
                );
            })
            .ToList();

        // 4. Imágenes de los tours para la portada afiche y los cuadros de cada día
        var tourIds = activeItems
            .Select(x => x.TourId)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var allTourImages = new List<Catalog.Domain.Entities.TourImage>();
        foreach (var tourId in tourIds)
        {
            var imgs = await tourImages.FindByTourAsync(tourId, ct);
            allTourImages.AddRange(
                imgs.Where(i => i.IsActive && !string.IsNullOrWhiteSpace(i.File.Url))
            );
        }

        using var httpClient = httpClientFactory.CreateClient();
        httpClient.Timeout = TimeSpan.FromSeconds(5);
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "TourismHub/1.0 (contact@tourism-hub.dev)"
        );

        var sortedImages = allTourImages
            .OrderByDescending(i => i.IsCover)
            .ThenBy(i => i.SortOrder)
            .Take(12)
            .ToList();

        var downloadTasks = sortedImages.Select(async img =>
        {
            byte[]? bytes = null;
            try
            {
                bytes = await httpClient.GetByteArrayAsync(img.File.Url, ct);
            }
            catch
            {
                // Fallback silencioso si falla la descarga
            }

            var itinIds = img.Itineraries?.Select(x => x.ItineraryId).ToList() ?? [];
            if (itinIds.Count == 0 && img.ItineraryId.HasValue)
                itinIds.Add(img.ItineraryId.Value);

            return (img.Id, img.TourId, ItineraryIds: itinIds, img.IsCover, Bytes: bytes);
        });

        var downloaded = await Task.WhenAll(downloadTasks);
        var validPhotos = downloaded
            .Where(x => x.Bytes is { Length: > 0 })
            .Select(x => new
            {
                x.Id,
                x.TourId,
                x.ItineraryIds,
                x.IsCover,
                Bytes = x.Bytes!,
            })
            .ToList();

        var heroPhoto =
            validPhotos.FirstOrDefault(x => x.IsCover)?.Bytes
            ?? validPhotos.FirstOrDefault()?.Bytes;

        var circlePhotos = validPhotos
            .Where(x => x.Bytes != heroPhoto)
            .Take(3)
            .Select(x => x.Bytes!)
            .ToList();

        var photosByItinerary = new Dictionary<Guid, List<byte[]>>();
        foreach (var photo in validPhotos)
        {
            foreach (var itinId in photo.ItineraryIds)
            {
                if (!photosByItinerary.TryGetValue(itinId, out var list))
                {
                    list = [];
                    photosByItinerary[itinId] = list;
                }
                if (list.Count < 3)
                {
                    list.Add(photo.Bytes);
                }
            }
        }

        // Días de itinerario leídos directamente de la tabla copia de la reserva (sales.booking_itineraries)
        var dayModels = activeDays
            .Select(d =>
            {
                var dayPhotos =
                    d.SourceItineraryId.HasValue
                    && photosByItinerary.TryGetValue(d.SourceItineraryId.Value, out var pBytesList)
                        ? pBytesList
                        : [];

                return new BookingItineraryDayModel(
                    DayNumber: d.DayNumber,
                    Title: d.Title,
                    Description: d.Description,
                    MainImageBytes: dayPhotos.FirstOrDefault(),
                    Images: dayPhotos
                );
            })
            .ToList();

        // 4. Servicios incluidos y excluidos únicamente desde las tablas copia de la reserva (sales.booking_services)
        var snapshotServices = await bookingServices.ListByBookingAsync(booking.Id, ct);
        var finalInclusions = snapshotServices
            .Where(s => s.IsIncluded && !string.IsNullOrWhiteSpace(s.ServiceName))
            .OrderBy(s => s.SortOrder)
            .Select(s =>
                !string.IsNullOrWhiteSpace(s.Notes)
                    ? $"{s.ServiceName.Trim()} ({s.Notes.Trim()})"
                    : s.ServiceName.Trim()
            )
            .Distinct()
            .ToList();

        var finalExclusions = snapshotServices
            .Where(s => !s.IsIncluded && !string.IsNullOrWhiteSpace(s.ServiceName))
            .OrderBy(s => s.SortOrder)
            .Select(s =>
                !string.IsNullOrWhiteSpace(s.Notes)
                    ? $"{s.ServiceName.Trim()} ({s.Notes.Trim()})"
                    : s.ServiceName.Trim()
            )
            .Distinct()
            .ToList();

        // 5. Lista de pasajeros confirmados (Roster)
        var passengerSummaries = new List<BookingPassengerSummary>();
        try
        {
            var roster = await sender.Send(new GetBookingRosterQuery(booking.Id), ct);
            var loadedPassengers = roster.Passengers.OrderBy(p => p.FullName).ToList();

            foreach (var p in loadedPassengers)
            {
                var specialNotes = !string.IsNullOrWhiteSpace(p.MedicalNotes)
                    ? p.MedicalNotes
                    : (
                        !string.IsNullOrWhiteSpace(p.PickupLocation)
                            ? (
                                isEn
                                    ? $"Pick-up: {p.PickupLocation}"
                                    : $"Recojo: {p.PickupLocation}"
                            )
                            : null
                    );

                passengerSummaries.Add(
                    new BookingPassengerSummary(
                        FullName: p.FullName,
                        DocumentType: p.DocumentType,
                        DocumentNumber: p.DocumentNumber,
                        Nationality: p.Nationality,
                        DietaryRestrictions: p.DietaryRestrictions,
                        SpecialNotes: specialNotes
                    )
                );
            }
        }
        catch
        {
            // Silencioso si no hay pasajeros o falla la consulta
        }

        // 6. Recomendaciones únicamente desde el snapshot de la reserva (sales.booking_recommendations)
        var snapshotRecommendations = await bookingRecommendations.ListByBookingAsync(
            booking.Id,
            ct
        );
        var guidelines = snapshotRecommendations
            .Where(r => !string.IsNullOrWhiteSpace(r.RecommendationText))
            .OrderBy(r => r.SortOrder)
            .Select(r => r.RecommendationText)
            .Distinct()
            .ToList();

        // 7. Resumen de cliente y vendedor
        var customerPerson = booking.Customer.Person;
        var customerEmail =
            customerPerson.PrimaryEmail?.Email
            ?? customerPerson.ContactEmails.FirstOrDefault()?.Email;
        var customerPhone =
            customerPerson.PrimaryPhone?.Number ?? customerPerson.Phones.FirstOrDefault()?.Number;

        var sellerPerson = booking.Seller.Person;
        var sellerEmail =
            sellerPerson.PrimaryEmail?.Email ?? sellerPerson.ContactEmails.FirstOrDefault()?.Email;
        var sellerPhone =
            sellerPerson.PrimaryPhone?.Number ?? sellerPerson.Phones.FirstOrDefault()?.Number;

        var bookingTitle = !string.IsNullOrWhiteSpace(booking.Name)
            ? booking.Name
            : string.Join(
                " + ",
                activeItems
                    .Where(x => x.IsTourLine && !string.IsNullOrWhiteSpace(x.TourName))
                    .Select(x => x.TourName)
                    .Distinct()
            );

        var documentModel = new BookingItineraryDocumentModel(
            BookingId: booking.Id,
            Code: booking.Code,
            Title: bookingTitle,
            Status: booking.Status,
            EffectiveLocale: requestedLocale,
            TravelDate: booking.TravelDate,
            PaxCount: booking.PaxCount,
            Customer: new BookingCustomerSummary(
                FullName: customerPerson.DisplayName,
                Email: customerEmail,
                Phone: customerPhone,
                DocumentNumber: customerPerson switch
                {
                    People.Domain.Entities.NaturalPerson np => np.DocumentNumber,
                    People.Domain.Entities.LegalEntity le => le.Ruc,
                    _ => null,
                }
            ),
            Seller: new BookingSellerSummary(
                FullName: sellerPerson.DisplayName,
                Email: sellerEmail,
                Phone: sellerPhone
            ),
            ContractedItems: contractedItems,
            Days: dayModels,
            Inclusions: finalInclusions,
            Exclusions: finalExclusions,
            Passengers: passengerSummaries,
            Guidelines: guidelines,
            Currency: booking.MainCurrency,
            TotalAmount: booking.TotalAmount,
            HeroImageBytes: heroPhoto,
            CircleImages: circlePhotos
        );

        return await exporter.ExportAsync("booking-itinerary", ExportFormat.Pdf, documentModel, ct);
    }
}
