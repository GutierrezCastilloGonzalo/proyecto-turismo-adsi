using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Commands;

public sealed record DeactivateSellerCommand(Guid Id) : IRequest;

public sealed class DeactivateSellerCommandValidator : AbstractValidator<DeactivateSellerCommand>
{
    public DeactivateSellerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateSellerCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateSellerCommand> validator,
    ISellerRepository sellers
) : CommandHandler<DeactivateSellerCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateSellerCommand request, CancellationToken ct)
    {
        var entity = await sellers.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Asesor con Id '{request.Id}' no encontrado.");

        entity.Deactivate();
    }
}
