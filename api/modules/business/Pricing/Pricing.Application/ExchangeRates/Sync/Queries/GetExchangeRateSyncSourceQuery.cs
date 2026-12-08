using FluentValidation;
using MediatR;

namespace Pricing.Application.ExchangeRates.Sync.Queries;

public sealed record ExchangeRateSyncSourceResponse(string? SourceName);

public sealed record GetExchangeRateSyncSourceQuery(
    string BaseCurrencyCode,
    string TargetCurrencyCode
) : IRequest<ExchangeRateSyncSourceResponse>;

public sealed class GetExchangeRateSyncSourceQueryValidator
    : AbstractValidator<GetExchangeRateSyncSourceQuery>
{
    public GetExchangeRateSyncSourceQueryValidator()
    {
        RuleFor(x => x.BaseCurrencyCode).NotEmpty();
        RuleFor(x => x.TargetCurrencyCode).NotEmpty();
    }
}

/// <summary>
/// No toca BD: sólo le pregunta a las fuentes registradas cuál cubre el par, para que el admin
/// sepa qué esperar (o si el par sólo se puede cargar a mano) antes de disparar un preview.
/// </summary>
public sealed class GetExchangeRateSyncSourceQueryHandler(
    IEnumerable<IExchangeRateSource> sources,
    IValidator<GetExchangeRateSyncSourceQuery> validator
) : IRequestHandler<GetExchangeRateSyncSourceQuery, ExchangeRateSyncSourceResponse>
{
    public async Task<ExchangeRateSyncSourceResponse> Handle(
        GetExchangeRateSyncSourceQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var source = sources.FirstOrDefault(s =>
            s.Supports(request.BaseCurrencyCode, request.TargetCurrencyCode)
        );
        return new ExchangeRateSyncSourceResponse(source?.Name);
    }
}
