using MediatR;
using Sales.Application.Sellers.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Context;

namespace Sales.Application.Sellers.Queries;

/// <summary>
/// Resuelve el asesor ligado a la cuenta autenticada (si tiene una), para que la UI pueda
/// autoseleccionar "quién vende" sin exponer un lookup arbitrario por accountId de terceros.
/// Null (no 404) si la cuenta no tiene un asesor vinculado — es el caso normal, no un error.
/// </summary>
public sealed record GetMySellerQuery : IRequest<SellerResponse?>;

public sealed class GetMySellerQueryHandler(
    ISellerRepository sellers,
    ICurrentUserContext currentUser
) : IRequestHandler<GetMySellerQuery, SellerResponse?>
{
    public async Task<SellerResponse?> Handle(GetMySellerQuery request, CancellationToken ct)
    {
        if (currentUser.AccountId is not { } accountId)
            return null;

        var entity = await sellers.FindByAccountIdAsync(accountId, ct);
        return entity?.ToResponse();
    }
}
