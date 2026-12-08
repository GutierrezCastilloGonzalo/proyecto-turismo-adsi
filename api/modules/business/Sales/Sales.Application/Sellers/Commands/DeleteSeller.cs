using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Commands;

public sealed record DeleteSellerCommand(Guid Id) : IRequest;

public sealed class DeleteSellerCommandValidator : AbstractValidator<DeleteSellerCommand>
{
    public DeleteSellerCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteSellerCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteSellerCommand> validator,
    ISellerRepository sellers
) : CommandHandler<DeleteSellerCommand>(uow, validator)
{
    protected override async Task Execute(DeleteSellerCommand request, CancellationToken ct)
    {
        var entity = await sellers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Asesor con Id '{request.Id}' no encontrado.");

        sellers.Remove(entity);
    }
}
