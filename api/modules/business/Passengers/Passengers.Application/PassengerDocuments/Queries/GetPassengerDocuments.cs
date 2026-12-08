using MediatR;
using Passengers.Application.PassengerDocuments.Dtos;
using Passengers.Domain.Repositories;

namespace Passengers.Application.PassengerDocuments.Queries;

public sealed record GetPassengerDocumentsQuery(Guid PassengerId)
    : IRequest<IReadOnlyList<PassengerDocumentResponse>>;

/// <summary>Sin paginar: un pasajero tiene pocos documentos (uno por tipo, en la práctica).</summary>
public sealed class GetPassengerDocumentsQueryHandler(IPassengerDocumentRepository documents)
    : IRequestHandler<GetPassengerDocumentsQuery, IReadOnlyList<PassengerDocumentResponse>>
{
    public async Task<IReadOnlyList<PassengerDocumentResponse>> Handle(
        GetPassengerDocumentsQuery request,
        CancellationToken ct
    )
    {
        var entities = await documents.FindByPassengerAsync(request.PassengerId, ct);
        return entities.Select(x => x.ToResponse()).ToList();
    }
}
