using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Commands;

public sealed record ActivateSellerCommand(Guid Id) : IRequest;

public sealed class ActivateSellerCommandValidator : AbstractValidator<ActivateSellerCommand>
{
    public ActivateSellerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateSellerCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateSellerCommand> validator,
    ISellerRepository sellers
) : CommandHandler<ActivateSellerCommand>(uow, validator)
{
    protected override async Task Execute(ActivateSellerCommand request, CancellationToken ct)
    {
        var entity = await sellers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Asesor con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
