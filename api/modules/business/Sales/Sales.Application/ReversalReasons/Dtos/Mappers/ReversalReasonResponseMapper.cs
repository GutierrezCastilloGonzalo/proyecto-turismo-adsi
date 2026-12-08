using Sales.Application.ReversalReasons.Dtos;
using Sales.Domain.Entities;

namespace Sales.Application.ReversalReasons.Dtos.Mappers;

public static class ReversalReasonResponseMapper
{
    public static ReversalReasonResponse ToResponse(this ReversalReason entity) =>
        new(entity.Id, entity.Name, entity.IsActive, entity.CreatedAt, entity.UpdatedAt);
}
